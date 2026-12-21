IF DB_ID(N'AppointmentHubDB') IS NULL
BEGIN
    ;THROW 51070, 'AppointmentHubDB must exist before applying this migration.', 1;
END;
GO

USE [AppointmentHubDB];
GO

IF OBJECT_ID(N'dbo.Services', N'U') IS NULL
   OR OBJECT_ID(N'dbo.ServiceLocationOffers', N'U') IS NULL
   OR OBJECT_ID(N'dbo.StaffLocationAssignments', N'U') IS NULL
   OR OBJECT_ID(N'dbo.StaffWorkSchedules', N'U') IS NULL
   OR OBJECT_ID(N'dbo.StaffTimeOff', N'U') IS NULL
   OR OBJECT_ID(N'dbo.LocationBusinessHours', N'U') IS NULL
BEGIN
    ;THROW 51071, 'Service, staff, schedule, time-off, and business-hours migrations must be applied first.', 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_StaffAvailability_Get
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @StaffUserId BIGINT,
    @LocationId BIGINT,
    @ServiceId BIGINT,
    @Date DATE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IsAccessible BIT = 0;
    DECLARE @ServiceName NVARCHAR(120) = NULL;
    DECLARE @DurationMinutes SMALLINT = NULL;
    DECLARE @LocationTimeZoneId NVARCHAR(100) = NULL;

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
        INNER JOIN dbo.Services AS service
            ON service.OrganizationId = organization.OrganizationId
           AND service.ServiceId = @ServiceId
        INNER JOIN dbo.ServiceLocationOffers AS offer
            ON offer.OrganizationId = service.OrganizationId
           AND offer.ServiceId = service.ServiceId
           AND offer.LocationId = location.LocationId
        WHERE manager.UserId = @UserId
          AND managerMembership.OrganizationId = @OrganizationId
          AND manager.IsActive = 1
          AND managerMembership.IsActive = 1
          AND managerMembership.RoleCode IN ('Owner', 'Admin')
          AND organization.IsActive = 1
          AND staff.IsActive = 1
          AND staffMembership.IsActive = 1
          AND staffMembership.RoleCode IN ('Staff', 'Admin')
          AND assignment.IsActive = 1
          AND location.IsActive = 1
          AND service.IsActive = 1
          AND offer.IsActive = 1
    )
    BEGIN
        SET @IsAccessible = 1;

        SELECT
            @ServiceName = service.Name,
            @DurationMinutes = offer.DurationMinutes,
            @LocationTimeZoneId = location.TimeZoneId
        FROM dbo.Services AS service
        INNER JOIN dbo.ServiceLocationOffers AS offer
            ON offer.OrganizationId = service.OrganizationId
           AND offer.ServiceId = service.ServiceId
        INNER JOIN dbo.Locations AS location
            ON location.OrganizationId = offer.OrganizationId
           AND location.LocationId = offer.LocationId
        WHERE service.OrganizationId = @OrganizationId
          AND service.ServiceId = @ServiceId
          AND offer.LocationId = @LocationId;
    END;

    SELECT
        @IsAccessible AS IsAccessible,
        COALESCE(@ServiceName, N'') AS ServiceName,
        COALESCE(@DurationMinutes, 0) AS DurationMinutes,
        COALESCE(@LocationTimeZoneId, N'') AS LocationTimeZoneId;

    DECLARE @DayOfWeek TINYINT =
        ((DATEPART(WEEKDAY, @Date) + @@DATEFIRST - 2) % 7) + 1;

    SELECT
        DayOfWeek,
        OpensAt,
        ClosesAt
    FROM dbo.LocationBusinessHours
    WHERE LocationId = @LocationId
      AND DayOfWeek = @DayOfWeek
      AND @IsAccessible = 1
    ORDER BY IntervalNumber;

    SELECT
        DayOfWeek,
        OpensAt,
        ClosesAt
    FROM dbo.StaffWorkSchedules
    WHERE OrganizationId = @OrganizationId
      AND UserId = @StaffUserId
      AND LocationId = @LocationId
      AND DayOfWeek = @DayOfWeek
      AND @IsAccessible = 1
    ORDER BY IntervalNumber;

    SELECT
        StartTime,
        EndTime
    FROM dbo.StaffTimeOff
    WHERE OrganizationId = @OrganizationId
      AND UserId = @StaffUserId
      AND LocationId = @LocationId
      AND IsActive = 1
      AND StartDate <= @Date
      AND EndDate >= @Date
      AND @IsAccessible = 1
    ORDER BY StartDate, StartTime;
END;
GO
