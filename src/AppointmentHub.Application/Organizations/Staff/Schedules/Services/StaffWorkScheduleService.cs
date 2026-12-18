using AppointmentHub.Application.Organizations.Staff.Schedules.DTOs;
using AppointmentHub.Application.Organizations.Staff.Schedules.Repositories;
using AppointmentHub.Application.Organizations.Staff.Schedules.Validators;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Staff.Schedules.Services;

public sealed class StaffWorkScheduleService(
    IStaffWorkScheduleRepository repository,
    IValidator<ReplaceStaffWeeklyScheduleRequest> validator)
    : IStaffWorkScheduleService
{
    public async Task<StaffWeeklyScheduleResponse?> GetAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        CancellationToken cancellationToken)
    {
        var intervals = await repository.GetAsync(
            userId,
            organizationId,
            staffUserId,
            locationId,
            cancellationToken);

        if (intervals is null)
        {
            return null;
        }

        var intervalsByDay = intervals
            .GroupBy(interval => interval.DayOfWeek)
            .ToDictionary(
                group => (int)group.Key,
                group => (IReadOnlyList<StaffWorkScheduleIntervalResponse>)group
                    .OrderBy(interval => interval.IntervalNumber)
                    .Select(interval => new StaffWorkScheduleIntervalResponse(
                        interval.OpensAt,
                        interval.ClosesAt))
                    .ToArray());

        var days = Enumerable.Range(1, 7)
            .Select(day => new StaffWorkScheduleDayResponse(
                day,
                intervalsByDay.TryGetValue(day, out var dayIntervals)
                    ? dayIntervals
                    : []))
            .ToArray();

        return new StaffWeeklyScheduleResponse(staffUserId, locationId, days);
    }

    public async Task<bool> ReplaceAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        ReplaceStaffWeeklyScheduleRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var intervals = request.Days
            .SelectMany(day => day.Intervals
                .OrderBy(interval => interval.OpensAt)
                .Select((interval, index) => new StaffWorkScheduleIntervalData(
                    checked((byte)day.DayOfWeek),
                    checked((byte)(index + 1)),
                    interval.OpensAt,
                    interval.ClosesAt)))
            .ToArray();

        return await repository.ReplaceAsync(
            userId,
            organizationId,
            staffUserId,
            locationId,
            intervals,
            cancellationToken);
    }
}
