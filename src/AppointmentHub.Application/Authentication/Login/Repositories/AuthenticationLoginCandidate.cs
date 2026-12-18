namespace AppointmentHub.Application.Authentication.Login.Repositories;

public sealed record AuthenticationLoginCandidate(
    long UserId,
    string DisplayName,
    string Email,
    string PasswordHash,
    long OrganizationId,
    string RoleCode);
