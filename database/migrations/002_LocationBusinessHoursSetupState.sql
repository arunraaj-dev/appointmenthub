IF DB_ID(N'AppointmentHubDB') IS NULL
BEGIN
    ;THROW 51001, 'AppointmentHubDB must exist before applying this migration.', 1;
END;
GO

USE [AppointmentHubDB];
GO

IF OBJECT_ID(N'dbo.Locations', N'U') IS NULL
   OR OBJECT_ID(N'dbo.LocationBusinessHours', N'U') IS NULL
BEGIN
    ;THROW 51002, 'The Organization Setup migration must be applied before this migration.', 1;
END;

IF COL_LENGTH(N'dbo.Locations', N'BusinessHoursConfiguredAtUtc') IS NOT NULL
BEGIN
    ;THROW 51003, 'BusinessHoursConfiguredAtUtc already exists; this migration cannot be applied twice.', 1;
END;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    ALTER TABLE dbo.Locations
        ADD BusinessHoursConfiguredAtUtc DATETIME2(3) NULL;

    EXEC sys.sp_executesql N'
        UPDATE location
        SET BusinessHoursConfiguredAtUtc = SYSUTCDATETIME()
        FROM dbo.Locations AS location
        WHERE EXISTS
        (
            SELECT 1
            FROM dbo.LocationBusinessHours AS hours
            WHERE hours.LocationId = location.LocationId
        );';

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
    BEGIN
        ROLLBACK TRANSACTION;
    END;

    THROW;
END CATCH;
GO
