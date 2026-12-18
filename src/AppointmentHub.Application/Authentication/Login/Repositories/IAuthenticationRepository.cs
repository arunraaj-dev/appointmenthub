namespace AppointmentHub.Application.Authentication.Login.Repositories;

public interface IAuthenticationRepository
{
    Task<IReadOnlyList<AuthenticationLoginCandidate>> GetLoginCandidatesAsync(
        string normalizedEmail,
        long? organizationId,
        CancellationToken cancellationToken);
}
