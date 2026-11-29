using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using WinFormsApp2.Controls;
using WinFormsApp2.Data;
using WinFormsApp2.DataAccess;
using WinFormsApp2.Models;
using WinFormsApp2.Popups;

namespace WinFormsApp2.UserControls
{
    /// <summary>
    /// Database-driven Lighting Management & Schedules section using ADO.NET:
    /// - Search & Filtering (TextBox, Room ComboBox, Status ComboBox)
    /// - DataTable + BindingSource + DataGridView for LightingSettings & LightingSchedules
    /// - Full CRUD + Transaction delete + Validation + SqlException handling
    /// - Live SQL Server statistics fed into LightingStatsPanel (GDI+)
    /// </summary>
    public class LightingDatabaseSectionControl : UserControl
    {
        private readonly LightingRepository lightingRepo = new LightingRepository();
        private readonly LightingScheduleRepository scheduleRepo = new LightingScheduleRepository();

        private readonly BindingSource lightingBindingSource = new BindingSource();
        private readonly BindingSource schedulesBindingSource = new BindingSource();

        private Label lblDbStatus = null!;
        private Label lblRecordCount = null!;
        private TextBox txtSearch = null!;
        private ComboBox cmbFilterRoom = null!;
        private ComboBox cmbFilterStatus = null!;
        private Button btnRefresh = null!;

        private DataGridView dgvLighting = null!;
        private Label lblSelectedDevice = null!;
        private TrackBar trackEditBrightness = null!;
        private Label lblEditBrightnessVal = null!;
        private Panel pnlColorPreview = null!;
        private Button btnPickColor = null!;
        private ComboBox cmbEditMode = null!;
        private Button btnToggleOnOff = null!;
        private Button btnAddLighting = null!;
        private Button btnUpdateLighting = null!;
        private Button btnDeleteLighting = null!;

        private DataGridView dgvSchedules = null!;
        private Button btnAddSchedule = null!;
        private Button btnEditSchedule = null!;
        private Button btnDeleteSchedule = null!;

        private LightingStatsPanel statsPanel = null!;

        private int? selectedLightingId;
        private bool selectedIsOn;
        private string selectedColorHex = "#A855F7";
        private bool isPopulatingEditor;

        public LightingDatabaseSectionControl()
        {
            BackColor = Color.FromArgb(9, 8, 23);
            ForeColor = AppColors.PrimaryText;
            Font = new Font("Segoe UI", 9.5f);
            Size = new Size(1300, 760);

            InitializeUI();
        }

