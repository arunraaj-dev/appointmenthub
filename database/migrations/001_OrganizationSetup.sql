IF DB_ID(N'AppointmentHubDB') IS NULL
BEGIN
    EXEC(N'CREATE DATABASE [AppointmentHubDB];');
END;
GO

USE [AppointmentHubDB];
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL
   OR OBJECT_ID(N'dbo.Organizations', N'U') IS NOT NULL
   OR OBJECT_ID(N'dbo.OrganizationUsers', N'U') IS NOT NULL
   OR OBJECT_ID(N'dbo.Locations', N'U') IS NOT NULL
   OR OBJECT_ID(N'dbo.LocationBusinessHours', N'U') IS NOT NULL
BEGIN
    ;THROW 51000, 'Organization Setup migration cannot run because one or more target tables already exist.', 1;
END;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    CREATE TABLE dbo.Users
    (
        UserId BIGINT IDENTITY(1,1) NOT NULL,
        DisplayName NVARCHAR(120) NOT NULL,
        Email NVARCHAR(254) NOT NULL,
        NormalizedEmail NVARCHAR(254) NOT NULL,
        PasswordHash NVARCHAR(512) NOT NULL,
        IsActive BIT NOT NULL
            CONSTRAINT DF_Users_IsActive DEFAULT (1),
        CreatedAtUtc DATETIME2(3) NOT NULL
            CONSTRAINT DF_Users_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2(3) NULL,
        RowVersion ROWVERSION NOT NULL,

        CONSTRAINT PK_Users PRIMARY KEY CLUSTERED (UserId),
        CONSTRAINT UQ_Users_NormalizedEmail UNIQUE (NormalizedEmail)
    );

    CREATE TABLE dbo.Organizations
    (
        OrganizationId BIGINT IDENTITY(1,1) NOT NULL,
        OrganizationName NVARCHAR(160) NOT NULL,
        BusinessType NVARCHAR(80) NOT NULL,
        ContactEmail NVARCHAR(254) NOT NULL,
        ContactPhone NVARCHAR(32) NULL,
        BaseCurrencyCode CHAR(3) NOT NULL
            CONSTRAINT DF_Organizations_BaseCurrencyCode DEFAULT ('INR'),
        IsActive BIT NOT NULL
            CONSTRAINT DF_Organizations_IsActive DEFAULT (1),
        CreatedAtUtc DATETIME2(3) NOT NULL
            CONSTRAINT DF_Organizations_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2(3) NULL,
        RowVersion ROWVERSION NOT NULL,

        CONSTRAINT PK_Organizations PRIMARY KEY CLUSTERED (OrganizationId),
        CONSTRAINT CK_Organizations_BaseCurrencyCode
            CHECK (BaseCurrencyCode = 'INR')
    );

    CREATE TABLE dbo.OrganizationUsers
    (
        OrganizationId BIGINT NOT NULL,
        UserId BIGINT NOT NULL,
        RoleCode VARCHAR(20) NOT NULL,
        IsActive BIT NOT NULL
            CONSTRAINT DF_OrganizationUsers_IsActive DEFAULT (1),
        CreatedAtUtc DATETIME2(3) NOT NULL
            CONSTRAINT DF_OrganizationUsers_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_OrganizationUsers
            PRIMARY KEY CLUSTERED (OrganizationId, UserId),
        CONSTRAINT FK_OrganizationUsers_Organizations
            FOREIGN KEY (OrganizationId)
            REFERENCES dbo.Organizations (OrganizationId),
        CONSTRAINT FK_OrganizationUsers_Users
            FOREIGN KEY (UserId)
            REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_OrganizationUsers_RoleCode
            CHECK (RoleCode IN ('Owner', 'Admin', 'Staff'))
    );

    CREATE INDEX IX_OrganizationUsers_UserId
        ON dbo.OrganizationUsers (UserId, IsActive);

    CREATE TABLE dbo.Locations
    (
        LocationId BIGINT IDENTITY(1,1) NOT NULL,
        OrganizationId BIGINT NOT NULL,
        LocationName NVARCHAR(120) NOT NULL,
        AddressLine1 NVARCHAR(200) NOT NULL,
        AddressLine2 NVARCHAR(200) NULL,
        City NVARCHAR(100) NOT NULL,
        Region NVARCHAR(100) NULL,
        PostalCode NVARCHAR(20) NULL,
        CountryCode CHAR(2) NOT NULL
            CONSTRAINT DF_Locations_CountryCode DEFAULT ('IN'),
        TimeZoneId NVARCHAR(100) NOT NULL,
        IsDefault BIT NOT NULL
            CONSTRAINT DF_Locations_IsDefault DEFAULT (0),
        IsActive BIT NOT NULL
            CONSTRAINT DF_Locations_IsActive DEFAULT (1),
        CreatedAtUtc DATETIME2(3) NOT NULL
            CONSTRAINT DF_Locations_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2(3) NULL,
        RowVersion ROWVERSION NOT NULL,

        CONSTRAINT PK_Locations PRIMARY KEY CLUSTERED (LocationId),
        CONSTRAINT FK_Locations_Organizations
            FOREIGN KEY (OrganizationId)
            REFERENCES dbo.Organizations (OrganizationId),
        CONSTRAINT UQ_Locations_OrganizationId_LocationId
            UNIQUE (OrganizationId, LocationId)
    );

    CREATE UNIQUE INDEX UX_Locations_OneDefaultPerOrganization
        ON dbo.Locations (OrganizationId)
        WHERE IsDefault = 1;

    -- DayOfWeek follows ISO-8601: 1 = Monday and 7 = Sunday. No rows means closed.
    CREATE TABLE dbo.LocationBusinessHours
    (
        LocationBusinessHoursId BIGINT IDENTITY(1,1) NOT NULL,
        LocationId BIGINT NOT NULL,
        DayOfWeek TINYINT NOT NULL,
        IntervalNumber TINYINT NOT NULL,
        OpensAt TIME(0) NOT NULL,
        ClosesAt TIME(0) NOT NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL
            CONSTRAINT DF_LocationBusinessHours_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2(3) NULL,

        CONSTRAINT PK_LocationBusinessHours
            PRIMARY KEY CLUSTERED (LocationBusinessHoursId),
        CONSTRAINT FK_LocationBusinessHours_Locations
            FOREIGN KEY (LocationId)
            REFERENCES dbo.Locations (LocationId),
        CONSTRAINT UQ_LocationBusinessHours_Location_Day_Interval
            UNIQUE (LocationId, DayOfWeek, IntervalNumber),
        CONSTRAINT CK_LocationBusinessHours_DayOfWeek
            CHECK (DayOfWeek BETWEEN 1 AND 7),
        CONSTRAINT CK_LocationBusinessHours_IntervalNumber
            CHECK (IntervalNumber >= 1),
        CONSTRAINT CK_LocationBusinessHours_OpenBeforeClose
            CHECK (OpensAt < ClosesAt)
    );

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
