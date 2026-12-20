using AppointmentHub.Application.Organizations.Bookings.DTOs;

namespace AppointmentHub.Application.Organizations.Bookings.Repositories;

public interface IPublicBookingRepository
{
    Task<PublicBookingSettingsData?> GetSettingsAsync(
        long userId,
        long organizationId,
        CancellationToken cancellationToken);

    Task<bool> SetEnabledAsync(
        long userId,
        long organizationId,
        bool isEnabled,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PublicBookingOptionData>?> GetOptionsAsync(
        string publicSlug,
        CancellationToken cancellationToken);

    Task<PublicBookingContext?> GetContextAsync(
        string publicSlug,
        long staffUserId,
        long locationId,
        long serviceId,
        CancellationToken cancellationToken);

    Task<GuestBookingVerification?> CreateVerificationAsync(
        string publicSlug,
        RequestGuestBookingVerificationRequest request,
        DateTime startsAtUtc,
        DateTime endsAtUtc,
        PublicBookingContext context,
        byte[] codeSalt,
        byte[] codeHash,
        string normalizedEmail,
        CancellationToken cancellationToken);

    Task<byte[]?> GetVerificationSaltAsync(
        Guid verificationId,
        CancellationToken cancellationToken);

    Task<GuestBookingConfirmation> ConfirmVerificationAsync(
        string publicSlug,
        Guid verificationId,
        byte[] codeHash,
        CancellationToken cancellationToken);
}
