IF DB_ID(N'AppointmentHubDB') IS NULL
BEGIN
    ;THROW 51020, 'AppointmentHubDB must exist before applying this migration.', 1;
END;
GO

USE [AppointmentHubDB];
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Organizations', N'U') IS NULL
   OR OBJECT_ID(N'dbo.OrganizationUsers', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Locations', N'U') IS NULL
   OR COL_LENGTH(N'dbo.Locations', N'BusinessHoursConfiguredAtUtc') IS NULL
BEGIN
    ;THROW 51021, 'The Organization Setup migrations must be applied before this migration.', 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Location_Create
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @LocationName NVARCHAR(120),
    @AddressLine1 NVARCHAR(200),
    @City NVARCHAR(100),
    @TimeZoneId NVARCHAR(100),
    @AddressLine2 NVARCHAR(200) = NULL,
    @Region NVARCHAR(100) = NULL,
    @PostalCode NVARCHAR(20) = NULL,
    @CountryCode CHAR(2) = 'IN'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@LocationName)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@AddressLine1)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@City)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@TimeZoneId)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@CountryCode)), '') IS NULL
    BEGIN
        ;THROW 51120, 'Required location values cannot be empty.', 1;
    END;

    DECLARE @LocationId BIGINT;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.Users AS u WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN dbo.OrganizationUsers AS ou WITH (UPDLOCK, HOLDLOCK)
                ON ou.UserId = u.UserId
            INNER JOIN dbo.Organizations AS o WITH (UPDLOCK, HOLDLOCK)
                ON o.OrganizationId = ou.OrganizationId
            WHERE u.UserId = @UserId
              AND ou.OrganizationId = @OrganizationId
              AND u.IsActive = 1
              AND ou.IsActive = 1
              AND ou.RoleCode IN ('Owner', 'Admin')
              AND o.IsActive = 1
        )
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN;
        END;

        INSERT INTO dbo.Locations
        (
            OrganizationId,
            LocationName,
            AddressLine1,
            AddressLine2,
            City,
            Region,
            PostalCode,
            CountryCode,
            TimeZoneId,
            IsDefault
        )
        VALUES
        (
            @OrganizationId,
            @LocationName,
            @AddressLine1,
            @AddressLine2,
            @City,
            @Region,
            @PostalCode,
            @CountryCode,
            @TimeZoneId,
            0
        );

        SET @LocationId = CONVERT(BIGINT, SCOPE_IDENTITY());

        COMMIT TRANSACTION;

        SELECT
            LocationId,
            LocationName,
            AddressLine1,
            AddressLine2,
            City,
            Region,
            PostalCode,
            CountryCode,
            TimeZoneId,
            IsDefault,
            BusinessHoursConfiguredAtUtc
        FROM dbo.Locations
        WHERE LocationId = @LocationId
          AND OrganizationId = @OrganizationId;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
        BEGIN
            ROLLBACK TRANSACTION;
        END;

        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Location_GetByMembership
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @LocationId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        l.LocationId,
        l.LocationName,
        l.AddressLine1,
        l.AddressLine2,
        l.City,
        l.Region,
        l.PostalCode,
        l.CountryCode,
        l.TimeZoneId,
        l.IsDefault,
        l.BusinessHoursConfiguredAtUtc
    FROM dbo.Users AS u
    INNER JOIN dbo.OrganizationUsers AS ou
        ON ou.UserId = u.UserId
    INNER JOIN dbo.Organizations AS o
        ON o.OrganizationId = ou.OrganizationId
    INNER JOIN dbo.Locations AS l
        ON l.OrganizationId = ou.OrganizationId
    WHERE u.UserId = @UserId
      AND ou.OrganizationId = @OrganizationId
      AND l.LocationId = @LocationId
      AND u.IsActive = 1
      AND ou.IsActive = 1
      AND o.IsActive = 1
      AND l.IsActive = 1;
END;
GO
