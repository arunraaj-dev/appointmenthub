IF DB_ID(N'AppointmentHubDB') IS NULL
BEGIN
    ;THROW 51030, 'AppointmentHubDB must exist before applying this migration.', 1;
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
    ;THROW 51031, 'The Organization Setup migrations must be applied before this migration.', 1;
END;
GO

IF OBJECT_ID(N'dbo.Services', N'U') IS NOT NULL
   OR OBJECT_ID(N'dbo.ServiceLocationOffers', N'U') IS NOT NULL
BEGIN
    ;THROW 51032, 'Service Management migration cannot run because one or more target tables already exist.', 1;
END;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    CREATE TABLE dbo.Services
    (
        ServiceId BIGINT IDENTITY(1,1) NOT NULL,
        OrganizationId BIGINT NOT NULL,
        Name NVARCHAR(120) NOT NULL,
        Description NVARCHAR(500) NULL,
        IsActive BIT NOT NULL
            CONSTRAINT DF_Services_IsActive DEFAULT (1),
        CreatedAtUtc DATETIME2(3) NOT NULL
            CONSTRAINT DF_Services_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2(3) NULL,
        RowVersion ROWVERSION NOT NULL,

        CONSTRAINT PK_Services PRIMARY KEY CLUSTERED (ServiceId),
        CONSTRAINT UQ_Services_OrganizationId_ServiceId
            UNIQUE (OrganizationId, ServiceId),
        CONSTRAINT FK_Services_Organizations
            FOREIGN KEY (OrganizationId)
            REFERENCES dbo.Organizations (OrganizationId)
    );

    CREATE INDEX IX_Services_OrganizationId_IsActive
        ON dbo.Services (OrganizationId, IsActive);

    CREATE TABLE dbo.ServiceLocationOffers
    (
        OrganizationId BIGINT NOT NULL,
        ServiceId BIGINT NOT NULL,
        LocationId BIGINT NOT NULL,
        DurationMinutes SMALLINT NOT NULL,
        Price DECIMAL(10,2) NOT NULL,
        IsActive BIT NOT NULL
            CONSTRAINT DF_ServiceLocationOffers_IsActive DEFAULT (1),
        CreatedAtUtc DATETIME2(3) NOT NULL
            CONSTRAINT DF_ServiceLocationOffers_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2(3) NULL,

        CONSTRAINT PK_ServiceLocationOffers
            PRIMARY KEY CLUSTERED (OrganizationId, ServiceId, LocationId),
        CONSTRAINT FK_ServiceLocationOffers_Services
            FOREIGN KEY (OrganizationId, ServiceId)
            REFERENCES dbo.Services (OrganizationId, ServiceId),
        CONSTRAINT FK_ServiceLocationOffers_Locations
            FOREIGN KEY (OrganizationId, LocationId)
            REFERENCES dbo.Locations (OrganizationId, LocationId),
        CONSTRAINT CK_ServiceLocationOffers_DurationMinutes
            CHECK (DurationMinutes BETWEEN 1 AND 1440),
        CONSTRAINT CK_ServiceLocationOffers_Price
            CHECK (Price >= 0)
    );

    CREATE INDEX IX_ServiceLocationOffers_OrganizationId_LocationId_IsActive
        ON dbo.ServiceLocationOffers (OrganizationId, LocationId, IsActive)
        INCLUDE (ServiceId, DurationMinutes, Price);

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

