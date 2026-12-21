namespace AppointmentHub.Application.Organizations.Registration.DTOs;

/// <summary>Identifiers created when an organization is registered.</summary>
public sealed record OrganizationRegistrationResult(
    long UserId,
    long OrganizationId,
    long LocationId);
