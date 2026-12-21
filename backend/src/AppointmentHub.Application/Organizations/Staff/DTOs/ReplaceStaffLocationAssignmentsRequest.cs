namespace AppointmentHub.Application.Organizations.Staff.DTOs;

/// <summary>Location assignments to replace for a staff member.</summary>
public sealed record ReplaceStaffLocationAssignmentsRequest
{
    public IReadOnlyList<long> LocationIds { get; init; } = [];
}
