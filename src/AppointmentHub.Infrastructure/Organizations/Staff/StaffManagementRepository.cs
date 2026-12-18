using System.Data;
using AppointmentHub.Application.Organizations.Staff.DTOs;
using AppointmentHub.Application.Organizations.Staff.Repositories;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AppointmentHub.Infrastructure.Organizations.Staff;

public sealed class StaffManagementRepository(string connectionString)
    : IStaffManagementRepository
{
    public async Task<IReadOnlyList<StaffResponse>?> GetAllAsync(
        long userId,
        long organizationId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_Staff_GetAll",
            new { UserId = userId, OrganizationId = organizationId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        using var results = await connection.QueryMultipleAsync(command);
        var isAuthorized = await results.ReadSingleAsync<bool>();
        var staffRows = (await results.ReadAsync<StaffRow>()).AsList();
        var locationRows = (await results.ReadAsync<StaffLocationRow>()).AsList();

        if (!isAuthorized)
        {
            return null;
        }

        var locationsByUser = locationRows
            .GroupBy(row => row.UserId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<StaffLocationResponse>)group
                    .Select(row => new StaffLocationResponse(
                        row.LocationId,
                        row.LocationName,
                        row.IsActive))
                    .ToArray());

        return staffRows
            .Select(row => new StaffResponse(
                row.UserId,
                row.DisplayName,
                row.Email,
                row.RoleCode,
                row.IsActive,
                locationsByUser.TryGetValue(row.UserId, out var locations)
                    ? locations
                    : []))
            .ToArray();
    }

    public async Task<string?> InviteAsync(
        long userId,
        long organizationId,
        InviteStaffRequest request,
        string normalizedEmail,
        string tokenHash,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken)
    {
        var locationTable = new DataTable();
        locationTable.Columns.Add("LocationId", typeof(long));
        foreach (var locationId in request.LocationIds ?? [])
        {
            locationTable.Rows.Add(locationId);
        }

        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId, DbType.Int64);
        parameters.Add("OrganizationId", organizationId, DbType.Int64);
        parameters.Add("DisplayName", request.DisplayName, DbType.String, size: 120);
        parameters.Add("Email", request.Email, DbType.String, size: 254);
        parameters.Add("NormalizedEmail", normalizedEmail, DbType.String, size: 254);
        parameters.Add("RoleCode", request.RoleCode, DbType.AnsiString, size: 20);
        parameters.Add("TokenHash", tokenHash, DbType.AnsiStringFixedLength, size: 64);
        parameters.Add("ExpiresAtUtc", expiresAtUtc.UtcDateTime, DbType.DateTime2);
        parameters.Add("LocationIds", locationTable.AsTableValuedParameter("dbo.IdList"));

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_Staff_Invite",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        var result = await connection.QuerySingleOrDefaultAsync<InviteResultRow>(command);
        return result?.OrganizationName;
    }

    public async Task<bool> AcceptAsync(
        string tokenHash,
        string passwordHash,
        CancellationToken cancellationToken)
    {
        var parameters = new
        {
            TokenHash = tokenHash,
            PasswordHash = passwordHash
        };

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_Staff_AcceptInvitation",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleAsync<bool>(command);
    }

    public async Task<bool> DeactivateAsync(
        long userId,
        long organizationId,
        long staffUserId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_Staff_Deactivate",
            new { UserId = userId, OrganizationId = organizationId, StaffUserId = staffUserId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleAsync<bool>(command);
    }

    public async Task<bool> ReplaceLocationAssignmentsAsync(
        long userId,
        long organizationId,
        long staffUserId,
        IReadOnlyList<long> locationIds,
        CancellationToken cancellationToken)
    {
        var locationTable = new DataTable();
        locationTable.Columns.Add("LocationId", typeof(long));
        foreach (var locationId in locationIds)
        {
            locationTable.Rows.Add(locationId);
        }

        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId, DbType.Int64);
        parameters.Add("OrganizationId", organizationId, DbType.Int64);
        parameters.Add("StaffUserId", staffUserId, DbType.Int64);
        parameters.Add("LocationIds", locationTable.AsTableValuedParameter("dbo.IdList"));

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_Staff_ReplaceLocationAssignments",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleAsync<bool>(command);
    }

    private sealed record StaffRow(
        long UserId,
        string DisplayName,
        string Email,
        string RoleCode,
        bool IsActive);

    private sealed record StaffLocationRow(
        long UserId,
        long LocationId,
        string LocationName,
        bool IsActive);

    private sealed record InviteResultRow(string OrganizationName);
}
