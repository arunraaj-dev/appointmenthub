using System.Security.Cryptography;
using AppointmentHub.Application.Organizations.Staff.DTOs;
using AppointmentHub.Application.Organizations.Staff.Repositories;
using AppointmentHub.Application.Security;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Staff.Services;

public sealed class StaffManagementService(
    IStaffManagementRepository repository,
    IPasswordHashingService passwordHashingService,
    IValidator<InviteStaffRequest> inviteValidator,
    IValidator<AcceptStaffInvitationRequest> acceptValidator)
    : IStaffManagementService
{
    public Task<IReadOnlyList<StaffResponse>?> GetAllAsync(
        long userId,
        long organizationId,
        CancellationToken cancellationToken) =>
        repository.GetAllAsync(userId, organizationId, cancellationToken);

    public async Task<StaffInvitationResponse?> InviteAsync(
        long userId,
        long organizationId,
        InviteStaffRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await inviteValidator.ValidateAndThrowAsync(request, cancellationToken);

        var tokenBytes = RandomNumberGenerator.GetBytes(32);
        var token = Convert.ToHexString(tokenBytes).ToLowerInvariant();
        var tokenHash = Convert.ToHexString(
            SHA256.HashData(Convert.FromHexString(token))).ToLowerInvariant();

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var expiresAtUtc = DateTimeOffset.UtcNow.AddHours(24);
        var organizationName = await repository.InviteAsync(
            userId,
            organizationId,
            request,
            normalizedEmail,
            tokenHash,
            expiresAtUtc,
            cancellationToken);

        return organizationName is null
            ? null
            : new StaffInvitationResponse(token, organizationName, expiresAtUtc);
    }

    public async Task<bool> AcceptAsync(
        AcceptStaffInvitationRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await acceptValidator.ValidateAndThrowAsync(request, cancellationToken);

        var tokenHash = Convert.ToHexString(
            SHA256.HashData(Convert.FromHexString(request.Token))).ToLowerInvariant();
        var passwordHash = passwordHashingService.HashPassword(request.Password);

        return await repository.AcceptAsync(tokenHash, passwordHash, cancellationToken);
    }

    public Task<bool> DeactivateAsync(
        long userId,
        long organizationId,
        long staffUserId,
        CancellationToken cancellationToken) =>
        repository.DeactivateAsync(
            userId,
            organizationId,
            staffUserId,
            cancellationToken);

    public Task<bool> ReplaceLocationAssignmentsAsync(
        long userId,
        long organizationId,
        long staffUserId,
        IReadOnlyList<long> locationIds,
        CancellationToken cancellationToken) =>
        repository.ReplaceLocationAssignmentsAsync(
            userId,
            organizationId,
            staffUserId,
            locationIds,
            cancellationToken);
}
