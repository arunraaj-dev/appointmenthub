using AppointmentHub.Application.Organizations.Staff.Availability.DTOs;
using AppointmentHub.Application.Organizations.Staff.Availability.Repositories;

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

                foreach (var timeOff in data.TimeOff)
                {
                    if (timeOff.StartTime is null || timeOff.EndTime is null)
                    {
                        windows.Clear();
                        break;
                    }

                    var remaining = new List<(TimeOnly OpensAt, TimeOnly ClosesAt)>();

                    foreach (var window in windows)
                    {
                        if (timeOff.EndTime.Value <= window.OpensAt ||
                            timeOff.StartTime.Value >= window.ClosesAt)
                        {
                            remaining.Add(window);
                            continue;
                        }

                        if (timeOff.StartTime.Value > window.OpensAt)
                        {
                            remaining.Add((window.OpensAt, timeOff.StartTime.Value));
                        }

                        if (timeOff.EndTime.Value < window.ClosesAt)
                        {
                            remaining.Add((timeOff.EndTime.Value, window.ClosesAt));
                        }
                    }

                    windows.Clear();
                    windows.AddRange(remaining);
                }

                availableWindows.AddRange(windows);
            }
        }

        var slots = availableWindows
            .SelectMany(window => CreateSlots(
                window.OpensAt,
                window.ClosesAt,
                data.DurationMinutes,
                slotIntervalMinutes))
            .Distinct()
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
