using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using WinFormsApp2.Data;
using WinFormsApp2.DataAccess;
using WinFormsApp2.Models;

namespace WinFormsApp2.Popups
{
    /// <summary>
    /// Modal dialog to Add or Edit a LightingSchedule.
    /// Supports overnight schedules (e.g. 19:00 -> 00:00); only rejects StartTime == EndTime.
    /// </summary>
    public class LightingScheduleForm : Form
    {
        private readonly LightingScheduleRepository repository = new LightingScheduleRepository();
        private readonly LightingSchedule? editingSchedule;

        private ComboBox cmbLight = null!;
        private TextBox txtScheduleName = null!;
        private DateTimePicker dtpStartTime = null!;
        private DateTimePicker dtpEndTime = null!;
        private readonly List<CheckBox> dayChecks = new List<CheckBox>();
        private CheckBox chkEnabled = null!;
        private Button btnSave = null!;
        private Button btnCancel = null!;

        private static readonly string[] DayNames = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };

        public LightingScheduleForm(LightingSchedule? scheduleToEdit = null)
        {
            editingSchedule = scheduleToEdit;
            InitializeUI();
            LoadLights();

            if (editingSchedule != null)
            {
                Text = "Edit Lighting Schedule";
                PopulateForEdit(editingSchedule);
            }
        }

        private void InitializeUI()
        {
            Text = "Add Lighting Schedule";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(460, 380);
            BackColor = AppColors.CardBackground;
            ForeColor = AppColors.PrimaryText;
            Font = new Font("Segoe UI", 9.5f);

            Label lblLight = new Label { Text = "Light:", Location = new Point(24, 24), AutoSize = true };
            cmbLight = new ComboBox
            {
                Location = new Point(150, 20),
                Width = 280,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(27, 21, 56),
                ForeColor = AppColors.PrimaryText
            };

            Label lblName = new Label { Text = "Schedule Name:", Location = new Point(24, 66), AutoSize = true };
            txtScheduleName = new TextBox
            {
                Location = new Point(150, 62),
                Width = 280,
                BackColor = Color.FromArgb(27, 21, 56),
                ForeColor = AppColors.PrimaryText
            };

            Label lblStart = new Label { Text = "Start Time:", Location = new Point(24, 108), AutoSize = true };
            dtpStartTime = new DateTimePicker
            {
                Location = new Point(150, 104),
                Width = 120,
                Format = DateTimePickerFormat.Time,
                ShowUpDown = true,
                Value = DateTime.Today.AddHours(18)
            };

            Label lblEnd = new Label { Text = "End Time:", Location = new Point(24, 150), AutoSize = true };
            dtpEndTime = new DateTimePicker
            {
                Location = new Point(150, 146),
                Width = 120,
                Format = DateTimePickerFormat.Time,
                ShowUpDown = true,
                Value = DateTime.Today.AddHours(23)
            };

            Label lblDays = new Label { Text = "Repeat Days:", Location = new Point(24, 194), AutoSize = true };
            int dx = 150;
            int dy = 192;
            for (int i = 0; i < DayNames.Length; i++)
            {
                CheckBox cb = new CheckBox
                {
                    Text = DayNames[i],
                    Location = new Point(dx + (i % 4) * 70, dy + (i / 4) * 28),
                    AutoSize = true,
                    Checked = i < 5
                };
                dayChecks.Add(cb);
                Controls.Add(cb);
            }

            chkEnabled = new CheckBox
            {
                Text = "Schedule Enabled",
                Location = new Point(150, 260),
                AutoSize = true,
                Checked = true
            };

            btnSave = new Button
            {
                Text = "Save",
                Location = new Point(234, 314),
                Size = new Size(92, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = AppColors.PrimaryPurple,
                ForeColor = Color.White
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += BtnSave_Click;

            btnCancel = new Button
            {
                Text = "Cancel",
                Location = new Point(338, 314),
                Size = new Size(92, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(40, 30, 82),
                ForeColor = AppColors.PrimaryText
            };
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[]
            {
                lblLight, cmbLight,
                lblName, txtScheduleName,
                lblStart, dtpStartTime,
                lblEnd, dtpEndTime,
                lblDays,
                chkEnabled,
                btnSave, btnCancel
            });
        }

        private void LoadLights()
        {
            try
            {
                DataTable dt = repository.GetLightsForScheduleCombo();
                cmbLight.DisplayMember = "DisplayName";
                cmbLight.ValueMember = "LightingID";
                cmbLight.DataSource = dt;
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error loading lights: " + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PopulateForEdit(LightingSchedule schedule)
        {
            if (cmbLight.DataSource != null)
            {
                cmbLight.SelectedValue = schedule.LightingID;
            }
            txtScheduleName.Text = schedule.ScheduleName;
            dtpStartTime.Value = DateTime.Today.Add(schedule.StartTime);
            dtpEndTime.Value = DateTime.Today.Add(schedule.EndTime);
            chkEnabled.Checked = schedule.IsEnabled;

            var selected = new HashSet<string>(
                (schedule.RepeatDays ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                StringComparer.OrdinalIgnoreCase);

            foreach (CheckBox cb in dayChecks)
            {
                cb.Checked = selected.Contains(cb.Text);
            }
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            if (cmbLight.SelectedValue == null)
            {
                MessageBox.Show("Please select a device.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string name = txtScheduleName.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show("Please enter a schedule name.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            List<string> days = new List<string>();
            foreach (CheckBox cb in dayChecks)
            {
                if (cb.Checked) days.Add(cb.Text);
            }

            if (days.Count == 0)
            {
                MessageBox.Show("Please select repeat days.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            TimeSpan start = new TimeSpan(dtpStartTime.Value.Hour, dtpStartTime.Value.Minute, 0);
            TimeSpan end = new TimeSpan(dtpEndTime.Value.Hour, dtpEndTime.Value.Minute, 0);

            if (start == end)
            {
                MessageBox.Show("Start and end times must be different.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            LightingSchedule schedule = new LightingSchedule
            {
                ScheduleID = editingSchedule?.ScheduleID ?? 0,
                LightingID = Convert.ToInt32(cmbLight.SelectedValue),
                ScheduleName = name,
                StartTime = start,
                EndTime = end,
                RepeatDays = string.Join(",", days),
                IsEnabled = chkEnabled.Checked
            };

            try
            {
                if (editingSchedule == null)
                {
                    repository.AddSchedule(schedule);
                }
                else
                {
                    repository.UpdateSchedule(schedule);
                }

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error saving schedule: " + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
