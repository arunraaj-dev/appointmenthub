IF DB_ID(N'AppointmentHubDB') IS NULL
BEGIN
    ;THROW 51060, 'AppointmentHubDB must exist before applying this migration.', 1;
END;
GO

USE [AppointmentHubDB];
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Organizations', N'U') IS NULL
   OR OBJECT_ID(N'dbo.OrganizationUsers', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Locations', N'U') IS NULL
   OR OBJECT_ID(N'dbo.StaffLocationAssignments', N'U') IS NULL
   OR OBJECT_ID(N'dbo.StaffWorkSchedules', N'U') IS NULL
BEGIN
    ;THROW 51061, 'Organization Setup, Staff Management, and Staff Work Schedules migrations must be applied before this migration.', 1;
END;
GO

IF OBJECT_ID(N'dbo.StaffTimeOff', N'U') IS NOT NULL
BEGIN
    ;THROW 51062, 'Staff Time Off migration cannot run because the target table already exists.', 1;
END;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    CREATE TABLE dbo.StaffTimeOff
    (
        TimeOffId BIGINT IDENTITY(1,1) NOT NULL,
        OrganizationId BIGINT NOT NULL,
        UserId BIGINT NOT NULL,
        LocationId BIGINT NOT NULL,
        StartDate DATE NOT NULL,
        EndDate DATE NOT NULL,
        StartTime TIME(0) NULL,
        EndTime TIME(0) NULL,
        ReasonCode VARCHAR(20) NOT NULL,
        Note NVARCHAR(500) NULL,
        IsActive BIT NOT NULL
            CONSTRAINT DF_StaffTimeOff_IsActive DEFAULT (1),
        CreatedAtUtc DATETIME2(3) NOT NULL
            CONSTRAINT DF_StaffTimeOff_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2(3) NULL,

        CONSTRAINT PK_StaffTimeOff PRIMARY KEY CLUSTERED (TimeOffId),
        CONSTRAINT FK_StaffTimeOff_Assignments
            FOREIGN KEY (OrganizationId, UserId, LocationId)
            REFERENCES dbo.StaffLocationAssignments (OrganizationId, UserId, LocationId),
        CONSTRAINT CK_StaffTimeOff_DateRange
            CHECK (EndDate >= StartDate),
        CONSTRAINT CK_StaffTimeOff_PartialDay
            CHECK
            (
                (StartTime IS NULL AND EndTime IS NULL)
                OR
                (
                    StartTime IS NOT NULL
                    AND EndTime IS NOT NULL
                    AND StartDate = EndDate
                    AND StartTime < EndTime
                )
            ),
        CONSTRAINT CK_StaffTimeOff_ReasonCode
            CHECK (ReasonCode IN ('Vacation', 'SickLeave', 'Personal', 'Other'))
    );

    CREATE INDEX IX_StaffTimeOff_Organization_Staff_Location_Dates
        ON dbo.StaffTimeOff
        (
            OrganizationId,
            UserId,
            LocationId,
            IsActive,
            StartDate,
            EndDate
        )
        INCLUDE (StartTime, EndTime, ReasonCode);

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

CREATE OR ALTER PROCEDURE dbo.usp_StaffTimeOff_Get
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @StaffUserId BIGINT,
    @LocationId BIGINT,
    @FromDate DATE,
    @ToDate DATE,
    @TimeOffId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IsAccessible BIT = 0;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Users AS manager
        INNER JOIN dbo.OrganizationUsers AS managerMembership
            ON managerMembership.UserId = manager.UserId
        INNER JOIN dbo.Organizations AS organization
            ON organization.OrganizationId = managerMembership.OrganizationId
        INNER JOIN dbo.Users AS staff
            ON staff.UserId = @StaffUserId
        INNER JOIN dbo.OrganizationUsers AS staffMembership
            ON staffMembership.UserId = staff.UserId
           AND staffMembership.OrganizationId = organization.OrganizationId
        INNER JOIN dbo.StaffLocationAssignments AS assignment
            ON assignment.OrganizationId = organization.OrganizationId
           AND assignment.UserId = staff.UserId
           AND assignment.LocationId = @LocationId
        INNER JOIN dbo.Locations AS location
            ON location.OrganizationId = organization.OrganizationId
           AND location.LocationId = assignment.LocationId
        WHERE manager.UserId = @UserId
          AND managerMembership.OrganizationId = @OrganizationId
          AND staffMembership.OrganizationId = @OrganizationId
          AND manager.IsActive = 1
          AND managerMembership.IsActive = 1
          AND managerMembership.RoleCode IN ('Owner', 'Admin')
          AND organization.IsActive = 1
          AND staff.IsActive = 1
          AND staffMembership.IsActive = 1
          AND staffMembership.RoleCode IN ('Staff', 'Admin')
          AND assignment.IsActive = 1
          AND location.IsActive = 1
    )
    BEGIN
        SET @IsAccessible = 1;
    END;

    SELECT @IsAccessible AS IsAccessible;

    SELECT
        timeOff.TimeOffId,
        timeOff.UserId AS StaffUserId,
        timeOff.LocationId,
        location.TimeZoneId AS LocationTimeZoneId,
        timeOff.StartDate,
        timeOff.EndDate,
        timeOff.StartTime,
        timeOff.EndTime,
        timeOff.ReasonCode,
        timeOff.Note,
        timeOff.IsActive,
        timeOff.CreatedAtUtc
    FROM dbo.StaffTimeOff AS timeOff
    INNER JOIN dbo.Locations AS location
        ON location.OrganizationId = timeOff.OrganizationId
       AND location.LocationId = timeOff.LocationId
    WHERE timeOff.OrganizationId = @OrganizationId
      AND timeOff.UserId = @StaffUserId
      AND timeOff.LocationId = @LocationId
      AND timeOff.IsActive = 1
      AND @IsAccessible = 1
      AND
      (
          (@TimeOffId IS NOT NULL AND timeOff.TimeOffId = @TimeOffId)
          OR
          (
              @TimeOffId IS NULL
              AND timeOff.StartDate <= @ToDate
              AND timeOff.EndDate >= @FromDate
          )
      )
    ORDER BY timeOff.StartDate, timeOff.StartTime, timeOff.TimeOffId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_StaffTimeOff_Create
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @StaffUserId BIGINT,
    @LocationId BIGINT,
    @StartDate DATE,
    @EndDate DATE,
    @StartTime TIME(0) = NULL,
    @EndTime TIME(0) = NULL,
    @ReasonCode VARCHAR(20),
    @Note NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @StartDate IS NULL
       OR @EndDate IS NULL
       OR @ReasonCode IS NULL
       OR @EndDate < @StartDate
       OR
       (
           (@StartTime IS NULL AND @EndTime IS NOT NULL)
           OR (@StartTime IS NOT NULL AND @EndTime IS NULL)
       )
       OR (@StartTime IS NOT NULL AND (@StartDate <> @EndDate OR @StartTime >= @EndTime))
       OR @ReasonCode NOT IN ('Vacation', 'SickLeave', 'Personal', 'Other')
    BEGIN
        ;THROW 51161, 'Staff time-off details are invalid.', 1;
    END;

    DECLARE @TimeOffId BIGINT;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.Users AS manager WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN dbo.OrganizationUsers AS managerMembership WITH (UPDLOCK, HOLDLOCK)
                ON managerMembership.UserId = manager.UserId
            INNER JOIN dbo.Organizations AS organization WITH (UPDLOCK, HOLDLOCK)
                ON organization.OrganizationId = managerMembership.OrganizationId
            INNER JOIN dbo.Users AS staff WITH (UPDLOCK, HOLDLOCK)
                ON staff.UserId = @StaffUserId
            INNER JOIN dbo.OrganizationUsers AS staffMembership WITH (UPDLOCK, HOLDLOCK)
                ON staffMembership.UserId = staff.UserId
               AND staffMembership.OrganizationId = organization.OrganizationId
            INNER JOIN dbo.StaffLocationAssignments AS assignment WITH (UPDLOCK, HOLDLOCK)
                ON assignment.OrganizationId = organization.OrganizationId
               AND assignment.UserId = staff.UserId
               AND assignment.LocationId = @LocationId
            INNER JOIN dbo.Locations AS location WITH (UPDLOCK, HOLDLOCK)
                ON location.OrganizationId = organization.OrganizationId
               AND location.LocationId = assignment.LocationId
            WHERE manager.UserId = @UserId
              AND managerMembership.OrganizationId = @OrganizationId
              AND staffMembership.OrganizationId = @OrganizationId
              AND manager.IsActive = 1
              AND managerMembership.IsActive = 1
              AND managerMembership.RoleCode IN ('Owner', 'Admin')
              AND organization.IsActive = 1
              AND staff.IsActive = 1
              AND staffMembership.IsActive = 1
              AND staffMembership.RoleCode IN ('Staff', 'Admin')
              AND assignment.IsActive = 1
              AND location.IsActive = 1
        )
        BEGIN
            ROLLBACK TRANSACTION;
            RETURN;
        END;

        IF EXISTS
        (
            SELECT 1
            FROM dbo.StaffTimeOff AS existing WITH (UPDLOCK, HOLDLOCK)
            WHERE existing.OrganizationId = @OrganizationId
              AND existing.UserId = @StaffUserId
              AND existing.LocationId = @LocationId
              AND existing.IsActive = 1
              AND existing.StartDate <= @EndDate
              AND existing.EndDate >= @StartDate
              AND
              (
                  existing.StartTime IS NULL
                  OR @StartTime IS NULL
                  OR
                  (
                      existing.StartDate = @StartDate
                      AND @StartDate = @EndDate
                      AND @StartTime < existing.EndTime
                      AND existing.StartTime < @EndTime
                  )
              )
        )
        BEGIN
            ;THROW 51160, 'Staff time off overlaps an existing active entry.', 1;
        END;

        INSERT INTO dbo.StaffTimeOff
        (
            OrganizationId,
            UserId,
            LocationId,
            StartDate,
            EndDate,
            StartTime,
            EndTime,
            ReasonCode,
            Note
        )
        VALUES
        (
            @OrganizationId,
            @StaffUserId,
            @LocationId,
            @StartDate,
            @EndDate,
            @StartTime,
            @EndTime,
            @ReasonCode,
            @Note
        );

        SET @TimeOffId = CONVERT(BIGINT, SCOPE_IDENTITY());

        COMMIT TRANSACTION;

        SELECT
            timeOff.TimeOffId,
            timeOff.UserId AS StaffUserId,
            timeOff.LocationId,
            location.TimeZoneId AS LocationTimeZoneId,
            timeOff.StartDate,
            timeOff.EndDate,
            timeOff.StartTime,
            timeOff.EndTime,
            timeOff.ReasonCode,
            timeOff.Note,
            timeOff.IsActive,
            timeOff.CreatedAtUtc
        FROM dbo.StaffTimeOff AS timeOff
        INNER JOIN dbo.Locations AS location
            ON location.OrganizationId = timeOff.OrganizationId
           AND location.LocationId = timeOff.LocationId
        WHERE timeOff.TimeOffId = @TimeOffId;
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

