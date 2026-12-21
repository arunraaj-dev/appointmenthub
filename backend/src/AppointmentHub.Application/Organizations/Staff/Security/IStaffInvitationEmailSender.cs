namespace AppointmentHub.Application.Organizations.Staff.Security;

public interface IStaffInvitationEmailSender
{
    Task SendAsync(
        string email,
        string displayName,
        string organizationName,
        string acceptanceUrl,
        CancellationToken cancellationToken);
}
