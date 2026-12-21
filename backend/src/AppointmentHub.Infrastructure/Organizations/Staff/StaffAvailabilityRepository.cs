using System.Data;
using AppointmentHub.Application.Organizations.Appointments.Services;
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

        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId, DbType.Int64);
        parameters.Add("OrganizationId", organizationId, DbType.Int64);
        parameters.Add("StaffUserId", staffUserId, DbType.Int64);
        parameters.Add("LocationId", locationId, DbType.Int64);
        parameters.Add("ServiceId", serviceId, DbType.Int64);
        parameters.Add("Date", date.ToDateTime(TimeOnly.MinValue), DbType.Date);

        var command = new CommandDefinition(
            "dbo.usp_StaffAvailability_Get",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        ContextRow context;
        AvailabilityIntervalData[] locationHours;
        AvailabilityIntervalData[] staffSchedule;
        UnavailableIntervalData[] unavailableIntervals;
        using (var results = await connection.QueryMultipleAsync(command))
        {
            context = await results.ReadSingleAsync<ContextRow>();

            if (!context.IsAccessible)
            {
                return null;
            }

            locationHours = (await results.ReadAsync<IntervalRow>())
                .Select(row => new AvailabilityIntervalData(
                    row.DayOfWeek,
                    TimeOnly.FromTimeSpan(row.OpensAt),
                    TimeOnly.FromTimeSpan(row.ClosesAt)))
                .ToArray();
            staffSchedule = (await results.ReadAsync<IntervalRow>())
                .Select(row => new AvailabilityIntervalData(
                    row.DayOfWeek,
                    TimeOnly.FromTimeSpan(row.OpensAt),
                    TimeOnly.FromTimeSpan(row.ClosesAt)))
                .ToArray();
            unavailableIntervals = (await results.ReadAsync<TimeOffRow>())
                .Select(row => new UnavailableIntervalData(
                    row.StartTime is TimeSpan startTime
                        ? TimeOnly.FromTimeSpan(startTime)
                        : null,
                    row.EndTime is TimeSpan endTime
                        ? TimeOnly.FromTimeSpan(endTime)
                        : null))
                .ToArray();
        }

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(context.LocationTimeZoneId);
        var fromUtc = AppointmentTimeConverter.GetUtcDayBoundary(date, timeZone);
        var toUtc = AppointmentTimeConverter.GetUtcDayBoundary(date.AddDays(1), timeZone);
        var bookedParameters = new DynamicParameters();
        bookedParameters.Add("UserId", userId, DbType.Int64);
        bookedParameters.Add("OrganizationId", organizationId, DbType.Int64);
        bookedParameters.Add("StaffUserId", staffUserId, DbType.Int64);
        bookedParameters.Add("LocationId", locationId, DbType.Int64);
        bookedParameters.Add("FromUtc", fromUtc, DbType.DateTime2);
        bookedParameters.Add("ToUtc", toUtc, DbType.DateTime2);
        var bookedCommand = new CommandDefinition(
            "dbo.usp_StaffAvailability_GetAppointments",
            bookedParameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);
        var bookedAppointments = (await connection.QueryAsync<BookedAppointmentRow>(bookedCommand))
            .Select(row => new BookedAppointmentData(row.StartsAtUtc, row.EndsAtUtc))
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
            unavailableIntervals,
            bookedAppointments);
    }

    public async Task<StaffAvailabilityData?> GetPublicAsync(
        string publicSlug,
        long staffUserId,
        long locationId,
        long serviceId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var parameters = new DynamicParameters();
        parameters.Add("PublicSlug", publicSlug, DbType.String, size: 32);
        parameters.Add("StaffUserId", staffUserId, DbType.Int64);
        parameters.Add("LocationId", locationId, DbType.Int64);
        parameters.Add("ServiceId", serviceId, DbType.Int64);
        parameters.Add("Date", date.ToDateTime(TimeOnly.MinValue), DbType.Date);

        var command = new CommandDefinition(
            "dbo.usp_PublicBooking_GetAvailability",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        ContextRow context;
        AvailabilityIntervalData[] locationHours;
        AvailabilityIntervalData[] staffSchedule;
        UnavailableIntervalData[] unavailableIntervals;
        using (var results = await connection.QueryMultipleAsync(command))
        {
            context = await results.ReadSingleAsync<ContextRow>();

            if (!context.IsAccessible)
            {
                return null;
            }

            locationHours = (await results.ReadAsync<IntervalRow>())
                .Select(row => new AvailabilityIntervalData(
                    row.DayOfWeek,
                    TimeOnly.FromTimeSpan(row.OpensAt),
                    TimeOnly.FromTimeSpan(row.ClosesAt)))
                .ToArray();
            staffSchedule = (await results.ReadAsync<IntervalRow>())
                .Select(row => new AvailabilityIntervalData(
                    row.DayOfWeek,
                    TimeOnly.FromTimeSpan(row.OpensAt),
                    TimeOnly.FromTimeSpan(row.ClosesAt)))
                .ToArray();
            unavailableIntervals = (await results.ReadAsync<TimeOffRow>())
                .Select(row => new UnavailableIntervalData(
                    row.StartTime is TimeSpan startTime
                        ? TimeOnly.FromTimeSpan(startTime)
                        : null,
                    row.EndTime is TimeSpan endTime
                        ? TimeOnly.FromTimeSpan(endTime)
                        : null))
                .ToArray();
        }

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(context.LocationTimeZoneId);
        var fromUtc = AppointmentTimeConverter.GetUtcDayBoundary(date, timeZone);
        var toUtc = AppointmentTimeConverter.GetUtcDayBoundary(date.AddDays(1), timeZone);
        var bookedParameters = new DynamicParameters();
        bookedParameters.Add("PublicSlug", publicSlug, DbType.String, size: 32);
        bookedParameters.Add("StaffUserId", staffUserId, DbType.Int64);
        bookedParameters.Add("LocationId", locationId, DbType.Int64);
        bookedParameters.Add("FromUtc", fromUtc, DbType.DateTime2);
        bookedParameters.Add("ToUtc", toUtc, DbType.DateTime2);
        var bookedCommand = new CommandDefinition(
            "dbo.usp_PublicBooking_GetAppointments",
            bookedParameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);
        var bookedAppointments = (await connection.QueryAsync<BookedAppointmentRow>(bookedCommand))
            .Select(row => new BookedAppointmentData(row.StartsAtUtc, row.EndsAtUtc))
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
            unavailableIntervals,
            bookedAppointments);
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

    private sealed record BookedAppointmentRow(
        DateTime StartsAtUtc,
        DateTime EndsAtUtc);
}
