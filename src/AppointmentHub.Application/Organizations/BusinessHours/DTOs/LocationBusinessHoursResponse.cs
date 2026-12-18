namespace AppointmentHub.Application.Organizations.BusinessHours.DTOs;

/// <summary>Weekly business hours for one location; closed weekdays have no intervals.</summary>
public sealed record LocationBusinessHoursResponse(
    long LocationId,
    IReadOnlyList<LocationBusinessHoursDayResponse> Days);

/// <summary>Business hours for one ISO-8601 weekday (Monday is 1, Sunday is 7).</summary>
public sealed record LocationBusinessHoursDayResponse(
    int DayOfWeek,
    IReadOnlyList<LocationBusinessHoursIntervalResponse> Intervals);

/// <summary>A local wall-clock opening interval that does not cross midnight.</summary>
public sealed record LocationBusinessHoursIntervalResponse(
    TimeOnly OpensAt,
    TimeOnly ClosesAt);
