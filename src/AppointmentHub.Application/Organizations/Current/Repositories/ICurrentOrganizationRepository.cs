namespace AppointmentHub.Application.Organizations.Current.Repositories;

public interface ICurrentOrganizationRepository
{
    Task<(CurrentOrganizationData Organization, IReadOnlyList<CurrentLocationData> Locations)?>
        GetByMembershipAsync(
            long userId,
            long organizationId,
            CancellationToken cancellationToken);
}
