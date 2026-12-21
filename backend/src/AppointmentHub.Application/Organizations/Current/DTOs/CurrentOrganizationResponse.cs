namespace AppointmentHub.Application.Organizations.Current.DTOs;

/// <summary>Organization and active locations for the authenticated organization context.</summary>
public sealed record CurrentOrganizationResponse(
    long OrganizationId,
    string OrganizationName,
    string BusinessType,
    string ContactEmail,
    string? ContactPhone,
    string BaseCurrencyCode,
    IReadOnlyList<CurrentLocationResponse> Locations);

/// <summary>An active location belonging to the authenticated organization.</summary>
public sealed record CurrentLocationResponse(
    long LocationId,
    string LocationName,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string? Region,
    string? PostalCode,
    string CountryCode,
    string TimeZoneId,
    bool IsDefault,
    DateTimeOffset? BusinessHoursConfiguredAtUtc);
