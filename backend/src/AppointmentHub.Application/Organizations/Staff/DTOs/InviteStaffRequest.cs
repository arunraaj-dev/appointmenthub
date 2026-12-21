namespace AppointmentHub.Application.Organizations.Staff.DTOs;

/// <summary>Details for inviting a staff member to an organization.</summary>
public sealed record InviteStaffRequest
{
    public required string DisplayName { get; init; }

    public required string Email { get; init; }

    public string RoleCode { get; init; } = "Staff";

    public IReadOnlyList<long>? LocationIds { get; init; } = [];
}
