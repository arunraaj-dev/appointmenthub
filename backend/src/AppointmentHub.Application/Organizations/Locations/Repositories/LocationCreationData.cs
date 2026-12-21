namespace AppointmentHub.Application.Organizations.Locations.Repositories;

public sealed record LocationCreationData(
    string LocationName,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string? Region,
    string? PostalCode,
    string CountryCode,
    string TimeZoneId);
