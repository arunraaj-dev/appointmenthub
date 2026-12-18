using AppointmentHub.Application.Organizations.Services.DTOs;

namespace AppointmentHub.Application.Organizations.Services.Services;

public interface IServiceManagementService
{
    Task<IReadOnlyList<ServiceResponse>?> GetAllAsync(
        long userId,
        long organizationId,
        CancellationToken cancellationToken);

    Task<ServiceResponse?> GetAsync(
        long userId,
        long organizationId,
        long serviceId,
        CancellationToken cancellationToken);

    Task<ServiceResponse?> CreateAsync(
        long userId,
        long organizationId,
        CreateServiceRequest request,
        CancellationToken cancellationToken);

    Task<bool> UpdateAsync(
        long userId,
        long organizationId,
        long serviceId,
        UpdateServiceRequest request,
        CancellationToken cancellationToken);

    Task<bool> DeactivateAsync(
        long userId,
        long organizationId,
        long serviceId,
        CancellationToken cancellationToken);

    Task<ServiceLocationOfferResponse?> SetLocationOfferAsync(
        long userId,
        long organizationId,
        long serviceId,
        long locationId,
        SetServiceLocationOfferRequest request,
        CancellationToken cancellationToken);

    Task<bool> DeactivateLocationOfferAsync(
        long userId,
        long organizationId,
        long serviceId,
        long locationId,
        CancellationToken cancellationToken);
}
