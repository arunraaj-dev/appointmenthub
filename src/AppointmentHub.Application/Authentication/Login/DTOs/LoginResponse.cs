namespace AppointmentHub.Application.Authentication.Login.DTOs;

/// <summary>Bearer access token and selected organization context.</summary>
public sealed record LoginResponse(
    long UserId,
    long OrganizationId,
    string RoleCode,
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAtUtc);
