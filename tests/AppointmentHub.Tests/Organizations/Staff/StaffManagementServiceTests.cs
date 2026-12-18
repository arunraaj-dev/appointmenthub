using AppointmentHub.Application.Organizations.Staff.DTOs;
using AppointmentHub.Application.Organizations.Staff.Repositories;
using AppointmentHub.Application.Organizations.Staff.Services;
using AppointmentHub.Application.Organizations.Staff.Validators;
using AppointmentHub.Application.Security;
using FluentValidation;

namespace AppointmentHub.Tests.Organizations.Staff;

public sealed class StaffManagementServiceTests
{
    [Fact]
    public async Task InviteAsync_WithValidRequest_GeneratesSingleUseTokenContext()
    {
        var repository = new FakeStaffManagementRepository
        {
            InviteOrganizationName = "Example Studio"
        };
        var service = CreateService(repository);

        var result = await service.InviteAsync(
            5,
            12,
            new InviteStaffRequest
            {
                DisplayName = "Test Stylist",
                Email = "stylist@example.invalid",
                RoleCode = "Staff",
                LocationIds = [34, 35]
            },
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Example Studio", result.OrganizationName);
        Assert.Equal(64, result.Token.Length);
        Assert.True(result.Token.All(Uri.IsHexDigit));
        Assert.True(result.ExpiresAtUtc > DateTimeOffset.UtcNow);
        Assert.Equal((5L, 12L), repository.InviteScope);
        Assert.Equal("STYLIST@EXAMPLE.INVALID", repository.NormalizedEmail);
        Assert.Equal(64, repository.TokenHash.Length);
    }

    [Fact]
    public async Task InviteAsync_WhenEmailIsInvalid_RejectsBeforeRepositoryCall()
    {
        var repository = new FakeStaffManagementRepository();
        var service = CreateService(repository);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.InviteAsync(
                5,
                12,
                new InviteStaffRequest
                {
                    DisplayName = "Test Stylist",
                    Email = "not-an-email",
                    RoleCode = "Staff"
                },
                CancellationToken.None));

        Assert.False(repository.InviteWasCalled);
    }

    [Fact]
    public async Task AcceptAsync_WithValidRequest_HashesPasswordAndSubmitsTokenHash()
    {
        var repository = new FakeStaffManagementRepository
        {
            AcceptResult = true
        };
        var passwordHashing = new FakePasswordHashingService();
        var service = CreateService(repository, passwordHashing);
        var token = new string('a', 64);

        var accepted = await service.AcceptAsync(
            new AcceptStaffInvitationRequest
            {
                Token = token,
                Password = "StrongPassword-2026!"
            },
            CancellationToken.None);

        Assert.True(accepted);
        Assert.Equal("hashed-password", repository.PasswordHash);
        Assert.Equal(64, repository.AcceptTokenHash.Length);
        Assert.True(repository.AcceptTokenHash.All(Uri.IsHexDigit));
    }

    [Fact]
    public async Task ReplaceLocationAssignmentsAsync_PassesAuthenticatedScopeAndLocationIds()
    {
        var repository = new FakeStaffManagementRepository
        {
            ReplaceAssignmentsResult = true
        };
        var service = CreateService(repository);

        var replaced = await service.ReplaceLocationAssignmentsAsync(
            5,
            12,
            44,
            [34, 35],
            CancellationToken.None);

        Assert.True(replaced);
        Assert.Equal((5L, 12L, 44L), repository.AssignmentScope);
        Assert.Equal([34L, 35L], repository.AssignedLocationIds);
    }

    [Fact]
    public async Task DeactivateAsync_PassesAuthenticatedOrganizationScope()
    {
        var repository = new FakeStaffManagementRepository
        {
            DeactivateResult = true
        };
        var service = CreateService(repository);

        var deactivated = await service.DeactivateAsync(
            5,
            12,
            44,
            CancellationToken.None);

        Assert.True(deactivated);
        Assert.Equal((5L, 12L, 44L), repository.DeactivateScope);
    }

    private static StaffManagementService CreateService(
        FakeStaffManagementRepository repository,
        IPasswordHashingService? passwordHashingService = null) =>
        new(
            repository,
            passwordHashingService ?? new FakePasswordHashingService(),
            new InviteStaffRequestValidator(),
            new AcceptStaffInvitationRequestValidator());

    private sealed class FakePasswordHashingService : IPasswordHashingService
    {
        public string HashPassword(string password) => "hashed-password";

        public bool VerifyPassword(string passwordHash, string password) => true;
    }

    private sealed class FakeStaffManagementRepository : IStaffManagementRepository
    {
        public string? InviteOrganizationName { get; init; }

        public bool AcceptResult { get; init; }

        public bool DeactivateResult { get; init; }

        public bool ReplaceAssignmentsResult { get; init; }

        public bool InviteWasCalled { get; private set; }

        public (long UserId, long OrganizationId) InviteScope { get; private set; }

        public string? NormalizedEmail { get; private set; }

        public string TokenHash { get; private set; } = "";

        public string PasswordHash { get; private set; } = "";

        public string AcceptTokenHash { get; private set; } = "";

        public (long UserId, long OrganizationId, long StaffUserId) DeactivateScope
        {
            get;
            private set;
        }

        public (long UserId, long OrganizationId, long StaffUserId) AssignmentScope
        {
            get;
            private set;
        }

        public IReadOnlyList<long> AssignedLocationIds { get; private set; } = [];

        public Task<IReadOnlyList<StaffResponse>?> GetAllAsync(
            long userId,
            long organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<StaffResponse>?>(null);

        public Task<string?> InviteAsync(
            long userId,
            long organizationId,
            InviteStaffRequest request,
            string normalizedEmail,
            string tokenHash,
            DateTimeOffset expiresAtUtc,
            CancellationToken cancellationToken)
        {
            InviteWasCalled = true;
            InviteScope = (userId, organizationId);
            NormalizedEmail = normalizedEmail;
            TokenHash = tokenHash;
            return Task.FromResult(InviteOrganizationName);
        }

        public Task<bool> AcceptAsync(
            string tokenHash,
            string passwordHash,
            CancellationToken cancellationToken)
        {
            AcceptTokenHash = tokenHash;
            PasswordHash = passwordHash;
            return Task.FromResult(AcceptResult);
        }

        public Task<bool> DeactivateAsync(
            long userId,
            long organizationId,
            long staffUserId,
            CancellationToken cancellationToken)
        {
            DeactivateScope = (userId, organizationId, staffUserId);
            return Task.FromResult(DeactivateResult);
        }

        public Task<bool> ReplaceLocationAssignmentsAsync(
            long userId,
            long organizationId,
            long staffUserId,
            IReadOnlyList<long> locationIds,
            CancellationToken cancellationToken)
        {
            AssignmentScope = (userId, organizationId, staffUserId);
            AssignedLocationIds = locationIds;
            return Task.FromResult(ReplaceAssignmentsResult);
        }
    }
}