CREATE OR ALTER PROCEDURE dbo.usp_Service_Get
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @ServiceId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IsAuthorized BIT = 0;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Users AS u
        INNER JOIN dbo.OrganizationUsers AS ou
            ON ou.UserId = u.UserId
        INNER JOIN dbo.Organizations AS o
            ON o.OrganizationId = ou.OrganizationId
        WHERE u.UserId = @UserId
          AND ou.OrganizationId = @OrganizationId
          AND u.IsActive = 1
          AND ou.IsActive = 1
          AND ou.RoleCode IN ('Owner', 'Admin')
          AND o.IsActive = 1
    )
    BEGIN
        SET @IsAuthorized = 1;
    END;

    SELECT @IsAuthorized AS IsAuthorized;

    SELECT
        ServiceId,
        Name,
        Description,
        IsActive
    FROM dbo.Services
    WHERE OrganizationId = @OrganizationId
      AND (@ServiceId IS NULL OR ServiceId = @ServiceId)
      AND @IsAuthorized = 1
    ORDER BY Name, ServiceId;

    SELECT
        offer.ServiceId,
        offer.LocationId,
        location.LocationName,
        offer.DurationMinutes,
        offer.Price,
        offer.IsActive
    FROM dbo.ServiceLocationOffers AS offer
    INNER JOIN dbo.Locations AS location
        ON location.OrganizationId = offer.OrganizationId
       AND location.LocationId = offer.LocationId
    WHERE offer.OrganizationId = @OrganizationId
      AND (@ServiceId IS NULL OR offer.ServiceId = @ServiceId)
      AND @IsAuthorized = 1
    ORDER BY offer.ServiceId, location.LocationName, offer.LocationId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Service_Create
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @Name NVARCHAR(120),
    @Description NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@Name)), N'') IS NULL
    BEGIN
        ;THROW 51130, 'Service name cannot be empty.', 1;
    END;

    DECLARE @ServiceId BIGINT;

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

        INSERT INTO dbo.Services (OrganizationId, Name, Description)
        VALUES (@OrganizationId, @Name, @Description);

        SET @ServiceId = CONVERT(BIGINT, SCOPE_IDENTITY());

        COMMIT TRANSACTION;

        SELECT ServiceId, Name, Description, IsActive
        FROM dbo.Services
        WHERE ServiceId = @ServiceId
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

