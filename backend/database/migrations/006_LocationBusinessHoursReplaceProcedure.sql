USE [AppointmentHubDB];
GO

IF TYPE_ID(N'dbo.LocationBusinessHoursIntervalType') IS NULL
BEGIN
    EXEC(N'
        CREATE TYPE dbo.LocationBusinessHoursIntervalType AS TABLE
        (
            DayOfWeek TINYINT NOT NULL,
            IntervalNumber TINYINT NOT NULL,
            OpensAt TIME(0) NOT NULL,
            ClosesAt TIME(0) NOT NULL,
            PRIMARY KEY (DayOfWeek, IntervalNumber)
        );');
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_LocationBusinessHours_Replace
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @LocationId BIGINT,
    @Intervals dbo.LocationBusinessHoursIntervalType READONLY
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
        ;THROW 51110, 'Business-hour intervals contain invalid days or times.', 1;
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
        ;THROW 51111, 'Business-hour interval numbers must be contiguous and start at one.', 1;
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
        ;THROW 51112, 'Business-hour intervals on the same day must not overlap.', 1;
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
            INNER JOIN dbo.Locations AS l WITH (UPDLOCK, HOLDLOCK)
                ON l.OrganizationId = ou.OrganizationId
            WHERE u.UserId = @UserId
              AND ou.OrganizationId = @OrganizationId
              AND l.LocationId = @LocationId
              AND u.IsActive = 1
              AND ou.IsActive = 1
              AND o.IsActive = 1
              AND l.IsActive = 1
        )
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT CAST(0 AS BIT);
            RETURN;
        END;

        DELETE FROM dbo.LocationBusinessHours
        WHERE LocationId = @LocationId;

        INSERT INTO dbo.LocationBusinessHours
        (
            LocationId,
            DayOfWeek,
            IntervalNumber,
            OpensAt,
            ClosesAt
        )
        SELECT
            @LocationId,
            DayOfWeek,
            IntervalNumber,
            OpensAt,
            ClosesAt
        FROM @Intervals;

        UPDATE dbo.Locations
        SET BusinessHoursConfiguredAtUtc = SYSUTCDATETIME(),
            UpdatedAtUtc = SYSUTCDATETIME()
        WHERE LocationId = @LocationId
          AND OrganizationId = @OrganizationId;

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
