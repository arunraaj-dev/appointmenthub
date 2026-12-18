using System.Data;
using AppointmentHub.Application.Organizations.Staff.TimeOff.DTOs;
using AppointmentHub.Application.Organizations.Staff.TimeOff.Exceptions;
using AppointmentHub.Application.Organizations.Staff.TimeOff.Repositories;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AppointmentHub.Infrastructure.Organizations.Staff;

public sealed class StaffTimeOffRepository(string connectionString)
    : IStaffTimeOffRepository
{
    public async Task<IReadOnlyList<StaffTimeOffResponse>?> GetAllAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId, DbType.Int64);
        parameters.Add("OrganizationId", organizationId, DbType.Int64);
        parameters.Add("StaffUserId", staffUserId, DbType.Int64);
        parameters.Add("LocationId", locationId, DbType.Int64);
        parameters.Add("TimeOffId", (long?)null, DbType.Int64);
        parameters.Add("FromDate", fromDate.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("ToDate", toDate.ToDateTime(TimeOnly.MinValue), DbType.Date);

        var command = new CommandDefinition(
            "dbo.usp_StaffTimeOff_Get",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        using var results = await connection.QueryMultipleAsync(command);
        var isAccessible = await results.ReadSingleAsync<bool>();
        var rows = (await results.ReadAsync<StaffTimeOffRow>()).AsList();

        return isAccessible ? rows.Select(ToResponse).ToArray() : null;
    }

    public async Task<StaffTimeOffResponse?> GetAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        long timeOffId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId, DbType.Int64);
        parameters.Add("OrganizationId", organizationId, DbType.Int64);
        parameters.Add("StaffUserId", staffUserId, DbType.Int64);
        parameters.Add("LocationId", locationId, DbType.Int64);
        parameters.Add("TimeOffId", timeOffId, DbType.Int64);
        parameters.Add("FromDate", DateOnly.MinValue.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("ToDate", DateOnly.MaxValue.ToDateTime(TimeOnly.MinValue), DbType.Date);

        var command = new CommandDefinition(
            "dbo.usp_StaffTimeOff_Get",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        using var results = await connection.QueryMultipleAsync(command);
        var isAccessible = await results.ReadSingleAsync<bool>();
        var row = await results.ReadSingleOrDefaultAsync<StaffTimeOffRow>();

        return isAccessible && row is not null ? ToResponse(row) : null;
    }

    public async Task<StaffTimeOffResponse?> CreateAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        CreateStaffTimeOffRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId, DbType.Int64);
        parameters.Add("OrganizationId", organizationId, DbType.Int64);
        parameters.Add("StaffUserId", staffUserId, DbType.Int64);
        parameters.Add("LocationId", locationId, DbType.Int64);
        parameters.Add("StartDate", request.StartDate.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("EndDate", request.EndDate.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("StartTime", request.StartTime?.ToTimeSpan(), DbType.Time);
        parameters.Add("EndTime", request.EndTime?.ToTimeSpan(), DbType.Time);
        parameters.Add("ReasonCode", request.ReasonCode, DbType.AnsiString, size: 20);
        parameters.Add("Note", request.Note, DbType.String, size: 500);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_StaffTimeOff_Create",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        try
        {
            var row = await connection.QuerySingleOrDefaultAsync<StaffTimeOffRow>(command);
            return row is null ? null : ToResponse(row);
        }
        catch (SqlException exception) when (exception.Number == 51160)
        {
            throw new StaffTimeOffConflictException(exception);
        }
    }

    public async Task<bool> CancelAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        long timeOffId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_StaffTimeOff_Cancel",
            new { UserId = userId, OrganizationId = organizationId, StaffUserId = staffUserId, LocationId = locationId, TimeOffId = timeOffId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleAsync<bool>(command);
    }

    private static StaffTimeOffResponse ToResponse(StaffTimeOffRow row) =>
        new(
            row.TimeOffId,
            row.StaffUserId,
            row.LocationId,
            row.LocationTimeZoneId,
            DateOnly.FromDateTime(row.StartDate),
            DateOnly.FromDateTime(row.EndDate),
            row.StartTime is TimeSpan startTime ? TimeOnly.FromTimeSpan(startTime) : null,
            row.EndTime is TimeSpan endTime ? TimeOnly.FromTimeSpan(endTime) : null,
            row.ReasonCode,
            row.Note,
            row.IsActive,
            new DateTimeOffset(DateTime.SpecifyKind(row.CreatedAtUtc, DateTimeKind.Utc)));

    private sealed record StaffTimeOffRow(
        long TimeOffId,
        long StaffUserId,
        long LocationId,
        string LocationTimeZoneId,
        DateTime StartDate,
        DateTime EndDate,
        TimeSpan? StartTime,
        TimeSpan? EndTime,
        string ReasonCode,
        string? Note,
        bool IsActive,
        DateTime CreatedAtUtc);
}
