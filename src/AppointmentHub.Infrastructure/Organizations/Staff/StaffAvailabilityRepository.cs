using System.Data;
using AppointmentHub.Application.Organizations.Staff.Availability.Repositories;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AppointmentHub.Infrastructure.Organizations.Staff;

public sealed class StaffAvailabilityRepository(string connectionString)
    : IStaffAvailabilityRepository
{
    public async Task<StaffAvailabilityData?> GetAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        long serviceId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_StaffAvailability_Get",
            new
            {
                UserId = userId,
                OrganizationId = organizationId,
                StaffUserId = staffUserId,
                LocationId = locationId,
                ServiceId = serviceId,
                Date = date.ToDateTime(TimeOnly.MinValue)
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        using var results = await connection.QueryMultipleAsync(command);
        var context = await results.ReadSingleAsync<ContextRow>();

        if (!context.IsAccessible)
        {
            return null;
        }

        var locationHours = (await results.ReadAsync<IntervalRow>())
            .Select(row => new AvailabilityIntervalData(
                row.DayOfWeek,
                TimeOnly.FromTimeSpan(row.OpensAt),
                TimeOnly.FromTimeSpan(row.ClosesAt)))
            .ToArray();
        var staffSchedule = (await results.ReadAsync<IntervalRow>())
            .Select(row => new AvailabilityIntervalData(
                row.DayOfWeek,
                TimeOnly.FromTimeSpan(row.OpensAt),
                TimeOnly.FromTimeSpan(row.ClosesAt)))
            .ToArray();
        var timeOff = (await results.ReadAsync<TimeOffRow>())
            .Select(row => new StaffTimeOffIntervalData(
                row.StartTime is TimeSpan startTime
                    ? TimeOnly.FromTimeSpan(startTime)
                    : null,
                row.EndTime is TimeSpan endTime
                    ? TimeOnly.FromTimeSpan(endTime)
                    : null))
            .ToArray();

        return new StaffAvailabilityData(
            staffUserId,
            locationId,
            serviceId,
            context.ServiceName,
            context.LocationTimeZoneId,
            context.DurationMinutes,
            locationHours,
            staffSchedule,
            timeOff);
    }

    private sealed record ContextRow(
        bool IsAccessible,
        string ServiceName,
        int DurationMinutes,
        string LocationTimeZoneId);

    private sealed record IntervalRow(
        byte DayOfWeek,
        TimeSpan OpensAt,
        TimeSpan ClosesAt);

    private sealed record TimeOffRow(
        TimeSpan? StartTime,
        TimeSpan? EndTime);
}
