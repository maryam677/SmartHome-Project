using System;
using System.Data;
using Microsoft.Data.SqlClient;
using WinFormsApp2.Data;
using WinFormsApp2.Models;

namespace WinFormsApp2.DataAccess
{
    /// <summary>
    /// ADO.NET repository for dbo.LightingSchedules (CRUD + DataTable loading).
    /// </summary>
    public class LightingScheduleRepository
    {
        /// <summary>
        /// Loads LightingSchedules joined with LightingSettings, Devices, and Rooms into a DataTable.
        /// </summary>
        public DataTable GetSchedulesDataTable(int? lightingId = null)
        {
            DataTable dt = new DataTable();

            const string query = @"
SELECT
    s.ScheduleID,
    s.LightingID,
    r.RoomName + ' - ' + d.DeviceName AS [Light],
    s.ScheduleName AS [Schedule Name],
    CONVERT(VARCHAR(5), s.StartTime, 108) AS [Start],
    CONVERT(VARCHAR(5), s.EndTime, 108)   AS [End],
    s.StartTime,
    s.EndTime,
    s.RepeatDays AS [Repeat Days],
    CASE WHEN s.IsEnabled = 1 THEN 'Enabled' ELSE 'Disabled' END AS [Status],
    s.IsEnabled
FROM dbo.LightingSchedules s
INNER JOIN dbo.LightingSettings ls ON s.LightingID = ls.LightingID
INNER JOIN dbo.Devices d           ON ls.DeviceID = d.DeviceID
INNER JOIN dbo.Rooms r             ON d.RoomID = r.RoomID
WHERE (@LightingID IS NULL OR s.LightingID = @LightingID)
ORDER BY s.StartTime, s.ScheduleName;";

            using (SqlConnection conn = DatabaseConnection.GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@LightingID", SqlDbType.Int).Value =
                    lightingId.HasValue ? lightingId.Value : DBNull.Value;

                using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(dt);
                }
            }

            return dt;
        }

        /// <summary>
        /// Returns a DataTable of LightingSettings items for populating the Schedule Light ComboBox.
        /// </summary>
        public DataTable GetLightsForScheduleCombo()
        {
            DataTable dt = new DataTable();

            const string query = @"
SELECT ls.LightingID, r.RoomName + ' - ' + d.DeviceName AS DisplayName
FROM dbo.LightingSettings ls
INNER JOIN dbo.Devices d ON ls.DeviceID = d.DeviceID
INNER JOIN dbo.Rooms r   ON d.RoomID = r.RoomID
ORDER BY r.RoomName, d.DeviceName;";

            using (SqlConnection conn = DatabaseConnection.GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
            {
                adapter.Fill(dt);
            }

            return dt;
        }

        /// <summary>
        /// Inserts a new schedule into dbo.LightingSchedules.
        /// </summary>
        public int AddSchedule(LightingSchedule schedule)
        {
            const string query = @"
INSERT INTO dbo.LightingSchedules (LightingID, ScheduleName, StartTime, EndTime, RepeatDays, IsEnabled)
VALUES (@LightingID, @ScheduleName, @StartTime, @EndTime, @RepeatDays, @IsEnabled);";

            using (SqlConnection conn = DatabaseConnection.GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@LightingID", SqlDbType.Int).Value = schedule.LightingID;
                cmd.Parameters.Add("@ScheduleName", SqlDbType.NVarChar, 100).Value = schedule.ScheduleName;
                cmd.Parameters.Add("@StartTime", SqlDbType.Time).Value = schedule.StartTime;
                cmd.Parameters.Add("@EndTime", SqlDbType.Time).Value = schedule.EndTime;
                cmd.Parameters.Add("@RepeatDays", SqlDbType.NVarChar, 50).Value = schedule.RepeatDays;
                cmd.Parameters.Add("@IsEnabled", SqlDbType.Bit).Value = schedule.IsEnabled;

                conn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Updates an existing schedule in dbo.LightingSchedules.
        /// </summary>
        public int UpdateSchedule(LightingSchedule schedule)
        {
            const string query = @"
UPDATE dbo.LightingSchedules
SET LightingID   = @LightingID,
    ScheduleName = @ScheduleName,
    StartTime    = @StartTime,
    EndTime      = @EndTime,
    RepeatDays   = @RepeatDays,
    IsEnabled    = @IsEnabled
WHERE ScheduleID = @ScheduleID;";

            using (SqlConnection conn = DatabaseConnection.GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@LightingID", SqlDbType.Int).Value = schedule.LightingID;
                cmd.Parameters.Add("@ScheduleName", SqlDbType.NVarChar, 100).Value = schedule.ScheduleName;
                cmd.Parameters.Add("@StartTime", SqlDbType.Time).Value = schedule.StartTime;
                cmd.Parameters.Add("@EndTime", SqlDbType.Time).Value = schedule.EndTime;
                cmd.Parameters.Add("@RepeatDays", SqlDbType.NVarChar, 50).Value = schedule.RepeatDays;
                cmd.Parameters.Add("@IsEnabled", SqlDbType.Bit).Value = schedule.IsEnabled;
                cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = schedule.ScheduleID;

                conn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Deletes a schedule by ScheduleID.
        /// </summary>
        public int DeleteSchedule(int scheduleId)
        {
            const string query = "DELETE FROM dbo.LightingSchedules WHERE ScheduleID = @ScheduleID;";

            using (SqlConnection conn = DatabaseConnection.GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;

                conn.Open();
                return cmd.ExecuteNonQuery();
            }
        }
    }
}
