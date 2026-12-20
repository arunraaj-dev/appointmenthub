using AppointmentHub.Application.Organizations.Appointments.DTOs;
using AppointmentHub.Application.Organizations.Bookings.DTOs;
using AppointmentHub.Application.Organizations.Staff.Availability.DTOs;

namespace AppointmentHub.Application.Organizations.Bookings.Services;

public interface IPublicBookingService
{
    Task<PublicBookingSettingsResponse?> GetSettingsAsync(
        long userId,
        long organizationId,
        CancellationToken cancellationToken);

    Task<bool> SetEnabledAsync(
        long userId,
        long organizationId,
        bool isEnabled,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PublicBookingOptionResponse>?> GetOptionsAsync(
        string publicSlug,
        CancellationToken cancellationToken);

    Task<AvailabilityResponse?> GetAvailabilityAsync(
        string publicSlug,
        long staffUserId,
        long locationId,
        long serviceId,
        DateOnly date,
        int slotIntervalMinutes,
        CancellationToken cancellationToken);

    Task<GuestBookingVerificationResponse?> RequestVerificationAsync(
        string publicSlug,
        RequestGuestBookingVerificationRequest request,
        CancellationToken cancellationToken);

    Task<AppointmentResponse?> ConfirmVerificationAsync(
        string publicSlug,
        Guid verificationId,
        ConfirmGuestBookingRequest request,
        CancellationToken cancellationToken);
}
