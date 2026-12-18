using AppointmentHub.Application.Organizations.Current.DTOs;

namespace AppointmentHub.Application.Organizations.Current.Services;

public interface ICurrentOrganizationService
{
    Task<CurrentOrganizationResponse?> GetAsync(
        long userId,
        long organizationId,
        CancellationToken cancellationToken);
}
