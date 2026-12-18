namespace AppointmentHub.Application.Organizations.Services.Repositories;

public sealed record ServiceData(
    long ServiceId,
    string Name,
    string? Description,
    bool IsActive,
    IReadOnlyList<ServiceLocationOfferData> Locations);
