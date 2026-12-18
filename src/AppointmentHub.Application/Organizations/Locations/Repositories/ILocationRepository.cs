namespace AppointmentHub.Application.Organizations.Locations.Repositories;

public interface ILocationRepository
{
    Task<LocationData?> CreateAsync(
        long userId,
        long organizationId,
        LocationCreationData location,
        CancellationToken cancellationToken);

    Task<LocationData?> GetByMembershipAsync(
        long userId,
        long organizationId,
        long locationId,
        CancellationToken cancellationToken);
}