        private void InitializeUI()
        {
            // ---- Top Header & Status ----
            Label lblSectionTitle = new Label
            {
                Text = "Lighting Database Control & Schedules (SQL Server)",
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = AppColors.PrimaryText,
                Location = new Point(0, 4),
                AutoSize = true
            };

            lblDbStatus = new Label
            {
                Text = "Connecting to SmartHomeDB...",
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(34, 230, 168),
                Location = new Point(620, 10),
                AutoSize = true
            };

            // ---- Live GDI+ Statistics Panel (ExecuteScalar + GROUP BY) ----
            statsPanel = new LightingStatsPanel
            {
                Location = new Point(0, 40),
                Size = new Size(1300, 180)
            };

            // ---- Search & Filter Bar ----
            RoundedPanel pnlFilters = new RoundedPanel
            {
                Location = new Point(0, 234),
                Size = new Size(1300, 56),
                FillColor = AppColors.CardBackground,
                BorderColor = AppColors.Border,
                BorderRadius = 12,
                BorderThickness = 1f
            };

            Label lblSearch = new Label { Text = "Search:", Location = new Point(16, 18), AutoSize = true, BackColor = Color.Transparent };
            txtSearch = new TextBox
            {
                Location = new Point(78, 14),
                Width = 240,
                BackColor = Color.FromArgb(27, 21, 56),
                ForeColor = AppColors.PrimaryText,
                PlaceholderText = "Search lights..."
            };
            txtSearch.TextChanged += (s, e) => LoadLightingData();

            Label lblRoom = new Label { Text = "Room:", Location = new Point(340, 18), AutoSize = true, BackColor = Color.Transparent };
            cmbFilterRoom = new ComboBox
            {
                Location = new Point(394, 14),
                Width = 170,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(27, 21, 56),
                ForeColor = AppColors.PrimaryText
            };
            cmbFilterRoom.Items.Add("All Rooms");
            cmbFilterRoom.SelectedIndex = 0;
            cmbFilterRoom.SelectedIndexChanged += (s, e) => LoadLightingData();

            Label lblStatus = new Label { Text = "Status:", Location = new Point(584, 18), AutoSize = true, BackColor = Color.Transparent };
            cmbFilterStatus = new ComboBox
            {
                Location = new Point(642, 14),
                Width = 120,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(27, 21, 56),
                ForeColor = AppColors.PrimaryText
            };
            cmbFilterStatus.Items.AddRange(new object[] { "All", "On", "Off" });
            cmbFilterStatus.SelectedIndex = 0;
            cmbFilterStatus.SelectedIndexChanged += (s, e) => LoadLightingData();

            lblRecordCount = new Label
            {
                Text = "0 records found",
                Location = new Point(784, 18),
                AutoSize = true,
                ForeColor = AppColors.SecondaryText,
                BackColor = Color.Transparent
            };

            btnRefresh = CreateButton("Refresh", new Point(1176, 12), new Size(106, 32), Color.FromArgb(40, 30, 82));
            btnRefresh.Click += (s, e) => InitializeDatabaseAndLoad();

            pnlFilters.Controls.AddRange(new Control[]
            {
                lblSearch, txtSearch, lblRoom, cmbFilterRoom, lblStatus, cmbFilterStatus, lblRecordCount, btnRefresh
            });

            // ---- Left: LightingSettings DataGridView + Editor ----
            RoundedPanel pnlLightingGrid = new RoundedPanel
            {
                Location = new Point(0, 304),
                Size = new Size(760, 440),
                FillColor = AppColors.CardBackground,
                BorderColor = AppColors.Border,
                BorderRadius = 14,
                BorderThickness = 1f
            };

            Label lblLightingTitle = new Label
            {
                Text = "Lighting Settings",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Location = new Point(16, 12),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            btnAddLighting = CreateButton("+ Add Lighting", new Point(604, 8), new Size(140, 32), AppColors.PrimaryPurple);
            btnAddLighting.Click += BtnAddLighting_Click;

            dgvLighting = CreateStyledGrid(new Point(16, 48), new Size(728, 220));
            dgvLighting.DataSource = lightingBindingSource;
            dgvLighting.SelectionChanged += DgvLighting_SelectionChanged;

            // Inline Editor below DataGridView
            lblSelectedDevice = new Label
            {
                Text = "Select a light row above to edit",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(192, 132, 252),
                Location = new Point(16, 280),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            Label lblBr = new Label { Text = "Brightness:", Location = new Point(16, 316), AutoSize = true, BackColor = Color.Transparent };
            trackEditBrightness = new TrackBar
            {
                Location = new Point(98, 308),
                Width = 180,
                Minimum = 0,
                Maximum = 100,
                TickFrequency = 10,
                BackColor = AppColors.CardBackground
            };
            lblEditBrightnessVal = new Label { Text = "0%", Location = new Point(284, 316), AutoSize = true, BackColor = Color.Transparent };
            trackEditBrightness.Scroll += (s, e) => lblEditBrightnessVal.Text = trackEditBrightness.Value + "%";

            Label lblCol = new Label { Text = "Color:", Location = new Point(340, 316), AutoSize = true, BackColor = Color.Transparent };
            pnlColorPreview = new Panel
            {
                Location = new Point(390, 312),
                Size = new Size(28, 26),
                BackColor = ColorTranslator.FromHtml(selectedColorHex),
                BorderStyle = BorderStyle.FixedSingle
            };
            btnPickColor = CreateButton("Color", new Point(424, 310), new Size(72, 30), Color.FromArgb(40, 30, 82));
            btnPickColor.Click += BtnPickColor_Click;

            Label lblMd = new Label { Text = "Mode:", Location = new Point(512, 316), AutoSize = true, BackColor = Color.Transparent };
            cmbEditMode = new ComboBox
            {
                Location = new Point(564, 312),
                Width = 178,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(27, 21, 56),
                ForeColor = AppColors.PrimaryText
            };
            cmbEditMode.Items.AddRange(new object[] { "Normal", "Reading", "Night", "Relax", "Party", "Energy Saver" });
            cmbEditMode.SelectedIndex = 0;

            btnToggleOnOff = CreateButton("Turn On / Off", new Point(16, 374), new Size(134, 36), Color.FromArgb(40, 30, 82));
            btnToggleOnOff.Click += BtnToggleOnOff_Click;

            btnUpdateLighting = CreateButton("Save Changes", new Point(458, 374), new Size(136, 36), AppColors.PrimaryPurple);
            btnUpdateLighting.Click += BtnUpdateLighting_Click;

            btnDeleteLighting = CreateButton("Delete", new Point(608, 374), new Size(136, 36), Color.FromArgb(185, 28, 28));
            btnDeleteLighting.Click += BtnDeleteLighting_Click;

            pnlLightingGrid.Controls.AddRange(new Control[]
            {
                lblLightingTitle, btnAddLighting, dgvLighting,
                lblSelectedDevice,
                lblBr, trackEditBrightness, lblEditBrightnessVal,
                lblCol, pnlColorPreview, btnPickColor,
                lblMd, cmbEditMode,
                btnToggleOnOff, btnUpdateLighting, btnDeleteLighting
            });

            // ---- Right: LightingSchedules DataGridView + CRUD ----
            RoundedPanel pnlSchedules = new RoundedPanel
            {
                Location = new Point(776, 304),
                Size = new Size(524, 440),
                FillColor = AppColors.CardBackground,
                BorderColor = AppColors.Border,
                BorderRadius = 14,
                BorderThickness = 1f
            };

            Label lblSchedTitle = new Label
            {
                Text = "Lighting Schedules",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Location = new Point(16, 12),
                AutoSize = true,
                BackColor = Color.Transparent
            };

            btnAddSchedule = CreateButton("+ Add Schedule", new Point(368, 8), new Size(140, 32), AppColors.PrimaryPurple);
            btnAddSchedule.Click += BtnAddSchedule_Click;

            dgvSchedules = CreateStyledGrid(new Point(16, 48), new Size(492, 310));
            dgvSchedules.DataSource = schedulesBindingSource;

            btnEditSchedule = CreateButton("Edit Schedule", new Point(236, 374), new Size(130, 36), Color.FromArgb(40, 30, 82));
            btnEditSchedule.Click += BtnEditSchedule_Click;

            btnDeleteSchedule = CreateButton("Delete Schedule", new Point(378, 374), new Size(130, 36), Color.FromArgb(185, 28, 28));
            btnDeleteSchedule.Click += BtnDeleteSchedule_Click;

            pnlSchedules.Controls.AddRange(new Control[]
            {
                lblSchedTitle, btnAddSchedule, dgvSchedules, btnEditSchedule, btnDeleteSchedule
            });

            Controls.AddRange(new Control[]
            {
                lblSectionTitle, lblDbStatus, statsPanel, pnlFilters, pnlLightingGrid, pnlSchedules
            });
        }

        private Button CreateButton(string text, Point location, Size size, Color backColor)
        {
            Button btn = new Button
            {
                Text = text,
                Location = location,
                Size = size,
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private DataGridView CreateStyledGrid(Point location, Size size)
        {
            DataGridView dgv = new DataGridView
            {
                Location = location,
                Size = size,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = Color.FromArgb(18, 14, 38),
                BorderStyle = BorderStyle.None,
                GridColor = AppColors.Border,
                EnableHeadersVisualStyles = false
            };

            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(27, 21, 56);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = AppColors.PrimaryText;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            dgv.DefaultCellStyle.BackColor = Color.FromArgb(18, 14, 38);
            dgv.DefaultCellStyle.ForeColor = AppColors.PrimaryText;
            dgv.DefaultCellStyle.SelectionBackColor = AppColors.PrimaryPurple;
            dgv.DefaultCellStyle.SelectionForeColor = Color.White;
            return dgv;
        }

        /// <summary>
        /// Called when the Lighting dashboard loads. Ensures tables exist and loads SQL Server data.
        /// </summary>
        public void InitializeDatabaseAndLoad()
        {
            try
            {
                lightingRepo.EnsureLightingTablesExist();
                LoadRoomFilter();
                LoadLightingData();
                LoadSchedulesData();
                lblDbStatus.Text = "Connected to SmartHomeDB (SQL Server)";
                lblDbStatus.ForeColor = Color.FromArgb(34, 230, 168);
            }
            catch (SqlException ex)
            {
                lblDbStatus.Text = "SQL Server offline or not initialized (run Database/*.sql)";
                lblDbStatus.ForeColor = Color.FromArgb(248, 113, 113);
                System.Diagnostics.Debug.WriteLine("SQL init error: " + ex.Message);
            }
        }

        private void LoadRoomFilter()
        {
            string current = cmbFilterRoom.SelectedItem?.ToString() ?? "All Rooms";
            cmbFilterRoom.Items.Clear();
            cmbFilterRoom.Items.Add("All Rooms");

            List<string> rooms = lightingRepo.GetRoomNames();
            foreach (string room in rooms)
            {
                cmbFilterRoom.Items.Add(room);
            }

            int idx = cmbFilterRoom.Items.IndexOf(current);
            cmbFilterRoom.SelectedIndex = idx >= 0 ? idx : 0;
        }

        public void LoadLightingData()
        {
            try
            {
                string search = txtSearch.Text;
                string roomFilter = cmbFilterRoom.SelectedItem?.ToString() ?? "All Rooms";
                string statusFilter = cmbFilterStatus.SelectedItem?.ToString() ?? "All";

                DataTable dt = lightingRepo.GetLightingDataTable(search, roomFilter, statusFilter);
                lightingBindingSource.DataSource = dt;

                HideColumn(dgvLighting, "LightingID");
                HideColumn(dgvLighting, "DeviceID");
                HideColumn(dgvLighting, "RoomID");
                HideColumn(dgvLighting, "IsOn");

                lblRecordCount.Text = $"{dt.Rows.Count} record{(dt.Rows.Count == 1 ? "" : "s")} found";

                RefreshStatisticsAndSyncAppData();
            }
            catch (SqlException ex)
            {
                lblDbStatus.Text = "SQL error: " + ex.Message;
                lblDbStatus.ForeColor = Color.FromArgb(248, 113, 113);
            }
        }

        private void LoadSchedulesData()
        {
            try
            {
                DataTable dt = scheduleRepo.GetSchedulesDataTable();
                schedulesBindingSource.DataSource = dt;

                HideColumn(dgvSchedules, "ScheduleID");
                HideColumn(dgvSchedules, "LightingID");
                HideColumn(dgvSchedules, "StartTime");
                HideColumn(dgvSchedules, "EndTime");
                HideColumn(dgvSchedules, "IsEnabled");
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error loading schedules: " + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshStatisticsAndSyncAppData()
        {
            var (total, onCount, offCount) = lightingRepo.GetLightingCounts();
            Dictionary<string, int> perRoom = lightingRepo.GetLightsCountPerRoom();
            statsPanel.SetStatistics(total, onCount, offCount, perRoom);

            // Sync first matching light per room to AppData.Rooms so cards + GDI+ circles/graphs stay live
            List<LightingSetting> allSettings = lightingRepo.GetAllLightingSettings();
            foreach (RoomData room in AppData.Rooms)
            {
                LightingSetting? match = allSettings.Find(s =>
                    string.Equals(s.RoomName, room.Name, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                {
                    room.IsOn = match.IsOn;
                    room.Brightness = match.Brightness;
                    try
                    {
                        room.LightColor = ColorTranslator.FromHtml(match.Color);
                    }
                    catch
                    {
                        // Keep existing color if hex is custom
                    }
                }
            }
            AppData.NotifyDataChanged();
        }

        private static void HideColumn(DataGridView dgv, string columnName)
        {
            DataGridViewColumn? col = dgv.Columns[columnName];
            if (col != null)
            {
                col.Visible = false;
            }
        }

        private void DgvLighting_SelectionChanged(object? sender, EventArgs e)
        {
            if (dgvLighting.CurrentRow == null || dgvLighting.CurrentRow.DataBoundItem is not DataRowView drv)
            {
                selectedLightingId = null;
                lblSelectedDevice.Text = "Select a light row above to edit";
                return;
            }

            isPopulatingEditor = true;
            try
            {
                selectedLightingId = Convert.ToInt32(drv["LightingID"]);
                string device = drv["Device"].ToString() ?? "";
                string room = drv["Room"].ToString() ?? "";
                int brightness = Convert.ToInt32(drv["Brightness"]);
                string colorHex = drv["Color"].ToString() ?? "#A855F7";
                string mode = drv["Mode"].ToString() ?? "Normal";
                selectedIsOn = Convert.ToBoolean(drv["IsOn"]);

                lblSelectedDevice.Text = $"Editing: {room} — {device}";
                trackEditBrightness.Value = Math.Clamp(brightness, 0, 100);
                lblEditBrightnessVal.Text = trackEditBrightness.Value + "%";

                selectedColorHex = colorHex;
                try
                {
                    pnlColorPreview.BackColor = ColorTranslator.FromHtml(colorHex);
                }
                catch
                {
                    pnlColorPreview.BackColor = AppColors.PrimaryPurple;
                }

                int modeIdx = cmbEditMode.Items.IndexOf(mode);
                cmbEditMode.SelectedIndex = modeIdx >= 0 ? modeIdx : 0;

                btnToggleOnOff.Text = selectedIsOn ? "Turn Off" : "Turn On";
            }
            finally
            {
                isPopulatingEditor = false;
            }
        }

        private void BtnPickColor_Click(object? sender, EventArgs e)
        {
            using (ColorDialog dlg = new ColorDialog())
            {
                dlg.Color = pnlColorPreview.BackColor;
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    selectedColorHex = $"#{dlg.Color.R:X2}{dlg.Color.G:X2}{dlg.Color.B:X2}";
                    pnlColorPreview.BackColor = dlg.Color;
                }
            }
        }

        private void BtnAddLighting_Click(object? sender, EventArgs e)
        {
            using (AddLightingForm form = new AddLightingForm())
            {
                if (form.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    LoadLightingData();
                }
            }
        }

        private void BtnUpdateLighting_Click(object? sender, EventArgs e)
        {
            if (isPopulatingEditor) return;

            if (!selectedLightingId.HasValue)
            {
                MessageBox.Show("Please select a record.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int brightness = trackEditBrightness.Value;
            if (brightness < 0 || brightness > 100)
            {
                MessageBox.Show("Brightness must be between 0 and 100.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(selectedColorHex))
            {
                MessageBox.Show("Please select a color.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string mode = cmbEditMode.SelectedItem?.ToString() ?? "Normal";
            bool isOn = brightness > 0 && selectedIsOn || (brightness > 0 && !selectedIsOn);

            try
            {
                lightingRepo.UpdateLightingSetting(selectedLightingId.Value, brightness, selectedColorHex, mode, isOn);
                LoadLightingData();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error updating lighting settings: " + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnToggleOnOff_Click(object? sender, EventArgs e)
        {
            if (!selectedLightingId.HasValue)
            {
                MessageBox.Show("Please select a record.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                lightingRepo.ToggleLight(selectedLightingId.Value, !selectedIsOn);
                LoadLightingData();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error toggling light: " + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDeleteLighting_Click(object? sender, EventArgs e)
        {
            if (!selectedLightingId.HasValue)
            {
                MessageBox.Show("Please select a record.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirm = MessageBox.Show(
                "Are you sure you want to delete this lighting setting and all its associated schedules?",
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            try
            {
                lightingRepo.DeleteLightingSettingWithSchedules(selectedLightingId.Value);
                LoadLightingData();
                LoadSchedulesData();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error deleting lighting setting: " + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnAddSchedule_Click(object? sender, EventArgs e)
        {
            using (LightingScheduleForm form = new LightingScheduleForm())
            {
                if (form.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    LoadSchedulesData();
                }
            }
        }

        private void BtnEditSchedule_Click(object? sender, EventArgs e)
        {
            if (dgvSchedules.CurrentRow == null || dgvSchedules.CurrentRow.DataBoundItem is not DataRowView drv)
            {
                MessageBox.Show("Please select a record.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            LightingSchedule schedule = new LightingSchedule
            {
                ScheduleID = Convert.ToInt32(drv["ScheduleID"]),
                LightingID = Convert.ToInt32(drv["LightingID"]),
                ScheduleName = drv["Schedule Name"].ToString() ?? "",
                StartTime = (TimeSpan)drv["StartTime"],
                EndTime = (TimeSpan)drv["EndTime"],
                RepeatDays = drv["Repeat Days"].ToString() ?? "",
                IsEnabled = Convert.ToBoolean(drv["IsEnabled"])
            };

            using (LightingScheduleForm form = new LightingScheduleForm(schedule))
            {
                if (form.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    LoadSchedulesData();
                }
            }
        }

        private void BtnDeleteSchedule_Click(object? sender, EventArgs e)
        {
            if (dgvSchedules.CurrentRow == null || dgvSchedules.CurrentRow.DataBoundItem is not DataRowView drv)
            {
                MessageBox.Show("Please select a record.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirm = MessageBox.Show(
                "Are you sure you want to delete this lighting schedule?",
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            int scheduleId = Convert.ToInt32(drv["ScheduleID"]);
            try
            {
                scheduleRepo.DeleteSchedule(scheduleId);
                LoadSchedulesData();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error deleting schedule: " + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
