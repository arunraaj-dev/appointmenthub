namespace AppointmentHub.Application.Organizations.Services.Repositories;

public sealed record ServiceLocationOfferData(
    long LocationId,
    string LocationName,
    int DurationMinutes,
    decimal Price,
    bool IsActive);
