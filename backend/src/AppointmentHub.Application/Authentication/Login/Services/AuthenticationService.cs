using AppointmentHub.Application.Authentication.Login.DTOs;
using AppointmentHub.Application.Authentication.Login.Exceptions;
using AppointmentHub.Application.Authentication.Login.Repositories;
using AppointmentHub.Application.Authentication.Login.Security;
using AppointmentHub.Application.Security;
using FluentValidation;

namespace AppointmentHub.Application.Authentication.Login.Services;

public sealed class AuthenticationService(
    IAuthenticationRepository repository,
    IPasswordHashingService passwordHashingService,
    IAccessTokenIssuer accessTokenIssuer,
    IValidator<LoginRequest> validator) : IAuthenticationService
{
    public async Task<LoginResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var candidates = await repository.GetLoginCandidatesAsync(
            normalizedEmail,
            request.OrganizationId,
            cancellationToken);

        if (candidates.Count == 0 ||
            !passwordHashingService.VerifyPassword(candidates[0].PasswordHash, request.Password))
        {
            throw new InvalidLoginCredentialsException();
        }

        AuthenticationLoginCandidate membership;
        if (request.OrganizationId is long selectedOrganizationId)
        {
            membership = candidates.SingleOrDefault(
                candidate => candidate.OrganizationId == selectedOrganizationId)
                ?? throw new InvalidLoginCredentialsException();
        }
        else if (candidates.Count == 1)
        {
            membership = candidates[0];
        }
        else
        {
            throw new OrganizationSelectionRequiredException();
        }

        var token = accessTokenIssuer.Issue(
            membership.UserId,
            membership.Email,
            membership.OrganizationId,
            membership.RoleCode);

        return new LoginResponse(
            membership.UserId,
            membership.OrganizationId,
            membership.RoleCode,
            token.Value,
            "Bearer",
            token.ExpiresAtUtc);
    }
}
