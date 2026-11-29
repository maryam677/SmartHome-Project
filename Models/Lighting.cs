using System;

namespace WinFormsApp2.Models
{
    /// <summary>
    /// Represents a row in dbo.LightingSettings joined with Device and Room info.
    /// </summary>
    public class LightingSetting
    {
        public int LightingID { get; set; }
        public int DeviceID { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public int RoomID { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public int Brightness { get; set; }
        public string Color { get; set; } = "#A855F7";
        public string LightingMode { get; set; } = "Normal";
        public bool IsOn { get; set; }
        public DateTime LastUpdated { get; set; }
    }
}
