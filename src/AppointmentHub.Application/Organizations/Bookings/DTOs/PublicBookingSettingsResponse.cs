namespace AppointmentHub.Application.Organizations.Bookings.DTOs;

/// <summary>Owner settings and shareable identifier for public online booking.</summary>
public sealed record PublicBookingSettingsResponse(
    string PublicSlug,
    bool IsEnabled);

/// <summary>Enables or disables customer-facing guest booking for an organization.</summary>
public sealed record UpdatePublicBookingSettingsRequest
{
    /// <summary>Whether the organization accepts public online bookings.</summary>
    public required bool IsEnabled { get; init; }
}
