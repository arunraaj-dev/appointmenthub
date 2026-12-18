IF DB_ID(N'AppointmentHubDB') IS NULL
BEGIN
    ;THROW 51004, 'AppointmentHubDB must exist before applying this migration.', 1;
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
    ;THROW 51005, 'The Organization Setup and hours-state migrations must be applied before this migration.', 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Organization_Register
    @DisplayName NVARCHAR(120),
    @Email NVARCHAR(254),
    @NormalizedEmail NVARCHAR(254),
    @PasswordHash NVARCHAR(512),
    @OrganizationName NVARCHAR(160),
    @BusinessType NVARCHAR(80),
    @ContactEmail NVARCHAR(254),
    @LocationName NVARCHAR(120),
    @AddressLine1 NVARCHAR(200),
    @City NVARCHAR(100),
    @TimeZoneId NVARCHAR(100),
    @ContactPhone NVARCHAR(32) = NULL,
    @AddressLine2 NVARCHAR(200) = NULL,
    @Region NVARCHAR(100) = NULL,
    @PostalCode NVARCHAR(20) = NULL,
    @CountryCode CHAR(2) = 'IN'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@DisplayName)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@Email)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@NormalizedEmail)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@PasswordHash)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@OrganizationName)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@BusinessType)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@ContactEmail)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@LocationName)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@AddressLine1)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@City)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@TimeZoneId)), N'') IS NULL
       OR NULLIF(LTRIM(RTRIM(@CountryCode)), '') IS NULL
    BEGIN
        ;THROW 51100, 'Required registration values cannot be empty.', 1;
    END;

    DECLARE @UserId BIGINT;
    DECLARE @OrganizationId BIGINT;
    DECLARE @LocationId BIGINT;

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO dbo.Users
        (
            DisplayName,
            Email,
            NormalizedEmail,
            PasswordHash
        )
        VALUES
        (
            @DisplayName,
            @Email,
            @NormalizedEmail,
            @PasswordHash
        );

        SET @UserId = CONVERT(BIGINT, SCOPE_IDENTITY());

        INSERT INTO dbo.Organizations
        (
            OrganizationName,
            BusinessType,
            ContactEmail,
            ContactPhone
        )
        VALUES
        (
            @OrganizationName,
            @BusinessType,
            @ContactEmail,
            @ContactPhone
        );

        SET @OrganizationId = CONVERT(BIGINT, SCOPE_IDENTITY());

        INSERT INTO dbo.OrganizationUsers
        (
            OrganizationId,
            UserId,
            RoleCode
        )
        VALUES
        (
            @OrganizationId,
            @UserId,
            'Owner'
        );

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
            1
        );

        SET @LocationId = CONVERT(BIGINT, SCOPE_IDENTITY());

        COMMIT TRANSACTION;

        SELECT
            @UserId AS UserId,
            @OrganizationId AS OrganizationId,
            @LocationId AS LocationId;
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
