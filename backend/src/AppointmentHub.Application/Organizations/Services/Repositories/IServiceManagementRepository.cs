using AppointmentHub.Application.Organizations.Services.DTOs;

namespace AppointmentHub.Application.Organizations.Services.Repositories;

public interface IServiceManagementRepository
{
    Task<IReadOnlyList<ServiceData>?> GetAllAsync(
        long userId,
        long organizationId,
        CancellationToken cancellationToken);

    Task<ServiceData?> GetAsync(
        long userId,
        long organizationId,
        long serviceId,
        CancellationToken cancellationToken);

    Task<ServiceData?> CreateAsync(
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

    Task<ServiceLocationOfferData?> SetLocationOfferAsync(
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
