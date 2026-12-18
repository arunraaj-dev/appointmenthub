using AppointmentHub.Application.Organizations.Staff.Security;
using Microsoft.Extensions.Logging;

namespace AppointmentHub.Infrastructure.Organizations.Staff;

public sealed class DevelopmentStaffInvitationEmailSender(
    ILogger<DevelopmentStaffInvitationEmailSender> logger)
    : IStaffInvitationEmailSender
{
    public Task SendAsync(
        string email,
        string displayName,
        string organizationName,
        string acceptanceUrl,
        CancellationToken cancellationToken)
    {
        logger.LogWarning(
            "Development staff invitation generated for {Email} in {Organization}. Acceptance URL: {AcceptanceUrl}",
            email,
            organizationName,
            acceptanceUrl);

        return Task.CompletedTask;
    }
}
