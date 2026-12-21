using AppointmentHub.Application.Organizations.Locations.DTOs;
using AppointmentHub.Application.Organizations.Locations.Repositories;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Locations.Services;

public sealed class LocationManagementService(
    ILocationRepository repository,
    IValidator<CreateLocationRequest> validator) : ILocationManagementService
{
    public async Task<LocationResponse?> CreateAsync(
        long userId,
        long organizationId,
        CreateLocationRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var location = new LocationCreationData(
            request.LocationName,
            request.AddressLine1,
            request.AddressLine2,
            request.City,
            request.Region,
            request.PostalCode,
            request.CountryCode,
            request.TimeZoneId);

        var created = await repository.CreateAsync(
            userId,
            organizationId,
            location,
            cancellationToken);

        return created is null ? null : ToResponse(created);
    }

    public async Task<LocationResponse?> GetAsync(
        long userId,
        long organizationId,
        long locationId,
        CancellationToken cancellationToken)
    {
        var location = await repository.GetByMembershipAsync(
            userId,
            organizationId,
            locationId,
            cancellationToken);

        return location is null ? null : ToResponse(location);
    }

    private static LocationResponse ToResponse(LocationData location) =>
        new(
            location.LocationId,
            location.LocationName,
            location.AddressLine1,
            location.AddressLine2,
            location.City,
            location.Region,
            location.PostalCode,
            location.CountryCode,
            location.TimeZoneId,
            location.IsDefault,
            location.BusinessHoursConfiguredAtUtc is DateTime configuredAtUtc
                ? new DateTimeOffset(DateTime.SpecifyKind(configuredAtUtc, DateTimeKind.Utc))
                : null);
}
