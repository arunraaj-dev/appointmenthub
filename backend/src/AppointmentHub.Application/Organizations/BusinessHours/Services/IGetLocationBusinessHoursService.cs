using AppointmentHub.Application.Organizations.BusinessHours.DTOs;

namespace AppointmentHub.Application.Organizations.BusinessHours.Services;

public interface IGetLocationBusinessHoursService
{
    Task<LocationBusinessHoursResponse?> GetAsync(
        long userId,
        long organizationId,
        long locationId,
        CancellationToken cancellationToken);
}
