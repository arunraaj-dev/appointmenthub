namespace AppointmentHub.Application.Organizations.Staff.Schedules.Repositories;

public sealed record StaffWorkScheduleIntervalData(
    byte DayOfWeek,
    byte IntervalNumber,
    TimeOnly OpensAt,
    TimeOnly ClosesAt);
