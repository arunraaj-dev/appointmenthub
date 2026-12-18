namespace AppointmentHub.Application.Organizations.BusinessHours.DTOs;

/// <summary>Replacement weekly business-hours schedule for one location.</summary>
public sealed record UpdateLocationBusinessHoursRequest
{
    /// <summary>All seven ISO-8601 weekdays; an empty interval list means closed.</summary>
    public required IReadOnlyList<LocationBusinessHoursDayRequest> Days { get; init; }
}

/// <summary>Business-hours intervals for one ISO-8601 weekday (Monday is 1, Sunday is 7).</summary>
public sealed record LocationBusinessHoursDayRequest
{
    public required int DayOfWeek { get; init; }

    public required IReadOnlyList<LocationBusinessHoursIntervalRequest> Intervals { get; init; }
}

/// <summary>A local wall-clock opening interval that does not cross midnight.</summary>
public sealed record LocationBusinessHoursIntervalRequest
{
    public required TimeOnly OpensAt { get; init; }

    public required TimeOnly ClosesAt { get; init; }
}
