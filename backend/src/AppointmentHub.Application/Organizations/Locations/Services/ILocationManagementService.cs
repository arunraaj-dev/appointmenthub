using AppointmentHub.Application.Organizations.Locations.DTOs;

namespace AppointmentHub.Application.Organizations.Locations.Services;

public interface ILocationManagementService
{
    Task<LocationResponse?> CreateAsync(
        long userId,
        long organizationId,
        CreateLocationRequest request,
        CancellationToken cancellationToken);

    Task<LocationResponse?> GetAsync(
        long userId,
        long organizationId,
        long locationId,
        CancellationToken cancellationToken);
}
