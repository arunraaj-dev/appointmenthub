namespace AppointmentHub.Application.Organizations.Staff.TimeOff.DTOs;

/// <summary>A staff time-off entry, with dates and times in the location's time zone.</summary>
public sealed record StaffTimeOffResponse(
    long TimeOffId,
    long StaffUserId,
    long LocationId,
    string LocationTimeZoneId,
    DateOnly StartDate,
    DateOnly EndDate,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string ReasonCode,
    string? Note,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);
