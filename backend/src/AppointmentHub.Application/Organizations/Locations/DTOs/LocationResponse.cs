namespace AppointmentHub.Application.Organizations.Locations.DTOs;

/// <summary>A location that belongs to the authenticated organization.</summary>
public sealed record LocationResponse(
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
