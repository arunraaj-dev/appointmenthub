namespace AppointmentHub.Application.Organizations.Bookings.Services;

public interface IGuestBookingEmailSender
{
    bool IsConfigured { get; }

    Task SendVerificationCodeAsync(
        string email,
        string customerName,
        string organizationName,
        string code,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken);
}