CREATE OR ALTER PROCEDURE dbo.usp_StaffTimeOff_Cancel
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @StaffUserId BIGINT,
    @LocationId BIGINT,
    @TimeOffId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE timeOff
    SET IsActive = 0,
        UpdatedAtUtc = SYSUTCDATETIME()
    FROM dbo.StaffTimeOff AS timeOff
    WHERE timeOff.TimeOffId = @TimeOffId
      AND timeOff.OrganizationId = @OrganizationId
      AND timeOff.UserId = @StaffUserId
      AND timeOff.LocationId = @LocationId
      AND timeOff.IsActive = 1
      AND EXISTS
      (
          SELECT 1
          FROM dbo.Users AS manager
          INNER JOIN dbo.OrganizationUsers AS membership
              ON membership.UserId = manager.UserId
          INNER JOIN dbo.Organizations AS organization
              ON organization.OrganizationId = membership.OrganizationId
          INNER JOIN dbo.Users AS staff
              ON staff.UserId = @StaffUserId
          INNER JOIN dbo.OrganizationUsers AS staffMembership
              ON staffMembership.UserId = staff.UserId
             AND staffMembership.OrganizationId = organization.OrganizationId
          INNER JOIN dbo.StaffLocationAssignments AS assignment
              ON assignment.OrganizationId = organization.OrganizationId
             AND assignment.UserId = staff.UserId
             AND assignment.LocationId = @LocationId
          WHERE manager.UserId = @UserId
            AND membership.OrganizationId = @OrganizationId
            AND staffMembership.OrganizationId = @OrganizationId
            AND manager.IsActive = 1
            AND membership.IsActive = 1
            AND membership.RoleCode IN ('Owner', 'Admin')
            AND organization.IsActive = 1
            AND staff.IsActive = 1
            AND staffMembership.IsActive = 1
            AND staffMembership.RoleCode IN ('Staff', 'Admin')
            AND assignment.IsActive = 1
      );

    SELECT CAST(CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS BIT);
END;
GO
