using AppointmentHub.Application.Organizations.Registration.DTOs;

namespace AppointmentHub.Application.Organizations.Registration.Services;

public interface IOrganizationRegistrationService
{
    Task<OrganizationRegistrationResult> RegisterAsync(
        RegisterOrganizationRequest request,
        CancellationToken cancellationToken);
}
