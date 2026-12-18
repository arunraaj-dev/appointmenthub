using AppointmentHub.Application.Authentication.Login.DTOs;
using AppointmentHub.Application.Authentication.Login.Exceptions;
using AppointmentHub.Application.Authentication.Login.Repositories;
using AppointmentHub.Application.Authentication.Login.Security;
using AppointmentHub.Application.Authentication.Login.Services;
using AppointmentHub.Application.Authentication.Login.Validators;
using AppointmentHub.Application.Security;

namespace AppointmentHub.Tests.Authentication.Login;

public sealed class AuthenticationServiceTests
{
    [Fact]
    public async Task LoginAsync_WithSingleActiveMembership_ReturnsScopedToken()
    {
        var candidate = CreateCandidate(organizationId: 7, roleCode: "Owner");
        var tokenIssuer = new FakeAccessTokenIssuer();
        var service = CreateService([candidate], tokenIssuer);

        var response = await service.LoginAsync(
            new LoginRequest { Email = "owner@example.invalid", Password = "correct-password" },
            CancellationToken.None);

        Assert.Equal(7, response.OrganizationId);
        Assert.Equal("Owner", response.RoleCode);
        Assert.Equal("signed-token", response.AccessToken);
        Assert.Equal(7, tokenIssuer.OrganizationId);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_RejectsCredentials()
    {
        var service = CreateService([CreateCandidate(organizationId: 7, roleCode: "Owner")]);

        await Assert.ThrowsAsync<InvalidLoginCredentialsException>(() =>
            service.LoginAsync(
                new LoginRequest { Email = "owner@example.invalid", Password = "wrong-password" },
                CancellationToken.None));
    }

    [Fact]
    public async Task LoginAsync_WithMultipleMembershipsAndNoSelection_RequiresOrganizationId()
    {
        var candidates = new[]
        {
            CreateCandidate(organizationId: 7, roleCode: "Owner"),
            CreateCandidate(organizationId: 8, roleCode: "Staff")
        };
        var service = CreateService(candidates);

        await Assert.ThrowsAsync<OrganizationSelectionRequiredException>(() =>
            service.LoginAsync(
                new LoginRequest { Email = "owner@example.invalid", Password = "correct-password" },
                CancellationToken.None));
    }

    [Fact]
    public async Task LoginAsync_WithSelectionOutsideReturnedMemberships_RejectsCredentials()
    {
        var service = CreateService([CreateCandidate(organizationId: 7, roleCode: "Owner")]);

        await Assert.ThrowsAsync<InvalidLoginCredentialsException>(() =>
            service.LoginAsync(
                new LoginRequest
                {
                    Email = "owner@example.invalid",
                    Password = "correct-password",
                    OrganizationId = 8
                },
                CancellationToken.None));
    }

    private static AuthenticationService CreateService(
        IReadOnlyList<AuthenticationLoginCandidate> candidates,
        FakeAccessTokenIssuer? tokenIssuer = null) =>
        new(
            new FakeAuthenticationRepository(candidates),
            new FakePasswordHashingService(),
            tokenIssuer ?? new FakeAccessTokenIssuer(),
            new LoginRequestValidator());

    private static AuthenticationLoginCandidate CreateCandidate(long organizationId, string roleCode) =>
        new(1, "Owner", "owner@example.invalid", "stored-hash", organizationId, roleCode);

    private sealed class FakeAuthenticationRepository(
        IReadOnlyList<AuthenticationLoginCandidate> candidates) : IAuthenticationRepository
    {
        public Task<IReadOnlyList<AuthenticationLoginCandidate>> GetLoginCandidatesAsync(
            string normalizedEmail,
            long? organizationId,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<AuthenticationLoginCandidate> result = candidates
                .Where(candidate => organizationId is null ||
                    candidate.OrganizationId == organizationId)
                .ToArray();
            return Task.FromResult(result);
        }
    }

    private sealed class FakePasswordHashingService : IPasswordHashingService
    {
        public string HashPassword(string password) => "stored-hash";

        public bool VerifyPassword(string passwordHash, string password) =>
            passwordHash == "stored-hash" && password == "correct-password";
    }

    private sealed class FakeAccessTokenIssuer : IAccessTokenIssuer
    {
        public long OrganizationId { get; private set; }

        public IssuedAccessToken Issue(long userId, string email, long organizationId, string roleCode)
        {
            OrganizationId = organizationId;
            return new IssuedAccessToken("signed-token", DateTimeOffset.UtcNow.AddMinutes(15));
        }
    }
}
