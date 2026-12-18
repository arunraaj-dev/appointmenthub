namespace AppointmentHub.Application.Organizations.BusinessHours.Repositories;

public interface ILocationBusinessHoursRepository
{
    Task<IReadOnlyList<LocationBusinessHoursIntervalData>?> GetByMembershipAsync(
        long userId,
        long organizationId,
        long locationId,
        CancellationToken cancellationToken);

    Task<bool> ReplaceAsync(
        long userId,
        long organizationId,
        long locationId,
        IReadOnlyList<LocationBusinessHoursIntervalData> intervals,
        CancellationToken cancellationToken);
}
