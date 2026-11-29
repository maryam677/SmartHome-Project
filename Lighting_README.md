# Lighting Module — ADO.NET & GDI+ Implementation (Person 5)

## Overview
The Lighting module has been upgraded from an in-memory UI to a full SQL Server-connected module using **ADO.NET (`Microsoft.Data.SqlClient`)** and the shared `WinFormsApp2.Data.DatabaseConnection` class, while preserving all existing room cards, quick actions, and GDI+ lighting visualizations.

## Database Schema
Scripts are located in `Database/`:
1. **`Database/LightingTables.sql`**
   - `dbo.LightingSettings`: `LightingID` (PK), `DeviceID` (FK -> `Devices.DeviceID`), `Brightness` (0–100), `Color`, `LightingMode`, `IsOn`, `LastUpdated`.
   - `dbo.LightingSchedules`: `ScheduleID` (PK), `LightingID` (FK -> `LightingSettings.LightingID`), `ScheduleName`, `StartTime` (`TIME`), `EndTime` (`TIME`), `RepeatDays`, `IsEnabled`.
2. **`Database/LightingSampleData.sql`**
   - Ensures Lighting devices exist in `dbo.Devices` for Living Room, Bedroom, Kitchen, and Bathroom, then seeds `LightingSettings` and `LightingSchedules`.

## Architecture & Files
- **Models**:
  - `Models/Lighting.cs` (`LightingSetting`)
  - `Models/LightingSchedule.cs` (`LightingSchedule`)
- **Data Access (`DataAccess/`)**:
  - `DataAccess/LightingRepository.cs`: Parameterized SQL queries, `SqlDataAdapter.Fill` (`DataTable`), `ExecuteReader`, `ExecuteScalar` (counts), `ExecuteNonQuery`, `GROUP BY` room counts, and `BeginTransaction()` / `Commit()` / `Rollback()` for deleting `LightingSettings` along with its `LightingSchedules`.
  - `DataAccess/LightingScheduleRepository.cs`: Full parameterized CRUD and `DataTable` loading for `LightingSchedules`.
- **UI & GDI+ (`Controls/`, `Popups/`, `UserControls/`)**:
  - `Controls/LightingStatsPanel.cs`: GDI+ live statistics panel (Total Lights, Lights On/Off ratio bar, and Lights per Room bar chart from SQL Server).
  - `Popups/AddLightingForm.cs`: Modal form to add `LightingSettings` with `TrackBar`, `ColorDialog`, `ComboBox`, and input validation.
  - `Popups/LightingScheduleForm.cs`: Modal form to add/edit `LightingSchedules` with `DateTimePicker` (`Time` format) supporting overnight schedules (rejecting only `StartTime == EndTime`).
  - `UserControls/LightingDatabaseSectionControl.cs`: Search (`TextBox`), Room & Status filters (`ComboBox`), `BindingSource` + `DataGridView` data binding, inline editing, delete confirmation, and `SqlException` handling.
  - `UserControls/LightingDashboardUserControl.cs` & `.Designer.cs`: Hosts `LightingDatabaseSectionControl` below `visualizationPanel` and syncs SQL Server changes to the live room cards and GDI+ graphs.

## Setup Order
1. Run Person 1's shared scripts: `01_CreateDatabase.sql`, `02_CreateCoreTables.sql`, `03_InsertSampleData.sql`.
2. Run Lighting scripts: `LightingTables.sql`, `LightingSampleData.sql`.
3. Build and run `SmartHome.sln`.
