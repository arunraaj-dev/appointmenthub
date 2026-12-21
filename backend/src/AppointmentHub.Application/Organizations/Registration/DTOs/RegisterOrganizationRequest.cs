namespace AppointmentHub.Application.Organizations.Registration.DTOs;

/// <summary>Payload for registering an organization and its owner.</summary>
public sealed record RegisterOrganizationRequest
{
    public required string DisplayName { get; init; }

    public required string Email { get; init; }

    public required string Password { get; init; }

    public required string OrganizationName { get; init; }

    public required string BusinessType { get; init; }

    public required string ContactEmail { get; init; }

    public required string LocationName { get; init; }

    public required string AddressLine1 { get; init; }

    public required string City { get; init; }

    public required string TimeZoneId { get; init; }

    public string? ContactPhone { get; init; }

    public string? AddressLine2 { get; init; }

    public string? Region { get; init; }

    public string? PostalCode { get; init; }

    public string CountryCode { get; init; } = "IN";

    public override string ToString() =>
        $"{nameof(RegisterOrganizationRequest)} {{ [values redacted] }}";
}
