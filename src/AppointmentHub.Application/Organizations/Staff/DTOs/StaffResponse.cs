namespace AppointmentHub.Application.Organizations.Staff.DTOs;

/// <summary>A staff member and their active organization locations.</summary>
public sealed record StaffResponse(
    long UserId,
    string DisplayName,
    string Email,
    string RoleCode,
    bool IsActive,
    IReadOnlyList<StaffLocationResponse> Locations);

/// <summary>A location assigned to a staff member.</summary>
public sealed record StaffLocationResponse(
    long LocationId,
    string LocationName,
    bool IsActive);

/// <summary>Result of creating a pending staff invitation.</summary>
public sealed record StaffInvitationResponse(
    string Token,
    string OrganizationName,
    DateTimeOffset ExpiresAtUtc);
