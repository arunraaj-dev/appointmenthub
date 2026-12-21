using System.Data;
using AppointmentHub.Application.Organizations.Locations.Repositories;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AppointmentHub.Infrastructure.Organizations.Locations;

public sealed class LocationRepository(string connectionString) : ILocationRepository
{
    public async Task<LocationData?> CreateAsync(
        long userId,
        long organizationId,
        LocationCreationData location,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(location);

        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId, DbType.Int64);
        parameters.Add("OrganizationId", organizationId, DbType.Int64);
        parameters.Add("LocationName", location.LocationName, DbType.String, size: 120);
        parameters.Add("AddressLine1", location.AddressLine1, DbType.String, size: 200);
        parameters.Add("AddressLine2", location.AddressLine2, DbType.String, size: 200);
        parameters.Add("City", location.City, DbType.String, size: 100);
        parameters.Add("Region", location.Region, DbType.String, size: 100);
        parameters.Add("PostalCode", location.PostalCode, DbType.String, size: 20);
        parameters.Add("CountryCode", location.CountryCode, DbType.AnsiStringFixedLength, size: 2);
        parameters.Add("TimeZoneId", location.TimeZoneId, DbType.String, size: 100);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_Location_Create",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<LocationData>(command);
    }

    public async Task<LocationData?> GetByMembershipAsync(
        long userId,
        long organizationId,
        long locationId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_Location_GetByMembership",
            new { UserId = userId, OrganizationId = organizationId, LocationId = locationId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<LocationData>(command);
    }
}
