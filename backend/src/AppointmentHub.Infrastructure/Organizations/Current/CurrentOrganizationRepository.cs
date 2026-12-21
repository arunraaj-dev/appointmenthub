using AppointmentHub.Application.Organizations.Current.Repositories;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AppointmentHub.Infrastructure.Organizations.Current;

public sealed class CurrentOrganizationRepository(string connectionString)
    : ICurrentOrganizationRepository
{
    public async Task<(CurrentOrganizationData Organization, IReadOnlyList<CurrentLocationData> Locations)?>
        GetByMembershipAsync(
            long userId,
            long organizationId,
            CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_Organization_GetCurrent",
            new { UserId = userId, OrganizationId = organizationId },
            commandType: System.Data.CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        using var results = await connection.QueryMultipleAsync(command);
        var organization = await results.ReadSingleOrDefaultAsync<CurrentOrganizationData>();
        if (organization is null)
        {
            return null;
        }

        var locations = (await results.ReadAsync<CurrentLocationData>()).AsList();
        return (organization, locations);
    }
}
