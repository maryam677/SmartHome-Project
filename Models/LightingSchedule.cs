using System;

namespace WinFormsApp2.Models
{
    /// <summary>
    /// Represents a row in dbo.LightingSchedules joined with Device and Room info.
    /// </summary>
    public class LightingSchedule
    {
        public int ScheduleID { get; set; }
        public int LightingID { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public string ScheduleName { get; set; } = string.Empty;
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string RepeatDays { get; set; } = string.Empty;
        public bool IsEnabled { get; set; } = true;
    }
}
