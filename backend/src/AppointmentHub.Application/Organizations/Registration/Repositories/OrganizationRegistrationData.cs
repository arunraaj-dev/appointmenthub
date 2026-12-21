using AppointmentHub.Application.Organizations.Registration.DTOs;

namespace AppointmentHub.Application.Organizations.Registration.Repositories;

public sealed class OrganizationRegistrationData
{
    public required string DisplayName { get; init; }
    public required string Email { get; init; }
    public required string NormalizedEmail { get; init; }
    public required string PasswordHash { get; init; }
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

    public static OrganizationRegistrationData From(
        RegisterOrganizationRequest request,
        string passwordHash)
    {
        var email = request.Email.Trim();

        return new OrganizationRegistrationData
        {
            DisplayName = request.DisplayName.Trim(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            PasswordHash = passwordHash,
            OrganizationName = request.OrganizationName.Trim(),
            BusinessType = request.BusinessType.Trim(),
            ContactEmail = request.ContactEmail.Trim(),
            ContactPhone = TrimToNull(request.ContactPhone),
            LocationName = request.LocationName.Trim(),
            AddressLine1 = request.AddressLine1.Trim(),
            AddressLine2 = TrimToNull(request.AddressLine2),
            City = request.City.Trim(),
            Region = TrimToNull(request.Region),
            PostalCode = TrimToNull(request.PostalCode),
            TimeZoneId = request.TimeZoneId.Trim(),
            CountryCode = request.CountryCode.Trim().ToUpperInvariant()
        };
    }

    private static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
