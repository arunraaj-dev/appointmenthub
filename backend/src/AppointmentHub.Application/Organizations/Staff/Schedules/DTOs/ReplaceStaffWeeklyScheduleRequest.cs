namespace AppointmentHub.Application.Organizations.Staff.Schedules.DTOs;

/// <summary>Replacement weekly work schedule for one staff member at one location.</summary>
public sealed record ReplaceStaffWeeklyScheduleRequest
{
    /// <summary>All seven ISO-8601 weekdays; an empty interval list means not working that day.</summary>
    public required IReadOnlyList<StaffWorkScheduleDayRequest> Days { get; init; }
}

/// <summary>Work intervals for one ISO-8601 weekday (Monday is 1, Sunday is 7).</summary>
public sealed record StaffWorkScheduleDayRequest
{
    public required int DayOfWeek { get; init; }

    public required IReadOnlyList<StaffWorkScheduleIntervalRequest> Intervals { get; init; }
}

/// <summary>A local wall-clock work interval that does not cross midnight.</summary>
public sealed record StaffWorkScheduleIntervalRequest
{
    public required TimeOnly OpensAt { get; init; }

    public required TimeOnly ClosesAt { get; init; }
}
