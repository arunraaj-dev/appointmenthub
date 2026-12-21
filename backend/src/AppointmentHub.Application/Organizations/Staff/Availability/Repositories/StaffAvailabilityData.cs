namespace AppointmentHub.Application.Organizations.Staff.Availability.Repositories;

public sealed record StaffAvailabilityData(
    long StaffUserId,
    long LocationId,
    long ServiceId,
    string ServiceName,
    string LocationTimeZoneId,
    int DurationMinutes,
    IReadOnlyList<AvailabilityIntervalData> LocationHours,
    IReadOnlyList<AvailabilityIntervalData> StaffSchedule,
    IReadOnlyList<UnavailableIntervalData> UnavailableIntervals,
    IReadOnlyList<BookedAppointmentData> BookedAppointments);

public sealed record AvailabilityIntervalData(
    byte DayOfWeek,
    TimeOnly OpensAt,
    TimeOnly ClosesAt);

public sealed record UnavailableIntervalData(
    TimeOnly? StartTime,
    TimeOnly? EndTime);

public sealed record BookedAppointmentData(
    DateTime StartsAtUtc,
    DateTime EndsAtUtc);
