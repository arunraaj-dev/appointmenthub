using AppointmentHub.Application.Organizations.Registration.DTOs;

namespace AppointmentHub.Application.Organizations.Registration.Repositories;

public interface IOrganizationRegistrationRepository
{
    Task<OrganizationRegistrationResult> RegisterAsync(
        OrganizationRegistrationData registration,
        CancellationToken cancellationToken);
}
