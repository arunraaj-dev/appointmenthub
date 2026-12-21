namespace AppointmentHub.Application.Authentication.Login.Security;

public interface IAccessTokenIssuer
{
    IssuedAccessToken Issue(
        long userId,
        string email,
        long organizationId,
        string roleCode);
}
