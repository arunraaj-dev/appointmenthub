USE [AppointmentHubDB];
GO

CREATE OR ALTER PROCEDURE dbo.usp_LocationBusinessHours_Get
    @UserId BIGINT,
    @OrganizationId BIGINT,
    @LocationId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IsAccessible BIT = 0;

    IF EXISTS
    (
        SELECT 1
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
          AND l.IsActive = 1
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
    FROM dbo.LocationBusinessHours
    WHERE LocationId = @LocationId
      AND @IsAccessible = 1
    ORDER BY DayOfWeek, IntervalNumber;
END;
GO
