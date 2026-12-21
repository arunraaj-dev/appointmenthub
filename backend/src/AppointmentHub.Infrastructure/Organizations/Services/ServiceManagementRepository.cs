using System.Data;
using AppointmentHub.Application.Organizations.Services.DTOs;
using AppointmentHub.Application.Organizations.Services.Repositories;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AppointmentHub.Infrastructure.Organizations.Services;

public sealed class ServiceManagementRepository(string connectionString)
    : IServiceManagementRepository
{
    public Task<IReadOnlyList<ServiceData>?> GetAllAsync(
        long userId,
        long organizationId,
        CancellationToken cancellationToken) =>
        GetServicesAsync(userId, organizationId, null, cancellationToken);

    public async Task<ServiceData?> GetAsync(
        long userId,
        long organizationId,
        long serviceId,
        CancellationToken cancellationToken)
    {
        var services = await GetServicesAsync(
            userId,
            organizationId,
            serviceId,
            cancellationToken);

        return services?.SingleOrDefault();
    }

    public async Task<ServiceData?> CreateAsync(
        long userId,
        long organizationId,
        CreateServiceRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId, DbType.Int64);
        parameters.Add("OrganizationId", organizationId, DbType.Int64);
        parameters.Add("Name", request.Name, DbType.String, size: 120);
        parameters.Add("Description", request.Description, DbType.String, size: 500);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_Service_Create",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        var service = await connection.QuerySingleOrDefaultAsync<ServiceRow>(command);
        return service is null ? null : ToData(service, []);
    }

    public async Task<bool> UpdateAsync(
        long userId,
        long organizationId,
        long serviceId,
        UpdateServiceRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId, DbType.Int64);
        parameters.Add("OrganizationId", organizationId, DbType.Int64);
        parameters.Add("ServiceId", serviceId, DbType.Int64);
        parameters.Add("Name", request.Name, DbType.String, size: 120);
        parameters.Add("Description", request.Description, DbType.String, size: 500);
        parameters.Add("IsActive", request.IsActive, DbType.Boolean);

        return await ExecuteBooleanProcedureAsync(
            "dbo.usp_Service_Update",
            parameters,
            cancellationToken);
    }

    public Task<bool> DeactivateAsync(
        long userId,
        long organizationId,
        long serviceId,
        CancellationToken cancellationToken)
    {
        var parameters = new
        {
            UserId = userId,
            OrganizationId = organizationId,
            ServiceId = serviceId
        };

        return ExecuteBooleanProcedureAsync(
            "dbo.usp_Service_Deactivate",
            parameters,
            cancellationToken);
    }

    public async Task<ServiceLocationOfferData?> SetLocationOfferAsync(
        long userId,
        long organizationId,
        long serviceId,
        long locationId,
        SetServiceLocationOfferRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId, DbType.Int64);
        parameters.Add("OrganizationId", organizationId, DbType.Int64);
        parameters.Add("ServiceId", serviceId, DbType.Int64);
        parameters.Add("LocationId", locationId, DbType.Int64);
        parameters.Add("DurationMinutes", request.DurationMinutes, DbType.Int16);
        parameters.Add(
            "Price",
            request.Price,
            DbType.Decimal,
            precision: 10,
            scale: 2);
        parameters.Add("IsActive", request.IsActive, DbType.Boolean);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_Service_SetLocationOffer",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        var offer = await connection.QuerySingleOrDefaultAsync<ServiceLocationOfferResultRow>(command);
        return offer is null ? null : ToData(offer);
    }

    public Task<bool> DeactivateLocationOfferAsync(
        long userId,
        long organizationId,
        long serviceId,
        long locationId,
        CancellationToken cancellationToken)
    {
        var parameters = new
        {
            UserId = userId,
            OrganizationId = organizationId,
            ServiceId = serviceId,
            LocationId = locationId
        };

        return ExecuteBooleanProcedureAsync(
            "dbo.usp_Service_DeactivateLocationOffer",
            parameters,
            cancellationToken);
    }

    private async Task<IReadOnlyList<ServiceData>?> GetServicesAsync(
        long userId,
        long organizationId,
        long? serviceId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_Service_Get",
            new { UserId = userId, OrganizationId = organizationId, ServiceId = serviceId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        using var results = await connection.QueryMultipleAsync(command);
        var isAuthorized = await results.ReadSingleAsync<bool>();
        var services = (await results.ReadAsync<ServiceRow>()).AsList();
        var offers = (await results.ReadAsync<ServiceLocationOfferRow>()).AsList();

        if (!isAuthorized)
        {
            return null;
        }

        var offersByService = offers
            .GroupBy(offer => offer.ServiceId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<ServiceLocationOfferData>)group
                .Select(ToData)
                    .ToArray());

        return services
            .Select(service => ToData(
                service,
                offersByService.TryGetValue(service.ServiceId, out var serviceOffers)
                    ? serviceOffers
                    : []))
            .ToArray();
    }

    private async Task<bool> ExecuteBooleanProcedureAsync(
        string procedureName,
        object parameters,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            procedureName,
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleAsync<bool>(command);
    }

    private static ServiceData ToData(
        ServiceRow service,
        IReadOnlyList<ServiceLocationOfferData> locations) =>
        new(service.ServiceId, service.Name, service.Description, service.IsActive, locations);

    private static ServiceLocationOfferData ToData(ServiceLocationOfferRow offer) =>
        new(
            offer.LocationId,
            offer.LocationName,
            offer.DurationMinutes,
            offer.Price,
            offer.IsActive);

    private static ServiceLocationOfferData ToData(ServiceLocationOfferResultRow offer) =>
        new(
            offer.LocationId,
            offer.LocationName,
            offer.DurationMinutes,
            offer.Price,
            offer.IsActive);

    private sealed record ServiceRow(
        long ServiceId,
        string Name,
        string? Description,
        bool IsActive);

    private sealed record ServiceLocationOfferRow(
        long ServiceId,
        long LocationId,
        string LocationName,
        short DurationMinutes,
        decimal Price,
        bool IsActive);

    private sealed record ServiceLocationOfferResultRow(
        long LocationId,
        string LocationName,
        short DurationMinutes,
        decimal Price,
        bool IsActive);
}
