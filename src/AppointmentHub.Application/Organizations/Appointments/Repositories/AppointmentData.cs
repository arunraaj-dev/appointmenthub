namespace AppointmentHub.Application.Organizations.Appointments.Repositories;

public sealed record AppointmentData(
    long AppointmentId,
    long StaffUserId,
    long LocationId,
    long ServiceId,
    string ServiceName,
    string LocationTimeZoneId,
    DateTime AppointmentDate,
    DateTime StartsAtLocal,
    DateTime EndsAtLocal,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    short DurationMinutes,
    decimal Price,
    string CustomerName,
    string CustomerPhone,
    string? CustomerEmail,
    string? Note,
    string StatusCode,
    DateTime CreatedAtUtc);

public sealed record AppointmentBookingContext(
    string ServiceName,
    short DurationMinutes,
    decimal Price,
    string LocationTimeZoneId);
