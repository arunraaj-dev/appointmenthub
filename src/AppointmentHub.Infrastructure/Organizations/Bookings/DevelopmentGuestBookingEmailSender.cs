using AppointmentHub.Application.Organizations.Bookings.Services;
using Microsoft.Extensions.Logging;

namespace AppointmentHub.Infrastructure.Organizations.Bookings;

public sealed class DevelopmentGuestBookingEmailSender(
    ILogger<DevelopmentGuestBookingEmailSender> logger)
    : IGuestBookingEmailSender
{
    public bool IsConfigured => true;

    public Task SendVerificationCodeAsync(
        string email,
        string customerName,
        string organizationName,
        string code,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken)
    {
        logger.LogWarning(
            "Development guest booking code generated for {Email} ({CustomerName}) booking with {Organization}. Code: {Code}; expires at {ExpiresAtUtc}.",
            email,
            customerName,
            organizationName,
            code,
            expiresAtUtc);

        return Task.CompletedTask;
    }
}
