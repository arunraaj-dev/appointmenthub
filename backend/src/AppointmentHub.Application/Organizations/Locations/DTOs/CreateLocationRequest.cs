namespace AppointmentHub.Application.Organizations.Locations.DTOs;

/// <summary>Details for creating an additional location in the authenticated organization.</summary>
public sealed record CreateLocationRequest
{
    /// <summary>Display name of the location.</summary>
    public required string LocationName { get; init; }

    /// <summary>Primary street address.</summary>
    public required string AddressLine1 { get; init; }

    /// <summary>Optional secondary street address.</summary>
    public string? AddressLine2 { get; init; }

    /// <summary>City where the location operates.</summary>
    public required string City { get; init; }

    /// <summary>Optional state, province, or region.</summary>
    public string? Region { get; init; }

    /// <summary>Optional postal or ZIP code.</summary>
    public string? PostalCode { get; init; }

    /// <summary>Two-letter country code.</summary>
    public string CountryCode { get; init; } = "IN";

    /// <summary>Time-zone identifier used for the location's local schedule.</summary>
    public required string TimeZoneId { get; init; }

    public override string ToString() =>
        $"{nameof(CreateLocationRequest)} {{ [values redacted] }}";
}
