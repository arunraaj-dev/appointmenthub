namespace AppointmentHub.Application.Organizations.Bookings.DTOs;

/// <summary>Public business, service, location, and staff information available for booking.</summary>
public sealed record PublicBookingOptionResponse(
    string PublicSlug,
    string OrganizationName,
    long LocationId,
    string LocationName,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string? Region,
    string? PostalCode,
    string CountryCode,
    string LocationTimeZoneId,
    long ServiceId,
    string ServiceName,
    string? ServiceDescription,
    int DurationMinutes,
    decimal Price,
    long StaffUserId,
    string StaffDisplayName);

/// <summary>Confirmation details returned after an email verification code is sent.</summary>
public sealed record GuestBookingVerificationResponse(
    Guid VerificationId,
    DateTimeOffset ExpiresAtUtc);

/// <summary>Request body for verifying a guest booking email code.</summary>
public sealed record ConfirmGuestBookingRequest
{
    /// <summary>Eight-digit code sent to the guest's email address.</summary>
    public required string Code { get; init; }
}
