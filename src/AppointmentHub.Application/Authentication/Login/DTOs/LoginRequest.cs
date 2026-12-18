namespace AppointmentHub.Application.Authentication.Login.DTOs;

/// <summary>Credentials and optional organization selection for signing in.</summary>
public sealed record LoginRequest
{
    public required string Email { get; init; }

    public required string Password { get; init; }

    public long? OrganizationId { get; init; }

    public override string ToString() =>
        $"{nameof(LoginRequest)} {{ [credentials redacted] }}";
}
