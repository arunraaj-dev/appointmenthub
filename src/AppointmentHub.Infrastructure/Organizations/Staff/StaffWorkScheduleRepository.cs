using System.Data;
using AppointmentHub.Application.Organizations.Staff.Schedules.Repositories;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AppointmentHub.Infrastructure.Organizations.Staff;

public sealed class StaffWorkScheduleRepository(string connectionString)
    : IStaffWorkScheduleRepository
{
    public async Task<IReadOnlyList<StaffWorkScheduleIntervalData>?> GetAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_StaffWorkSchedule_Get",
            new { UserId = userId, OrganizationId = organizationId, StaffUserId = staffUserId, LocationId = locationId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        using var results = await connection.QueryMultipleAsync(command);
        var isAccessible = await results.ReadSingleAsync<bool>();
        var rows = (await results.ReadAsync<StaffWorkScheduleIntervalRow>()).AsList();

        if (!isAccessible)
        {
            return null;
        }

        return rows
            .Select(row => new StaffWorkScheduleIntervalData(
                row.DayOfWeek,
                row.IntervalNumber,
                TimeOnly.FromTimeSpan(row.OpensAt),
                TimeOnly.FromTimeSpan(row.ClosesAt)))
            .ToArray();
    }

    public async Task<bool> ReplaceAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        IReadOnlyList<StaffWorkScheduleIntervalData> intervals,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(intervals);

        var intervalTable = new DataTable();
        intervalTable.Columns.Add("DayOfWeek", typeof(byte));
        intervalTable.Columns.Add("IntervalNumber", typeof(byte));
        intervalTable.Columns.Add("OpensAt", typeof(TimeSpan));
        intervalTable.Columns.Add("ClosesAt", typeof(TimeSpan));

        foreach (var interval in intervals)
        {
            intervalTable.Rows.Add(
                interval.DayOfWeek,
                interval.IntervalNumber,
                interval.OpensAt.ToTimeSpan(),
                interval.ClosesAt.ToTimeSpan());
        }

        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId, DbType.Int64);
        parameters.Add("OrganizationId", organizationId, DbType.Int64);
        parameters.Add("StaffUserId", staffUserId, DbType.Int64);
        parameters.Add("LocationId", locationId, DbType.Int64);
        parameters.Add(
            "Intervals",
            intervalTable.AsTableValuedParameter("dbo.StaffWorkScheduleIntervalType"));

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_StaffWorkSchedule_Replace",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleAsync<bool>(command);
    }

    private sealed record StaffWorkScheduleIntervalRow(
        byte DayOfWeek,
        byte IntervalNumber,
        TimeSpan OpensAt,
        TimeSpan ClosesAt);
}
