using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using WinFormsApp2.Data;
using WinFormsApp2.DataAccess;

namespace WinFormsApp2.Popups
{
    /// <summary>
    /// Modal dialog to insert a new LightingSettings record into SQL Server.
    /// </summary>
    public class AddLightingForm : Form
    {
        private readonly LightingRepository repository = new LightingRepository();

        private ComboBox cmbDevice = null!;
        private TrackBar trackBrightness = null!;
        private Label lblBrightnessValue = null!;
        private Button btnPickColor = null!;
        private Panel pnlColorPreview = null!;
        private ComboBox cmbMode = null!;
        private CheckBox chkIsOn = null!;
        private Button btnSave = null!;
        private Button btnCancel = null!;

        private string selectedColorHex = "#A855F7";
        private bool colorChosen = true;

        public AddLightingForm()
        {
            InitializeUI();
            LoadDevices();
        }

        private void InitializeUI()
        {
            Text = "Add Lighting Settings";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(420, 340);
            BackColor = AppColors.CardBackground;
            ForeColor = AppColors.PrimaryText;
            Font = new Font("Segoe UI", 9.5f);

            Label lblDevice = new Label { Text = "Device:", Location = new Point(24, 24), AutoSize = true };
            cmbDevice = new ComboBox
            {
                Location = new Point(150, 20),
                Width = 236,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(27, 21, 56),
                ForeColor = AppColors.PrimaryText
            };

            Label lblBrightness = new Label { Text = "Brightness:", Location = new Point(24, 72), AutoSize = true };
            trackBrightness = new TrackBar
            {
                Location = new Point(144, 65),
                Width = 190,
                Minimum = 0,
                Maximum = 100,
                Value = 75,
                TickFrequency = 10
            };
            lblBrightnessValue = new Label { Text = "75%", Location = new Point(342, 72), AutoSize = true };
            trackBrightness.Scroll += (s, e) => lblBrightnessValue.Text = trackBrightness.Value + "%";

            Label lblColor = new Label { Text = "Light Color:", Location = new Point(24, 126), AutoSize = true };
            pnlColorPreview = new Panel
            {
                Location = new Point(150, 122),
                Size = new Size(34, 28),
                BackColor = ColorTranslator.FromHtml(selectedColorHex),
                BorderStyle = BorderStyle.FixedSingle
            };
            btnPickColor = new Button
            {
                Text = "Choose Color...",
                Location = new Point(194, 121),
                Size = new Size(130, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(40, 30, 82),
                ForeColor = AppColors.PrimaryText
            };
            btnPickColor.Click += BtnPickColor_Click;

            Label lblMode = new Label { Text = "Lighting Mode:", Location = new Point(24, 174), AutoSize = true };
            cmbMode = new ComboBox
            {
                Location = new Point(150, 170),
                Width = 236,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(27, 21, 56),
                ForeColor = AppColors.PrimaryText
            };
            cmbMode.Items.AddRange(new object[] { "Normal", "Reading", "Night", "Relax", "Party", "Energy Saver" });
            cmbMode.SelectedIndex = 0;

            chkIsOn = new CheckBox
            {
                Text = "Turn Light On",
                Location = new Point(150, 216),
                AutoSize = true,
                Checked = true
            };

            btnSave = new Button
            {
                Text = "Save",
                Location = new Point(190, 272),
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
                Location = new Point(294, 272),
                Size = new Size(92, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(40, 30, 82),
                ForeColor = AppColors.PrimaryText
            };
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[]
            {
                lblDevice, cmbDevice,
                lblBrightness, trackBrightness, lblBrightnessValue,
                lblColor, pnlColorPreview, btnPickColor,
                lblMode, cmbMode,
                chkIsOn,
                btnSave, btnCancel
            });
        }

        private void LoadDevices()
        {
            try
            {
                DataTable dt = repository.GetLightingDevices(onlyWithoutSettings: true);
                if (dt.Rows.Count == 0)
                {
                    dt = repository.GetLightingDevices(onlyWithoutSettings: false);
                }

                cmbDevice.DisplayMember = "DisplayName";
                cmbDevice.ValueMember = "DeviceID";
                cmbDevice.DataSource = dt;
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error loading lighting devices: " + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnPickColor_Click(object? sender, EventArgs e)
        {
            using (ColorDialog dlg = new ColorDialog())
            {
                dlg.Color = pnlColorPreview.BackColor;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    selectedColorHex = $"#{dlg.Color.R:X2}{dlg.Color.G:X2}{dlg.Color.B:X2}";
                    pnlColorPreview.BackColor = dlg.Color;
                    colorChosen = true;
                }
            }
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            if (cmbDevice.SelectedValue == null)
            {
                MessageBox.Show("Please select a device.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int brightness = trackBrightness.Value;
            if (brightness < 0 || brightness > 100)
            {
                MessageBox.Show("Brightness must be between 0 and 100.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!colorChosen || string.IsNullOrWhiteSpace(selectedColorHex))
            {
                MessageBox.Show("Please select a color.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int deviceId = Convert.ToInt32(cmbDevice.SelectedValue);
            string mode = cmbMode.SelectedItem?.ToString() ?? "Normal";
            bool isOn = chkIsOn.Checked;

            try
            {
                repository.AddLightingSetting(deviceId, brightness, selectedColorHex, mode, isOn);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error saving lighting settings: " + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
