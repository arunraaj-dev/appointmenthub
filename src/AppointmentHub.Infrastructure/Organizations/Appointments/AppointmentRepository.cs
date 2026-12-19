using System.Data;
using AppointmentHub.Application.Organizations.Appointments.DTOs;
using AppointmentHub.Application.Organizations.Appointments.Exceptions;
using AppointmentHub.Application.Organizations.Appointments.Repositories;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AppointmentHub.Infrastructure.Organizations.Appointments;

public sealed class AppointmentRepository(string connectionString)
    : IAppointmentRepository
{
    public async Task<AppointmentBookingContext?> GetBookingContextAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        long serviceId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_Appointment_GetBookingContext",
            new
            {
                UserId = userId,
                OrganizationId = organizationId,
                StaffUserId = staffUserId,
                LocationId = locationId,
                ServiceId = serviceId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<AppointmentBookingContext>(command);
    }

    public async Task<IReadOnlyList<AppointmentData>?> GetAllAsync(
        long userId,
        long organizationId,
        DateOnly fromDate,
        DateOnly toDate,
        long? staffUserId,
        long? locationId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId, DbType.Int64);
        parameters.Add("OrganizationId", organizationId, DbType.Int64);
        parameters.Add("AppointmentId", (long?)null, DbType.Int64);
        parameters.Add("FromDate", fromDate.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("ToDate", toDate.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("StaffUserId", staffUserId, DbType.Int64);
        parameters.Add("LocationId", locationId, DbType.Int64);

        var command = new CommandDefinition(
            "dbo.usp_Appointment_Get",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        using var results = await connection.QueryMultipleAsync(command);
        var isAuthorized = await results.ReadSingleAsync<bool>();
        var rows = (await results.ReadAsync<AppointmentRow>()).AsList();

        return isAuthorized ? rows.Select(ToData).ToArray() : null;
    }

    public async Task<AppointmentData?> GetAsync(
        long userId,
        long organizationId,
        long appointmentId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId, DbType.Int64);
        parameters.Add("OrganizationId", organizationId, DbType.Int64);
        parameters.Add("AppointmentId", (long?)appointmentId, DbType.Int64);
        parameters.Add("FromDate", dbType: DbType.Date);
        parameters.Add("ToDate", dbType: DbType.Date);
        parameters.Add("StaffUserId", dbType: DbType.Int64);
        parameters.Add("LocationId", dbType: DbType.Int64);

        var command = new CommandDefinition(
            "dbo.usp_Appointment_Get",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        using var results = await connection.QueryMultipleAsync(command);
        var isAuthorized = await results.ReadSingleAsync<bool>();
        var row = await results.ReadSingleOrDefaultAsync<AppointmentRow>();

        return isAuthorized && row is not null ? ToData(row) : null;
    }

    public async Task<AppointmentData?> CreateAsync(
        long userId,
        long organizationId,
        CreateAppointmentRequest request,
        DateTime startsAtUtc,
        DateTime endsAtUtc,
        AppointmentBookingContext bookingContext,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(bookingContext);

        var parameters = new DynamicParameters();
        parameters.Add("UserId", userId, DbType.Int64);
        parameters.Add("OrganizationId", organizationId, DbType.Int64);
        parameters.Add("StaffUserId", request.StaffUserId, DbType.Int64);
        parameters.Add("LocationId", request.LocationId, DbType.Int64);
        parameters.Add("ServiceId", request.ServiceId, DbType.Int64);
        parameters.Add("AppointmentDate", request.Date.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("StartsAt", request.StartsAt.ToTimeSpan(), DbType.Time);
        parameters.Add("StartsAtUtc", startsAtUtc, DbType.DateTime2);
        parameters.Add("EndsAtUtc", endsAtUtc, DbType.DateTime2);
        parameters.Add("ExpectedDurationMinutes", bookingContext.DurationMinutes, DbType.Int16);
        parameters.Add(
            "ExpectedLocationTimeZoneId",
            bookingContext.LocationTimeZoneId,
            DbType.String,
            size: 100);
        parameters.Add("CustomerName", request.CustomerName, DbType.String, size: 120);
        parameters.Add("CustomerPhone", request.CustomerPhone, DbType.String, size: 32);
        parameters.Add("CustomerEmail", request.CustomerEmail, DbType.String, size: 254);
        parameters.Add("Note", request.Note, DbType.String, size: 500);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_Appointment_Create",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        try
        {
            var row = await connection.QuerySingleOrDefaultAsync<AppointmentRow>(command);
            return row is null ? null : ToData(row);
        }
        catch (SqlException exception) when (exception.Number == 51180)
        {
            throw new AppointmentConflictException(exception);
        }
    }

    public Task<bool> CancelAsync(
        long userId,
        long organizationId,
        long appointmentId,
        CancellationToken cancellationToken) =>
        TransitionStatusAsync(
            userId,
            organizationId,
            appointmentId,
            "Cancelled",
            cancellationToken);

    public Task<bool> CompleteAsync(
        long userId,
        long organizationId,
        long appointmentId,
        CancellationToken cancellationToken) =>
        TransitionStatusAsync(
            userId,
            organizationId,
            appointmentId,
            "Completed",
            cancellationToken);

    public Task<bool> MarkNoShowAsync(
        long userId,
        long organizationId,
        long appointmentId,
        CancellationToken cancellationToken) =>
        TransitionStatusAsync(
            userId,
            organizationId,
            appointmentId,
            "NoShow",
            cancellationToken);

    private async Task<bool> TransitionStatusAsync(
        long userId,
        long organizationId,
        long appointmentId,
        string targetStatusCode,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_Appointment_TransitionStatus",
            new
            {
                UserId = userId,
                OrganizationId = organizationId,
                AppointmentId = appointmentId,
                TargetStatusCode = targetStatusCode
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        var result = await connection.QuerySingleAsync<byte>(command);
        return result switch
        {
            0 => false,
            1 => true,
            2 => throw new AppointmentStatusConflictException(),
            _ => throw new InvalidOperationException(
                $"Unexpected appointment transition result: {result}.")
        };
    }

    private static AppointmentData ToData(AppointmentRow row) =>
        new(
            row.AppointmentId,
            row.StaffUserId,
            row.LocationId,
            row.ServiceId,
            row.ServiceName,
            row.LocationTimeZoneId,
            row.AppointmentDate,
            row.StartsAtLocal,
            row.EndsAtLocal,
            row.StartsAtUtc,
            row.EndsAtUtc,
            row.DurationMinutes,
            row.Price,
            row.CustomerName,
            row.CustomerPhone,
            row.CustomerEmail,
            row.Note,
            row.StatusCode,
            row.CreatedAtUtc);

    private sealed record AppointmentRow(
        long AppointmentId,
        long StaffUserId,
        long LocationId,
        long ServiceId,
        string ServiceName,
        string LocationTimeZoneId,
        DateTime AppointmentDate,
        DateTime StartsAtLocal,
        DateTime EndsAtLocal,
        DateTime StartsAtUtc,
        DateTime EndsAtUtc,
        short DurationMinutes,
        decimal Price,
        string CustomerName,
        string CustomerPhone,
        string? CustomerEmail,
        string? Note,
        string StatusCode,
        DateTime CreatedAtUtc);
}
