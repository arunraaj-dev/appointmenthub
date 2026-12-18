namespace AppointmentHub.Application.Organizations.BusinessHours.Repositories;

public sealed record LocationBusinessHoursIntervalData(
    byte DayOfWeek,
    byte IntervalNumber,
    TimeOnly OpensAt,
    TimeOnly ClosesAt);
