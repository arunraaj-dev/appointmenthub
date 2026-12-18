using AppointmentHub.Application.Organizations.Staff.DTOs;

namespace AppointmentHub.Application.Organizations.Staff.Services;

public interface IStaffManagementService
{
    Task<IReadOnlyList<StaffResponse>?> GetAllAsync(
        long userId,
        long organizationId,
        CancellationToken cancellationToken);

    Task<StaffInvitationResponse?> InviteAsync(
        long userId,
        long organizationId,
        InviteStaffRequest request,
        CancellationToken cancellationToken);

    Task<bool> AcceptAsync(
        AcceptStaffInvitationRequest request,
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
