namespace AppointmentHub.Application.Organizations.Services.DTOs;

/// <summary>Information needed to add a service to the authenticated organization's catalog.</summary>
public sealed record CreateServiceRequest
{
    /// <summary>Customer-facing name of the service.</summary>
    public required string Name { get; init; }

    /// <summary>Optional description of what the service includes.</summary>
    public string? Description { get; init; }
}
