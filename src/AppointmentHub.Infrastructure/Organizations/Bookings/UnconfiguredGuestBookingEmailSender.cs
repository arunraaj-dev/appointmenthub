using AppointmentHub.Application.Organizations.Bookings.Services;

namespace AppointmentHub.Infrastructure.Organizations.Bookings;

public sealed class UnconfiguredGuestBookingEmailSender : IGuestBookingEmailSender
{
    public bool IsConfigured => false;

    public Task SendVerificationCodeAsync(
        string email,
        string customerName,
        string organizationName,
        string code,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken) =>
        Task.FromException(
            new InvalidOperationException("Guest booking email delivery is not configured."));
}
