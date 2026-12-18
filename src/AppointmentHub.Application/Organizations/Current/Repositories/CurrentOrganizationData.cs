namespace AppointmentHub.Application.Organizations.Current.Repositories;

public sealed record CurrentOrganizationData(
    long OrganizationId,
    string OrganizationName,
    string BusinessType,
    string ContactEmail,
    string? ContactPhone,
    string BaseCurrencyCode);

public sealed record CurrentLocationData(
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
    DateTime? BusinessHoursConfiguredAtUtc);
