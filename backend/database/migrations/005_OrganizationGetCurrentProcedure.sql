USE [AppointmentHubDB];
GO

CREATE OR ALTER PROCEDURE dbo.usp_Organization_GetCurrent
    @UserId BIGINT,
    @OrganizationId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS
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
          AND o.IsActive = 1
    )
    BEGIN
        SELECT
            OrganizationId,
            OrganizationName,
            BusinessType,
            ContactEmail,
            ContactPhone,
            BaseCurrencyCode
        FROM dbo.Organizations
        WHERE 1 = 0;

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
        WHERE 1 = 0;

        RETURN;
    END;

    SELECT
        OrganizationId,
        OrganizationName,
        BusinessType,
        ContactEmail,
        ContactPhone,
        BaseCurrencyCode
    FROM dbo.Organizations
    WHERE OrganizationId = @OrganizationId;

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
    WHERE OrganizationId = @OrganizationId
      AND IsActive = 1
    ORDER BY IsDefault DESC, LocationId;
END;
GO
