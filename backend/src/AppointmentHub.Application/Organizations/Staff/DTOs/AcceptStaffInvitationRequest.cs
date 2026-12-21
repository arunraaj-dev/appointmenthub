namespace AppointmentHub.Application.Organizations.Staff.DTOs;

/// <summary>Credentials used to accept a staff invitation.</summary>
public sealed record AcceptStaffInvitationRequest
{
    public required string Token { get; init; }

    public required string Password { get; init; }

    public override string ToString() =>
        $"{nameof(AcceptStaffInvitationRequest)} {{ [credentials redacted] }}";
}
