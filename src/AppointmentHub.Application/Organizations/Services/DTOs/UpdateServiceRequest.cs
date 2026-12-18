namespace AppointmentHub.Application.Organizations.Services.DTOs;

/// <summary>Updated catalog details and active state for a service.</summary>
public sealed record UpdateServiceRequest
{
    /// <summary>Customer-facing name of the service.</summary>
    public required string Name { get; init; }

    /// <summary>Optional description of what the service includes.</summary>
    public string? Description { get; init; }

    /// <summary>Whether the service can be offered at locations.</summary>
    public bool IsActive { get; init; }
}
