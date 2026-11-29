USE SmartHomeDB;
GO

-- ============================================================
-- Person 5 - Lighting Module Sample Data
-- Ensures each room has Lighting devices in dbo.Devices,
-- then seeds LightingSettings and LightingSchedules.
-- ============================================================

DECLARE @LivingRoomID INT = (SELECT TOP 1 RoomID FROM dbo.Rooms WHERE RoomName = 'Living Room');
DECLARE @BedroomID    INT = (SELECT TOP 1 RoomID FROM dbo.Rooms WHERE RoomName = 'Bedroom');
DECLARE @KitchenID    INT = (SELECT TOP 1 RoomID FROM dbo.Rooms WHERE RoomName = 'Kitchen');
DECLARE @BathroomID   INT = (SELECT TOP 1 RoomID FROM dbo.Rooms WHERE RoomName = 'Bathroom');

-- Ensure Bedroom & Kitchen also have Lighting devices in Devices
IF @BedroomID IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Devices WHERE RoomID = @BedroomID AND DeviceType = 'Lighting')
BEGIN
    INSERT INTO dbo.Devices (RoomID, DeviceName, DeviceType, IsOn)
    VALUES (@BedroomID, 'Bedroom Lamp', 'Lighting', 1);
END;

IF @KitchenID IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Devices WHERE RoomID = @KitchenID AND DeviceType = 'Lighting')
BEGIN
    INSERT INTO dbo.Devices (RoomID, DeviceName, DeviceType, IsOn)
    VALUES (@KitchenID, 'Kitchen Light', 'Lighting', 1);
END;

IF @LivingRoomID IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Devices WHERE RoomID = @LivingRoomID AND DeviceName = 'Living Room Strip')
BEGIN
    INSERT INTO dbo.Devices (RoomID, DeviceName, DeviceType, IsOn)
    VALUES (@LivingRoomID, 'Living Room Strip', 'Lighting', 1);
END;
GO

-- Seed LightingSettings for all Lighting devices that do not yet have settings
INSERT INTO dbo.LightingSettings (DeviceID, Brightness, Color, LightingMode, IsOn, LastUpdated)
SELECT
    d.DeviceID,
    CASE r.RoomName
        WHEN 'Living Room' THEN CASE WHEN d.DeviceName LIKE '%Strip%' THEN 60 ELSE 75 END
        WHEN 'Bedroom'     THEN 40
        WHEN 'Kitchen'     THEN 80
        WHEN 'Bathroom'    THEN 0
        ELSE 50
    END AS Brightness,
    CASE r.RoomName
        WHEN 'Living Room' THEN '#A855F7'
        WHEN 'Bedroom'     THEN '#3B82F6'
        WHEN 'Kitchen'     THEN '#22D3EE'
        WHEN 'Bathroom'    THEN '#22C55E'
        ELSE '#A855F7'
    END AS Color,
    CASE r.RoomName
        WHEN 'Living Room' THEN 'Relax'
        WHEN 'Bedroom'     THEN 'Night'
        WHEN 'Kitchen'     THEN 'Normal'
        WHEN 'Bathroom'    THEN 'Normal'
        ELSE 'Normal'
    END AS LightingMode,
    d.IsOn,
    SYSDATETIME()
FROM dbo.Devices d
INNER JOIN dbo.Rooms r ON d.RoomID = r.RoomID
WHERE d.DeviceType = 'Lighting'
  AND NOT EXISTS (SELECT 1 FROM dbo.LightingSettings ls WHERE ls.DeviceID = d.DeviceID);
GO

-- Seed sample LightingSchedules if empty
IF NOT EXISTS (SELECT 1 FROM dbo.LightingSchedules)
BEGIN
    DECLARE @LivingLightID  INT = (SELECT TOP 1 ls.LightingID FROM dbo.LightingSettings ls INNER JOIN dbo.Devices d ON ls.DeviceID = d.DeviceID INNER JOIN dbo.Rooms r ON d.RoomID = r.RoomID WHERE r.RoomName = 'Living Room');
    DECLARE @BedroomLightID INT = (SELECT TOP 1 ls.LightingID FROM dbo.LightingSettings ls INNER JOIN dbo.Devices d ON ls.DeviceID = d.DeviceID INNER JOIN dbo.Rooms r ON d.RoomID = r.RoomID WHERE r.RoomName = 'Bedroom');
    DECLARE @KitchenLightID INT = (SELECT TOP 1 ls.LightingID FROM dbo.LightingSettings ls INNER JOIN dbo.Devices d ON ls.DeviceID = d.DeviceID INNER JOIN dbo.Rooms r ON d.RoomID = r.RoomID WHERE r.RoomName = 'Kitchen');

    IF @BedroomLightID IS NOT NULL
    BEGIN
        INSERT INTO dbo.LightingSchedules (LightingID, ScheduleName, StartTime, EndTime, RepeatDays, IsEnabled)
        VALUES (@BedroomLightID, 'Evening Wind Down', '18:00:00', '23:00:00', 'Mon,Tue,Wed,Thu,Fri', 1);
    END;

    IF @KitchenLightID IS NOT NULL
    BEGIN
        INSERT INTO dbo.LightingSchedules (LightingID, ScheduleName, StartTime, EndTime, RepeatDays, IsEnabled)
        VALUES (@KitchenLightID, 'Morning Coffee', '07:00:00', '09:00:00', 'Mon,Tue,Wed,Thu,Fri,Sat,Sun', 1);
    END;

    IF @LivingLightID IS NOT NULL
    BEGIN
        INSERT INTO dbo.LightingSchedules (LightingID, ScheduleName, StartTime, EndTime, RepeatDays, IsEnabled)
        VALUES (@LivingLightID, 'Late Night Ambient', '19:00:00', '00:00:00', 'Fri,Sat', 0);
    END;
END;
GO
