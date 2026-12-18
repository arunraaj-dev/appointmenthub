using AppointmentHub.Application.Organizations.Current.DTOs;
using AppointmentHub.Application.Organizations.Current.Repositories;

namespace AppointmentHub.Application.Organizations.Current.Services;

public sealed class CurrentOrganizationService(ICurrentOrganizationRepository repository)
    : ICurrentOrganizationService
{
    public async Task<CurrentOrganizationResponse?> GetAsync(
        long userId,
        long organizationId,
        CancellationToken cancellationToken)
    {
        var result = await repository.GetByMembershipAsync(
            userId,
            organizationId,
            cancellationToken);

        if (result is null)
        {
            return null;
        }

        var (organization, locations) = result.Value;
        return new CurrentOrganizationResponse(
            organization.OrganizationId,
            organization.OrganizationName,
            organization.BusinessType,
            organization.ContactEmail,
            organization.ContactPhone,
            organization.BaseCurrencyCode,
            locations.Select(location => new CurrentLocationResponse(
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
                    : null)).ToArray());
    }
}
