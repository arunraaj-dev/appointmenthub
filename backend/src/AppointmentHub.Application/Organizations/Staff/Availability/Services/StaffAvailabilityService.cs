using AppointmentHub.Application.Organizations.Staff.Availability.DTOs;
using AppointmentHub.Application.Organizations.Staff.Availability.Repositories;
using AppointmentHub.Application.Organizations.Appointments.Services;

namespace AppointmentHub.Application.Organizations.Staff.Availability.Services;

public sealed class StaffAvailabilityService(IStaffAvailabilityRepository repository)
    : IStaffAvailabilityService
{
    public async Task<AvailabilityResponse?> GetAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        long serviceId,
        DateOnly date,
        int slotIntervalMinutes,
        CancellationToken cancellationToken)
    {
        if (staffUserId <= 0 ||
            locationId <= 0 ||
            serviceId <= 0 ||
            date == default ||
            date == DateOnly.MaxValue ||
            slotIntervalMinutes is < 5 or > 60)
        {
            return null;
        }

        var data = await repository.GetAsync(
            userId,
            organizationId,
            staffUserId,
            locationId,
            serviceId,
            date,
            cancellationToken);

        if (data is null)
        {
            return null;
        }

        return BuildResponse(data, date, slotIntervalMinutes);
    }

    public async Task<AvailabilityResponse?> GetPublicAsync(
        string publicSlug,
        long staffUserId,
        long locationId,
        long serviceId,
        DateOnly date,
        int slotIntervalMinutes,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(publicSlug) ||
            staffUserId <= 0 ||
            locationId <= 0 ||
            serviceId <= 0 ||
            date == default ||
            date == DateOnly.MaxValue ||
            slotIntervalMinutes is < 5 or > 60)
        {
            return null;
        }

        var data = await repository.GetPublicAsync(
            publicSlug,
            staffUserId,
            locationId,
            serviceId,
            date,
            cancellationToken);

        return data is null ? null : BuildResponse(data, date, slotIntervalMinutes);
    }

    private static AvailabilityResponse BuildResponse(
        StaffAvailabilityData data,
        DateOnly date,
        int slotIntervalMinutes)
    {
        var dayOfWeek = (byte)((((int)date.DayOfWeek) + 6) % 7 + 1);
        var locationWindows = data.LocationHours
            .Where(interval => interval.DayOfWeek == dayOfWeek)
            .ToArray();
        var staffWindows = data.StaffSchedule
            .Where(interval => interval.DayOfWeek == dayOfWeek)
            .ToArray();

        var availableWindows = new List<(TimeOnly OpensAt, TimeOnly ClosesAt)>();

        foreach (var locationWindow in locationWindows)
        {
            foreach (var staffWindow in staffWindows)
            {
                var opensAt = locationWindow.OpensAt > staffWindow.OpensAt
                    ? locationWindow.OpensAt
                    : staffWindow.OpensAt;
                var closesAt = locationWindow.ClosesAt < staffWindow.ClosesAt
                    ? locationWindow.ClosesAt
                    : staffWindow.ClosesAt;

                if (opensAt >= closesAt)
                {
                    continue;
                }

                var windows = new List<(TimeOnly OpensAt, TimeOnly ClosesAt)>
                {
                    (opensAt, closesAt)
                };

                foreach (var unavailableInterval in data.UnavailableIntervals)
                {
                    if (unavailableInterval.StartTime is null ||
                        unavailableInterval.EndTime is null)
                    {
                        windows.Clear();
                        break;
                    }

                    var remaining = new List<(TimeOnly OpensAt, TimeOnly ClosesAt)>();

                    foreach (var window in windows)
                    {
                        if (unavailableInterval.EndTime.Value <= window.OpensAt ||
                            unavailableInterval.StartTime.Value >= window.ClosesAt)
                        {
                            remaining.Add(window);
                            continue;
                        }

                        if (unavailableInterval.StartTime.Value > window.OpensAt)
                        {
                            remaining.Add((window.OpensAt, unavailableInterval.StartTime.Value));
                        }

                        if (unavailableInterval.EndTime.Value < window.ClosesAt)
                        {
                            remaining.Add((unavailableInterval.EndTime.Value, window.ClosesAt));
                        }
                    }

                    windows.Clear();
                    windows.AddRange(remaining);
                }

                availableWindows.AddRange(windows);
            }
        }

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(data.LocationTimeZoneId);
        var slots = availableWindows
            .SelectMany(window => CreateSlots(
                window.OpensAt,
                window.ClosesAt,
                data.DurationMinutes,
                slotIntervalMinutes))
            .Distinct()
            .Where(slot =>
                AppointmentTimeConverter.TryConvertToUtc(
                    date,
                    slot.StartsAt,
                    timeZone,
                    out var startsAtUtc) &&
                AppointmentTimeConverter.TryConvertToUtc(
                    date,
                    slot.EndsAt,
                    timeZone,
                    out var endsAtUtc) &&
                data.BookedAppointments.All(appointment =>
                    appointment.StartsAtUtc >= endsAtUtc ||
                    appointment.EndsAtUtc <= startsAtUtc))
            .OrderBy(slot => slot.StartsAt)
            .ToArray();

        return new AvailabilityResponse(
            data.StaffUserId,
            data.LocationId,
            data.ServiceId,
            data.ServiceName,
            data.LocationTimeZoneId,
            date,
            data.DurationMinutes,
            slots);
    }

    private static IEnumerable<AvailabilitySlotResponse> CreateSlots(
        TimeOnly opensAt,
        TimeOnly closesAt,
        int durationMinutes,
        int slotIntervalMinutes)
    {
        var duration = TimeSpan.FromMinutes(durationMinutes);
        var interval = TimeSpan.FromMinutes(slotIntervalMinutes);

        for (var start = opensAt.ToTimeSpan();
             start + duration <= closesAt.ToTimeSpan();
             start += interval)
        {
            yield return new AvailabilitySlotResponse(
                TimeOnly.FromTimeSpan(start),
                TimeOnly.FromTimeSpan(start + duration));
        }
    }
}
