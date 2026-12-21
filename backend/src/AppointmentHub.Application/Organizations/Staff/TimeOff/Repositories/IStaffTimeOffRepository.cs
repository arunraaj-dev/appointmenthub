using AppointmentHub.Application.Organizations.Staff.TimeOff.DTOs;

namespace AppointmentHub.Application.Organizations.Staff.TimeOff.Repositories;

public interface IStaffTimeOffRepository
{
    Task<IReadOnlyList<StaffTimeOffResponse>?> GetAllAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken);

    Task<StaffTimeOffResponse?> GetAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        long timeOffId,
        CancellationToken cancellationToken);

    Task<StaffTimeOffResponse?> CreateAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        CreateStaffTimeOffRequest request,
        CancellationToken cancellationToken);

    Task<bool> CancelAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        long timeOffId,
        CancellationToken cancellationToken);
}
