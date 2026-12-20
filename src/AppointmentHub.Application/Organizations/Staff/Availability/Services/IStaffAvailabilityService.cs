using AppointmentHub.Application.Organizations.Staff.Availability.DTOs;

namespace AppointmentHub.Application.Organizations.Staff.Availability.Services;

public interface IStaffAvailabilityService
{
    Task<AvailabilityResponse?> GetAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        long serviceId,
        DateOnly date,
        int slotIntervalMinutes,
        CancellationToken cancellationToken);

    Task<AvailabilityResponse?> GetPublicAsync(
        string publicSlug,
        long staffUserId,
        long locationId,
        long serviceId,
        DateOnly date,
        int slotIntervalMinutes,
        CancellationToken cancellationToken);
}
