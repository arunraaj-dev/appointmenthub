using AppointmentHub.Application.Organizations.Staff.DTOs;

namespace AppointmentHub.Application.Organizations.Staff.Repositories;

public interface IStaffManagementRepository
{
    Task<IReadOnlyList<StaffResponse>?> GetAllAsync(
        long userId,
        long organizationId,
        CancellationToken cancellationToken);

    Task<string?> InviteAsync(
        long userId,
        long organizationId,
        InviteStaffRequest request,
        string normalizedEmail,
        string tokenHash,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken);

    Task<bool> AcceptAsync(
        string tokenHash,
        string passwordHash,
        CancellationToken cancellationToken);

    Task<bool> DeactivateAsync(
        long userId,
        long organizationId,
        long staffUserId,
        CancellationToken cancellationToken);

    Task<bool> ReplaceLocationAssignmentsAsync(
        long userId,
        long organizationId,
        long staffUserId,
        IReadOnlyList<long> locationIds,
        CancellationToken cancellationToken);
}
