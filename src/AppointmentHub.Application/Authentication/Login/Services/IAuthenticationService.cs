using AppointmentHub.Application.Authentication.Login.DTOs;

namespace AppointmentHub.Application.Authentication.Login.Services;

public interface IAuthenticationService
{
    Task<LoginResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken);
}
