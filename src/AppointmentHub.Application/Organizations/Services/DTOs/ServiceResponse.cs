namespace AppointmentHub.Application.Organizations.Services.DTOs;

/// <summary>A service in the organization's catalog and its location-specific offers.</summary>
public sealed record ServiceResponse(
    long ServiceId,
    string Name,
    string? Description,
    bool IsActive,
    IReadOnlyList<ServiceLocationOfferResponse> Locations);

/// <summary>A service's price and duration at one organization location.</summary>
public sealed record ServiceLocationOfferResponse(
    long LocationId,
    string LocationName,
    int DurationMinutes,
    decimal Price,
    bool IsActive);
