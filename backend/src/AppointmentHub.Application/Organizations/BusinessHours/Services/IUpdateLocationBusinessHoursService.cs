using AppointmentHub.Application.Organizations.BusinessHours.DTOs;

namespace AppointmentHub.Application.Organizations.BusinessHours.Services;

public interface IUpdateLocationBusinessHoursService
{
    Task<bool> UpdateAsync(
        long userId,
        long organizationId,
        long locationId,
        UpdateLocationBusinessHoursRequest request,
        CancellationToken cancellationToken);
}
