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
    IReadOnlyList<StaffTimeOffIntervalData> TimeOff);

public sealed record AvailabilityIntervalData(
    byte DayOfWeek,
    TimeOnly OpensAt,
    TimeOnly ClosesAt);

public sealed record StaffTimeOffIntervalData(
    TimeOnly? StartTime,
    TimeOnly? EndTime);
