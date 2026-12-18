namespace AppointmentHub.Application.Organizations.Services.DTOs;

/// <summary>Price and appointment duration for offering a service at one location.</summary>
public sealed record SetServiceLocationOfferRequest
{
    /// <summary>Appointment length in minutes, from 1 through 1440.</summary>
    public required int DurationMinutes { get; init; }

    /// <summary>Price in the organization's base currency (currently INR).</summary>
    public required decimal Price { get; init; }

    /// <summary>Whether this location currently offers the service.</summary>
    public bool IsActive { get; init; } = true;
}
