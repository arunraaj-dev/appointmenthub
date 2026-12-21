using AppointmentHub.Application.Organizations.BusinessHours.DTOs;
using AppointmentHub.Application.Organizations.BusinessHours.Repositories;

namespace AppointmentHub.Application.Organizations.BusinessHours.Services;

public sealed class GetLocationBusinessHoursService(ILocationBusinessHoursRepository repository)
    : IGetLocationBusinessHoursService
{
    public async Task<LocationBusinessHoursResponse?> GetAsync(
        long userId,
        long organizationId,
        long locationId,
        CancellationToken cancellationToken)
    {
        var intervals = await repository.GetByMembershipAsync(
            userId,
            organizationId,
            locationId,
            cancellationToken);

        if (intervals is null)
        {
            return null;
        }

        var intervalsByDay = intervals
            .GroupBy(interval => interval.DayOfWeek)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<LocationBusinessHoursIntervalResponse>)group
                    .OrderBy(interval => interval.IntervalNumber)
                    .Select(interval => new LocationBusinessHoursIntervalResponse(
                        interval.OpensAt,
                        interval.ClosesAt))
                    .ToArray());

        return new LocationBusinessHoursResponse(
            locationId,
            Enumerable.Range(1, 7)
                .Select(day => new LocationBusinessHoursDayResponse(
                    day,
                    intervalsByDay.TryGetValue((byte)day, out var dayIntervals)
                        ? dayIntervals
                        : []))
                .ToArray());
    }
}
