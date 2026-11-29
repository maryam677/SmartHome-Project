using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using WinFormsApp2.Data;
using WinFormsApp2.Models;

namespace WinFormsApp2.DataAccess
{
    /// <summary>
    /// ADO.NET repository for dbo.LightingSettings, including Search/Filter,
    /// DataTable loading, CRUD, Transaction delete, and SQL statistics.
    /// </summary>
    public class LightingRepository
    {
        /// <summary>
        /// Ensures LightingSettings and LightingSchedules tables exist if SmartHomeDB is available.
        /// Does not touch shared tables (Users, Rooms, Devices).
        /// </summary>
        public void EnsureLightingTablesExist()
        {
            const string sql = @"
IF OBJECT_ID('dbo.LightingSettings', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.LightingSettings
    (
        LightingID   INT IDENTITY(1,1) PRIMARY KEY,
        DeviceID     INT NOT NULL,
        Brightness   INT NOT NULL CONSTRAINT DF_LightingSettings_Brightness DEFAULT (75)
                         CONSTRAINT CK_LightingSettings_Brightness CHECK (Brightness BETWEEN 0 AND 100),
        Color        NVARCHAR(30) NOT NULL CONSTRAINT DF_LightingSettings_Color DEFAULT ('#A855F7'),
        LightingMode NVARCHAR(30) NOT NULL CONSTRAINT DF_LightingSettings_Mode DEFAULT ('Normal'),
        IsOn         BIT NOT NULL CONSTRAINT DF_LightingSettings_IsOn DEFAULT (1),
        LastUpdated  DATETIME2 NOT NULL CONSTRAINT DF_LightingSettings_LastUpdated DEFAULT (SYSDATETIME()),
        CONSTRAINT FK_LightingSettings_Devices FOREIGN KEY (DeviceID) REFERENCES dbo.Devices(DeviceID)
    );
END;

IF OBJECT_ID('dbo.LightingSchedules', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.LightingSchedules
    (
        ScheduleID   INT IDENTITY(1,1) PRIMARY KEY,
        LightingID   INT NOT NULL,
        ScheduleName NVARCHAR(100) NOT NULL,
        StartTime    TIME NOT NULL,
        EndTime      TIME NOT NULL,
        RepeatDays   NVARCHAR(50) NOT NULL,
        IsEnabled    BIT NOT NULL CONSTRAINT DF_LightingSchedules_IsEnabled DEFAULT (1),
        CONSTRAINT FK_LightingSchedules_LightingSettings FOREIGN KEY (LightingID) REFERENCES dbo.LightingSettings(LightingID)
    );
END;";

            using (SqlConnection conn = DatabaseConnection.GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Loads LightingSettings joined with Devices and Rooms into a DataTable via SqlDataAdapter.Fill(),
        /// applying parameterized search, room filter, and status filter.
        /// </summary>
        public DataTable GetLightingDataTable(string search = "", string roomFilter = "All Rooms", string statusFilter = "All")
        {
            DataTable dt = new DataTable();

            const string query = @"
SELECT
    ls.LightingID,
    ls.DeviceID,
    d.DeviceName AS [Device],
    r.RoomID,
    r.RoomName   AS [Room],
    CASE WHEN ls.IsOn = 1 THEN 'On' ELSE 'Off' END AS [Status],
    ls.IsOn,
    ls.Brightness,
    ls.Color,
    ls.LightingMode AS [Mode],
    ls.LastUpdated
FROM dbo.LightingSettings ls
INNER JOIN dbo.Devices d ON ls.DeviceID = d.DeviceID
INNER JOIN dbo.Rooms r   ON d.RoomID = r.RoomID
WHERE (@Search = '' OR d.DeviceName LIKE '%' + @Search + '%' OR r.RoomName LIKE '%' + @Search + '%' OR ls.LightingMode LIKE '%' + @Search + '%')
  AND (@RoomFilter = 'All Rooms' OR r.RoomName = @RoomFilter)
  AND (@StatusFilter = 'All'
       OR (@StatusFilter = 'On'  AND ls.IsOn = 1)
       OR (@StatusFilter = 'Off' AND ls.IsOn = 0))
ORDER BY r.RoomName, d.DeviceName;";

            using (SqlConnection conn = DatabaseConnection.GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@Search", SqlDbType.NVarChar, 100).Value = (search ?? string.Empty).Trim();
                cmd.Parameters.Add("@RoomFilter", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(roomFilter) ? "All Rooms" : roomFilter;
                cmd.Parameters.Add("@StatusFilter", SqlDbType.NVarChar, 20).Value = string.IsNullOrWhiteSpace(statusFilter) ? "All" : statusFilter;

                using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                {
                    adapter.Fill(dt);
                }
            }

            return dt;
        }

        /// <summary>
        /// Reads all LightingSettings using SqlDataReader (ExecuteReader).
        /// </summary>
        public List<LightingSetting> GetAllLightingSettings()
        {
            List<LightingSetting> list = new List<LightingSetting>();

            const string query = @"
SELECT
    ls.LightingID,
    ls.DeviceID,
    d.DeviceName,
    r.RoomID,
    r.RoomName,
    ls.Brightness,
    ls.Color,
    ls.LightingMode,
    ls.IsOn,
    ls.LastUpdated
FROM dbo.LightingSettings ls
INNER JOIN dbo.Devices d ON ls.DeviceID = d.DeviceID
INNER JOIN dbo.Rooms r   ON d.RoomID = r.RoomID
ORDER BY r.RoomName, d.DeviceName;";

            using (SqlConnection conn = DatabaseConnection.GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new LightingSetting
                        {
                            LightingID = reader.GetInt32(0),
                            DeviceID = reader.GetInt32(1),
                            DeviceName = reader.GetString(2),
                            RoomID = reader.GetInt32(3),
                            RoomName = reader.GetString(4),
                            Brightness = reader.GetInt32(5),
                            Color = reader.GetString(6),
                            LightingMode = reader.GetString(7),
                            IsOn = reader.GetBoolean(8),
                            LastUpdated = reader.GetDateTime(9)
                        });
                    }
                }
            }

            return list;
        }

        /// <summary>
        /// Gets distinct room names from dbo.Rooms using ExecuteReader for the Room filter ComboBox.
        /// </summary>
        public List<string> GetRoomNames()
        {
            List<string> rooms = new List<string>();
            const string query = "SELECT RoomName FROM dbo.Rooms ORDER BY RoomName;";

            using (SqlConnection conn = DatabaseConnection.GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        rooms.Add(reader.GetString(0));
                    }
                }
            }

            return rooms;
        }

