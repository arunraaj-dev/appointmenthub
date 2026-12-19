namespace AppointmentHub.Application.Organizations.Appointments.Services;

public static class AppointmentTimeConverter
{
    public static bool TryConvertToUtc(
        DateOnly date,
        TimeOnly time,
        TimeZoneInfo timeZone,
        out DateTime utc)
    {
        var local = DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Unspecified);

        if (timeZone.IsInvalidTime(local) || timeZone.IsAmbiguousTime(local))
        {
            utc = default;
            return false;
        }

        utc = TimeZoneInfo.ConvertTimeToUtc(local, timeZone);
        return true;
    }

    public static DateTime GetUtcDayBoundary(DateOnly date, TimeZoneInfo timeZone)
    {
        var local = DateTime.SpecifyKind(
            date.ToDateTime(TimeOnly.MinValue),
            DateTimeKind.Unspecified);

        for (var minute = 0; timeZone.IsInvalidTime(local); minute++)
        {
            if (minute >= 24 * 60)
            {
                throw new InvalidOperationException(
                    $"The time zone '{timeZone.Id}' has no valid time on {date}.");
            }

            local = local.AddMinutes(1);
        }

        var offset = timeZone.IsAmbiguousTime(local)
            ? timeZone.GetAmbiguousTimeOffsets(local).Max()
            : timeZone.GetUtcOffset(local);

        return new DateTimeOffset(local, offset).UtcDateTime;
    }
}
