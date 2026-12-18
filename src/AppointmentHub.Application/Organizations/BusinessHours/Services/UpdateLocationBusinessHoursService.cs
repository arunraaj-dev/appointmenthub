using AppointmentHub.Application.Organizations.BusinessHours.DTOs;
using AppointmentHub.Application.Organizations.BusinessHours.Repositories;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.BusinessHours.Services;

public sealed class UpdateLocationBusinessHoursService(
    ILocationBusinessHoursRepository repository,
    IValidator<UpdateLocationBusinessHoursRequest> validator)
    : IUpdateLocationBusinessHoursService
{
    public async Task<bool> UpdateAsync(
        long userId,
        long organizationId,
        long locationId,
        UpdateLocationBusinessHoursRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var intervals = request.Days
            .SelectMany(day => day.Intervals
                .OrderBy(interval => interval.OpensAt)
                .Select((interval, index) => new LocationBusinessHoursIntervalData(
                    checked((byte)day.DayOfWeek),
                    checked((byte)(index + 1)),
                    interval.OpensAt,
                    interval.ClosesAt)))
            .ToArray();

        return await repository.ReplaceAsync(
            userId,
            organizationId,
            locationId,
            intervals,
            cancellationToken);
    }
}
