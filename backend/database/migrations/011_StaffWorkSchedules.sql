IF DB_ID(N'AppointmentHubDB') IS NULL
BEGIN
    ;THROW 51050, 'AppointmentHubDB must exist before applying this migration.', 1;
END;
GO

USE [AppointmentHubDB];
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Organizations', N'U') IS NULL
   OR OBJECT_ID(N'dbo.OrganizationUsers', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Locations', N'U') IS NULL
   OR OBJECT_ID(N'dbo.StaffLocationAssignments', N'U') IS NULL
BEGIN
    ;THROW 51051, 'Organization Setup and Staff Management migrations must be applied before this migration.', 1;
END;
GO

IF TYPE_ID(N'dbo.StaffWorkScheduleIntervalType') IS NULL
BEGIN
    EXEC(N'
        CREATE TYPE dbo.StaffWorkScheduleIntervalType AS TABLE
        (
            DayOfWeek TINYINT NOT NULL,
            IntervalNumber TINYINT NOT NULL,
            OpensAt TIME(0) NOT NULL,
            ClosesAt TIME(0) NOT NULL,
            PRIMARY KEY (DayOfWeek, IntervalNumber)
        );');
END;
GO

IF OBJECT_ID(N'dbo.StaffWorkSchedules', N'U') IS NOT NULL
BEGIN
    ;THROW 51052, 'Staff Work Schedules migration cannot run because the target table already exists.', 1;
END;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    CREATE TABLE dbo.StaffWorkSchedules
    (
        OrganizationId BIGINT NOT NULL,
        UserId BIGINT NOT NULL,
        LocationId BIGINT NOT NULL,
        DayOfWeek TINYINT NOT NULL,
        IntervalNumber TINYINT NOT NULL,
        OpensAt TIME(0) NOT NULL,
        ClosesAt TIME(0) NOT NULL,
        CreatedAtUtc DATETIME2(3) NOT NULL
            CONSTRAINT DF_StaffWorkSchedules_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIME2(3) NULL,

        CONSTRAINT PK_StaffWorkSchedules
            PRIMARY KEY CLUSTERED
            (OrganizationId, UserId, LocationId, DayOfWeek, IntervalNumber),
        CONSTRAINT FK_StaffWorkSchedules_Assignments
            FOREIGN KEY (OrganizationId, UserId, LocationId)
            REFERENCES dbo.StaffLocationAssignments (OrganizationId, UserId, LocationId),
        CONSTRAINT CK_StaffWorkSchedules_DayOfWeek
            CHECK (DayOfWeek BETWEEN 1 AND 7),
        CONSTRAINT CK_StaffWorkSchedules_IntervalNumber
            CHECK (IntervalNumber >= 1),
        CONSTRAINT CK_StaffWorkSchedules_OpenBeforeClose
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

CREATE OR ALTER PROCEDURE dbo.usp_StaffWorkSchedule_Get
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @StaffUserId BIGINT,
    @LocationId BIGINT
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
        DayOfWeek,
        IntervalNumber,
        OpensAt,
        ClosesAt
    FROM dbo.StaffWorkSchedules
    WHERE OrganizationId = @OrganizationId
      AND UserId = @StaffUserId
      AND LocationId = @LocationId
      AND @IsAccessible = 1
    ORDER BY DayOfWeek, IntervalNumber;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_StaffWorkSchedule_Replace
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @StaffUserId BIGINT,
    @LocationId BIGINT,
    @Intervals dbo.StaffWorkScheduleIntervalType READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF EXISTS
    (
        SELECT 1
        FROM @Intervals
        WHERE DayOfWeek NOT BETWEEN 1 AND 7
           OR IntervalNumber = 0
           OR OpensAt >= ClosesAt
    )
    BEGIN
        ;THROW 51150, 'Staff work schedule intervals contain invalid days or times.', 1;
    END;

    IF EXISTS
    (
        SELECT DayOfWeek
        FROM @Intervals
        GROUP BY DayOfWeek
        HAVING MIN(IntervalNumber) <> 1
            OR MAX(IntervalNumber) <> COUNT(*)
    )
    BEGIN
        ;THROW 51151, 'Staff work schedule interval numbers must be contiguous and start at one.', 1;
    END;

    IF EXISTS
    (
        SELECT 1
        FROM @Intervals AS firstInterval
        INNER JOIN @Intervals AS secondInterval
            ON secondInterval.DayOfWeek = firstInterval.DayOfWeek
           AND secondInterval.IntervalNumber > firstInterval.IntervalNumber
           AND firstInterval.OpensAt < secondInterval.ClosesAt
           AND secondInterval.OpensAt < firstInterval.ClosesAt
    )
    BEGIN
        ;THROW 51152, 'Staff work schedule intervals on the same day must not overlap.', 1;
    END;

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
            SELECT CAST(0 AS BIT);
            RETURN;
        END;

        DELETE FROM dbo.StaffWorkSchedules
        WHERE OrganizationId = @OrganizationId
          AND UserId = @StaffUserId
          AND LocationId = @LocationId;

        INSERT INTO dbo.StaffWorkSchedules
        (
            OrganizationId,
            UserId,
            LocationId,
            DayOfWeek,
            IntervalNumber,
            OpensAt,
            ClosesAt
        )
        SELECT
            @OrganizationId,
            @StaffUserId,
            @LocationId,
            DayOfWeek,
            IntervalNumber,
            OpensAt,
            ClosesAt
        FROM @Intervals;

        COMMIT TRANSACTION;
        SELECT CAST(1 AS BIT);
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
        BEGIN
            ROLLBACK TRANSACTION;
        END;

        THROW;
    END CATCH;
END;
GO