        /// <summary>
        /// Gets Lighting devices (optionally excluding devices that already have LightingSettings).
        /// </summary>
        public DataTable GetLightingDevices(bool onlyWithoutSettings = false)
        {
            DataTable dt = new DataTable();

            string query = onlyWithoutSettings
                ? @"
SELECT d.DeviceID, d.DeviceName + ' (' + r.RoomName + ')' AS DisplayName
FROM dbo.Devices d
INNER JOIN dbo.Rooms r ON d.RoomID = r.RoomID
WHERE d.DeviceType = 'Lighting'
  AND NOT EXISTS (SELECT 1 FROM dbo.LightingSettings ls WHERE ls.DeviceID = d.DeviceID)
ORDER BY r.RoomName, d.DeviceName;"
                : @"
SELECT d.DeviceID, d.DeviceName + ' (' + r.RoomName + ')' AS DisplayName
FROM dbo.Devices d
INNER JOIN dbo.Rooms r ON d.RoomID = r.RoomID
WHERE d.DeviceType = 'Lighting'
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
        /// Inserts a new LightingSettings record and returns the generated LightingID using ExecuteScalar.
        /// </summary>
        public int AddLightingSetting(int deviceId, int brightness, string color, string lightingMode, bool isOn)
        {
            const string query = @"
INSERT INTO dbo.LightingSettings (DeviceID, Brightness, Color, LightingMode, IsOn, LastUpdated)
VALUES (@DeviceID, @Brightness, @Color, @LightingMode, @IsOn, SYSDATETIME());
SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (SqlConnection conn = DatabaseConnection.GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@DeviceID", SqlDbType.Int).Value = deviceId;
                cmd.Parameters.Add("@Brightness", SqlDbType.Int).Value = brightness;
                cmd.Parameters.Add("@Color", SqlDbType.NVarChar, 30).Value = color;
                cmd.Parameters.Add("@LightingMode", SqlDbType.NVarChar, 30).Value = lightingMode;
                cmd.Parameters.Add("@IsOn", SqlDbType.Bit).Value = isOn;

                conn.Open();
                object? result = cmd.ExecuteScalar();
                return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
            }
        }

        /// <summary>
        /// Updates Brightness, Color, LightingMode, and IsOn for an existing LightingSettings row.
        /// </summary>
        public int UpdateLightingSetting(int lightingId, int brightness, string color, string lightingMode, bool isOn)
        {
            const string query = @"
UPDATE dbo.LightingSettings
SET Brightness   = @Brightness,
    Color        = @Color,
    LightingMode = @LightingMode,
    IsOn         = @IsOn,
    LastUpdated  = SYSDATETIME()
WHERE LightingID = @LightingID;";

            using (SqlConnection conn = DatabaseConnection.GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@Brightness", SqlDbType.Int).Value = brightness;
                cmd.Parameters.Add("@Color", SqlDbType.NVarChar, 30).Value = color;
                cmd.Parameters.Add("@LightingMode", SqlDbType.NVarChar, 30).Value = lightingMode;
                cmd.Parameters.Add("@IsOn", SqlDbType.Bit).Value = isOn;
                cmd.Parameters.Add("@LightingID", SqlDbType.Int).Value = lightingId;

                conn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Updates only Brightness (and sets IsOn accordingly) for a LightingSettings row.
        /// </summary>
        public int UpdateBrightness(int lightingId, int brightness)
        {
            const string query = @"
UPDATE dbo.LightingSettings
SET Brightness  = @Brightness,
    IsOn        = CASE WHEN @Brightness > 0 THEN 1 ELSE 0 END,
    LastUpdated = SYSDATETIME()
WHERE LightingID = @LightingID;";

            using (SqlConnection conn = DatabaseConnection.GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@Brightness", SqlDbType.Int).Value = brightness;
                cmd.Parameters.Add("@LightingID", SqlDbType.Int).Value = lightingId;

                conn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Toggles IsOn state for a LightingSettings row.
        /// </summary>
        public int ToggleLight(int lightingId, bool isOn)
        {
            const string query = @"
UPDATE dbo.LightingSettings
SET IsOn        = @IsOn,
    Brightness  = CASE WHEN @IsOn = 1 AND Brightness = 0 THEN 75 WHEN @IsOn = 0 THEN 0 ELSE Brightness END,
    LastUpdated = SYSDATETIME()
WHERE LightingID = @LightingID;";

            using (SqlConnection conn = DatabaseConnection.GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@IsOn", SqlDbType.Bit).Value = isOn;
                cmd.Parameters.Add("@LightingID", SqlDbType.Int).Value = lightingId;

                conn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Deletes a LightingSettings record AND all its associated LightingSchedules
        /// inside a single SQL Transaction (Commit on success, Rollback on failure).
        /// </summary>
        public void DeleteLightingSettingWithSchedules(int lightingId)
        {
            using (SqlConnection conn = DatabaseConnection.GetConnection())
            {
                conn.Open();
                using (SqlTransaction transaction = conn.BeginTransaction())
                {
                    try
                    {
                        const string deleteSchedulesSql = "DELETE FROM dbo.LightingSchedules WHERE LightingID = @LightingID;";
                        using (SqlCommand cmdSchedules = new SqlCommand(deleteSchedulesSql, conn, transaction))
                        {
                            cmdSchedules.Parameters.Add("@LightingID", SqlDbType.Int).Value = lightingId;
                            cmdSchedules.ExecuteNonQuery();
                        }

                        const string deleteSettingSql = "DELETE FROM dbo.LightingSettings WHERE LightingID = @LightingID;";
                        using (SqlCommand cmdSetting = new SqlCommand(deleteSettingSql, conn, transaction))
                        {
                            cmdSetting.Parameters.Add("@LightingID", SqlDbType.Int).Value = lightingId;
                            cmdSetting.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Uses ExecuteScalar() to compute Total Lights, Lights On, and Lights Off from SQL Server.
        /// </summary>
        public (int totalLights, int lightsOn, int lightsOff) GetLightingCounts()
        {
            using (SqlConnection conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                int total;
                int onCount;

                using (SqlCommand cmdTotal = new SqlCommand("SELECT COUNT(*) FROM dbo.LightingSettings;", conn))
                {
                    total = Convert.ToInt32(cmdTotal.ExecuteScalar() ?? 0);
                }

                using (SqlCommand cmdOn = new SqlCommand("SELECT COUNT(*) FROM dbo.LightingSettings WHERE IsOn = 1;", conn))
                {
                    onCount = Convert.ToInt32(cmdOn.ExecuteScalar() ?? 0);
                }

                return (total, onCount, total - onCount);
            }
        }

        /// <summary>
        /// Uses GROUP BY + ExecuteReader() to count lights per room for GDI+ statistics charts.
        /// </summary>
        public Dictionary<string, int> GetLightsCountPerRoom()
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            const string query = @"
SELECT r.RoomName, COUNT(ls.LightingID) AS LightCount
FROM dbo.Rooms r
LEFT JOIN dbo.Devices d ON d.RoomID = r.RoomID AND d.DeviceType = 'Lighting'
LEFT JOIN dbo.LightingSettings ls ON ls.DeviceID = d.DeviceID
GROUP BY r.RoomName
ORDER BY LightCount DESC, r.RoomName;";

            using (SqlConnection conn = DatabaseConnection.GetConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string roomName = reader.GetString(0);
                        int count = reader.GetInt32(1);
                        result[roomName] = count;
                    }
                }
            }

            return result;
        }
    }
}
