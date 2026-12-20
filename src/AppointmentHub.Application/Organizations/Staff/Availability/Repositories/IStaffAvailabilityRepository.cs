namespace AppointmentHub.Application.Organizations.Staff.Availability.Repositories;

public interface IStaffAvailabilityRepository
{
    Task<StaffAvailabilityData?> GetAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        long serviceId,
        DateOnly date,
        CancellationToken cancellationToken);

    Task<StaffAvailabilityData?> GetPublicAsync(
        string publicSlug,
        long staffUserId,
        long locationId,
        long serviceId,
        DateOnly date,
        CancellationToken cancellationToken);
}
