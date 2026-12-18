namespace AppointmentHub.Application.Organizations.Staff.Schedules.DTOs;

/// <summary>A staff member's weekly working hours at one location.</summary>
public sealed record StaffWeeklyScheduleResponse(
    long StaffUserId,
    long LocationId,
    IReadOnlyList<StaffWorkScheduleDayResponse> Days);

/// <summary>Working intervals for one ISO-8601 weekday.</summary>
public sealed record StaffWorkScheduleDayResponse(
    int DayOfWeek,
    IReadOnlyList<StaffWorkScheduleIntervalResponse> Intervals);

/// <summary>A local wall-clock working interval.</summary>
public sealed record StaffWorkScheduleIntervalResponse(
    TimeOnly OpensAt,
    TimeOnly ClosesAt);