CREATE OR ALTER PROCEDURE dbo.usp_Service_Update
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @ServiceId BIGINT,
    @Name NVARCHAR(120),
    @Description NVARCHAR(500) = NULL,
    @IsActive BIT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@Name)), N'') IS NULL
    BEGIN
        ;THROW 51131, 'Service name cannot be empty.', 1;
    END;

    UPDATE service
    SET Name = @Name,
        Description = @Description,
        IsActive = @IsActive,
        UpdatedAtUtc = SYSUTCDATETIME()
    FROM dbo.Services AS service
    WHERE service.ServiceId = @ServiceId
      AND service.OrganizationId = @OrganizationId
      AND EXISTS
      (
          SELECT 1
          FROM dbo.Users AS u
          INNER JOIN dbo.OrganizationUsers AS ou
              ON ou.UserId = u.UserId
          INNER JOIN dbo.Organizations AS o
              ON o.OrganizationId = ou.OrganizationId
          WHERE u.UserId = @UserId
            AND ou.OrganizationId = @OrganizationId
            AND u.IsActive = 1
            AND ou.IsActive = 1
            AND ou.RoleCode IN ('Owner', 'Admin')
            AND o.IsActive = 1
      );

    SELECT CAST(CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Service_Deactivate
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @ServiceId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE service
    SET IsActive = 0,
        UpdatedAtUtc = SYSUTCDATETIME()
    FROM dbo.Services AS service
    WHERE service.ServiceId = @ServiceId
      AND service.OrganizationId = @OrganizationId
      AND EXISTS
      (
          SELECT 1
          FROM dbo.Users AS u
          INNER JOIN dbo.OrganizationUsers AS ou
              ON ou.UserId = u.UserId
          INNER JOIN dbo.Organizations AS o
              ON o.OrganizationId = ou.OrganizationId
          WHERE u.UserId = @UserId
            AND ou.OrganizationId = @OrganizationId
            AND u.IsActive = 1
            AND ou.IsActive = 1
            AND ou.RoleCode IN ('Owner', 'Admin')
            AND o.IsActive = 1
      );

    SELECT CAST(CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Service_SetLocationOffer
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @ServiceId BIGINT,
    @LocationId BIGINT,
    @DurationMinutes SMALLINT,
    @Price DECIMAL(10,2),
    @IsActive BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @DurationMinutes NOT BETWEEN 1 AND 1440 OR @Price < 0
    BEGIN
        ;THROW 51132, 'Service duration or price is outside the allowed range.', 1;
    END;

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
            INNER JOIN dbo.Services AS service WITH (UPDLOCK, HOLDLOCK)
                ON service.OrganizationId = ou.OrganizationId
            INNER JOIN dbo.Locations AS location WITH (UPDLOCK, HOLDLOCK)
                ON location.OrganizationId = ou.OrganizationId
            WHERE u.UserId = @UserId
              AND ou.OrganizationId = @OrganizationId
              AND service.ServiceId = @ServiceId
              AND location.LocationId = @LocationId
              AND u.IsActive = 1
              AND ou.IsActive = 1
              AND ou.RoleCode IN ('Owner', 'Admin')
              AND o.IsActive = 1
              AND location.IsActive = 1
        )
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN;
        END;

        IF EXISTS
        (
            SELECT 1
            FROM dbo.ServiceLocationOffers WITH (UPDLOCK, HOLDLOCK)
            WHERE OrganizationId = @OrganizationId
              AND ServiceId = @ServiceId
              AND LocationId = @LocationId
        )
        BEGIN
            UPDATE dbo.ServiceLocationOffers
            SET DurationMinutes = @DurationMinutes,
                Price = @Price,
                IsActive = @IsActive,
                UpdatedAtUtc = SYSUTCDATETIME()
            WHERE OrganizationId = @OrganizationId
              AND ServiceId = @ServiceId
              AND LocationId = @LocationId;
        END
        ELSE
        BEGIN
            INSERT INTO dbo.ServiceLocationOffers
            (
                OrganizationId,
                ServiceId,
                LocationId,
                DurationMinutes,
                Price,
                IsActive
            )
            VALUES
            (
                @OrganizationId,
                @ServiceId,
                @LocationId,
                @DurationMinutes,
                @Price,
                @IsActive
            );
        END;

        COMMIT TRANSACTION;

        SELECT
            offer.LocationId,
            location.LocationName,
            offer.DurationMinutes,
            offer.Price,
            offer.IsActive
        FROM dbo.ServiceLocationOffers AS offer
        INNER JOIN dbo.Locations AS location
            ON location.OrganizationId = offer.OrganizationId
           AND location.LocationId = offer.LocationId
        WHERE offer.OrganizationId = @OrganizationId
          AND offer.ServiceId = @ServiceId
          AND offer.LocationId = @LocationId;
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

CREATE OR ALTER PROCEDURE dbo.usp_Service_DeactivateLocationOffer
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @ServiceId BIGINT,
    @LocationId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE offer
    SET IsActive = 0,
        UpdatedAtUtc = SYSUTCDATETIME()
    FROM dbo.ServiceLocationOffers AS offer
    WHERE offer.OrganizationId = @OrganizationId
      AND offer.ServiceId = @ServiceId
      AND offer.LocationId = @LocationId
      AND EXISTS
      (
          SELECT 1
          FROM dbo.Users AS u
          INNER JOIN dbo.OrganizationUsers AS ou
              ON ou.UserId = u.UserId
          INNER JOIN dbo.Organizations AS o
              ON o.OrganizationId = ou.OrganizationId
          WHERE u.UserId = @UserId
            AND ou.OrganizationId = @OrganizationId
            AND u.IsActive = 1
            AND ou.IsActive = 1
            AND ou.RoleCode IN ('Owner', 'Admin')
            AND o.IsActive = 1
      );

    SELECT CAST(CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS BIT);
END;
GO
