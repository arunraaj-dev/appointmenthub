using AppointmentHub.Application.Organizations.Services.DTOs;
using AppointmentHub.Application.Organizations.Services.Repositories;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Services.Services;

public sealed class ServiceManagementService(
    IServiceManagementRepository repository,
    IValidator<CreateServiceRequest> createValidator,
    IValidator<UpdateServiceRequest> updateValidator,
    IValidator<SetServiceLocationOfferRequest> offerValidator)
    : IServiceManagementService
{
    public async Task<IReadOnlyList<ServiceResponse>?> GetAllAsync(
        long userId,
        long organizationId,
        CancellationToken cancellationToken)
    {
        var services = await repository.GetAllAsync(userId, organizationId, cancellationToken);
        return services?.Select(ToResponse).ToArray();
    }

    public async Task<ServiceResponse?> GetAsync(
        long userId,
        long organizationId,
        long serviceId,
        CancellationToken cancellationToken)
    {
        var service = await repository.GetAsync(
            userId,
            organizationId,
            serviceId,
            cancellationToken);

        return service is null ? null : ToResponse(service);
    }

    public async Task<ServiceResponse?> CreateAsync(
        long userId,
        long organizationId,
        CreateServiceRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var service = await repository.CreateAsync(
            userId,
            organizationId,
            request,
            cancellationToken);

        return service is null ? null : ToResponse(service);
    }

    public async Task<bool> UpdateAsync(
        long userId,
        long organizationId,
        long serviceId,
        UpdateServiceRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        return await repository.UpdateAsync(
            userId,
            organizationId,
            serviceId,
            request,
            cancellationToken);
    }

    public Task<bool> DeactivateAsync(
        long userId,
        long organizationId,
        long serviceId,
        CancellationToken cancellationToken) =>
        repository.DeactivateAsync(userId, organizationId, serviceId, cancellationToken);

    public async Task<ServiceLocationOfferResponse?> SetLocationOfferAsync(
        long userId,
        long organizationId,
        long serviceId,
        long locationId,
        SetServiceLocationOfferRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await offerValidator.ValidateAndThrowAsync(request, cancellationToken);

        var offer = await repository.SetLocationOfferAsync(
            userId,
            organizationId,
            serviceId,
            locationId,
            request,
            cancellationToken);

        return offer is null ? null : ToResponse(offer);
    }

    public Task<bool> DeactivateLocationOfferAsync(
        long userId,
        long organizationId,
        long serviceId,
        long locationId,
        CancellationToken cancellationToken) =>
        repository.DeactivateLocationOfferAsync(
            userId,
            organizationId,
            serviceId,
            locationId,
            cancellationToken);

    private static ServiceResponse ToResponse(ServiceData service) =>
        new(
            service.ServiceId,
            service.Name,
            service.Description,
            service.IsActive,
            service.Locations.Select(ToResponse).ToArray());

    private static ServiceLocationOfferResponse ToResponse(ServiceLocationOfferData offer) =>
        new(
            offer.LocationId,
            offer.LocationName,
            offer.DurationMinutes,
            offer.Price,
            offer.IsActive);
}
