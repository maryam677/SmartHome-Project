USE SmartHomeDB;
GO

-- ============================================================
-- Person 5 - Lighting Module Tables
-- Depends on shared dbo.Devices (DeviceID) and dbo.Rooms (RoomID)
-- ============================================================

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

        CONSTRAINT FK_LightingSettings_Devices
            FOREIGN KEY (DeviceID) REFERENCES dbo.Devices(DeviceID)
    );
END;
GO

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

        CONSTRAINT FK_LightingSchedules_LightingSettings
            FOREIGN KEY (LightingID) REFERENCES dbo.LightingSettings(LightingID)
    );
END;
GO
