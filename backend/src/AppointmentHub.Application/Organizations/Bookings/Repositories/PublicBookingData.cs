using AppointmentHub.Application.Organizations.Appointments.Repositories;

namespace AppointmentHub.Application.Organizations.Bookings.Repositories;

public sealed record PublicBookingSettingsData(string PublicSlug, bool IsEnabled);

public sealed record PublicBookingOptionData(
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
    short DurationMinutes,
    decimal Price,
    long StaffUserId,
    string StaffDisplayName);

public sealed record PublicBookingContext(
    long OrganizationId,
    string OrganizationName,
    string ServiceName,
    short DurationMinutes,
    decimal Price,
    string LocationTimeZoneId);

public sealed record GuestBookingVerification(
    Guid VerificationId,
    DateTime ExpiresAtUtc);

public sealed record GuestBookingConfirmation(
    byte OutcomeCode,
    AppointmentData? Appointment);
