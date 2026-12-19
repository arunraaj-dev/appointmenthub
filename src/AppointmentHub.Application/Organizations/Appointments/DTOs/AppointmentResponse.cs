namespace AppointmentHub.Application.Organizations.Appointments.DTOs;

/// <summary>An appointment with the service and price details captured at booking time.</summary>
public sealed record AppointmentResponse(
    long AppointmentId,
    long StaffUserId,
    long LocationId,
    long ServiceId,
    string ServiceName,
    string LocationTimeZoneId,
    DateOnly Date,
    TimeOnly StartsAt,
    TimeOnly EndsAt,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    int DurationMinutes,
    decimal Price,
    string CustomerName,
    string CustomerPhone,
    string? CustomerEmail,
    string? Note,
    string Status,
    DateTimeOffset CreatedAtUtc);
