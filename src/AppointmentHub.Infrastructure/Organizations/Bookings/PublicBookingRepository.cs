using System.Data;
using AppointmentHub.Application.Organizations.Appointments.Exceptions;
using AppointmentHub.Application.Organizations.Appointments.Repositories;
using AppointmentHub.Application.Organizations.Bookings.Exceptions;
using AppointmentHub.Application.Organizations.Bookings.DTOs;
using AppointmentHub.Application.Organizations.Bookings.Repositories;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AppointmentHub.Infrastructure.Organizations.Bookings;

public sealed class PublicBookingRepository(string connectionString)
    : IPublicBookingRepository
{
    public async Task<PublicBookingSettingsData?> GetSettingsAsync(
        long userId,
        long organizationId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_PublicBooking_GetSettings",
            new { UserId = userId, OrganizationId = organizationId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<PublicBookingSettingsData>(command);
    }

    public async Task<bool> SetEnabledAsync(
        long userId,
        long organizationId,
        bool isEnabled,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_PublicBooking_SetEnabled",
            new { UserId = userId, OrganizationId = organizationId, IsEnabled = isEnabled },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleAsync<bool>(command);
    }

    public async Task<IReadOnlyList<PublicBookingOptionData>?> GetOptionsAsync(
        string publicSlug,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_PublicBooking_GetOptions",
            new { PublicSlug = publicSlug },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);
        var rows = (await connection.QueryAsync<PublicBookingOptionData>(command)).AsList();

        return rows.Count == 0 ? null : rows;
    }

    public async Task<PublicBookingContext?> GetContextAsync(
        string publicSlug,
        long staffUserId,
        long locationId,
        long serviceId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_PublicBooking_GetContext",
            new
            {
                PublicSlug = publicSlug,
                StaffUserId = staffUserId,
                LocationId = locationId,
                ServiceId = serviceId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<PublicBookingContext>(command);
    }

    public async Task<GuestBookingVerification?> CreateVerificationAsync(
        string publicSlug,
        RequestGuestBookingVerificationRequest request,
        DateTime startsAtUtc,
        DateTime endsAtUtc,
        PublicBookingContext context,
        byte[] codeSalt,
        byte[] codeHash,
        string normalizedEmail,
        CancellationToken cancellationToken)
    {
        var parameters = new DynamicParameters();
        parameters.Add("PublicSlug", publicSlug, DbType.String, size: 32);
        parameters.Add("StaffUserId", request.StaffUserId, DbType.Int64);
        parameters.Add("LocationId", request.LocationId, DbType.Int64);
        parameters.Add("ServiceId", request.ServiceId, DbType.Int64);
        parameters.Add("AppointmentDate", request.Date.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("StartsAt", request.StartsAt.ToTimeSpan(), DbType.Time);
        parameters.Add("StartsAtUtc", startsAtUtc, DbType.DateTime2);
        parameters.Add("EndsAtUtc", endsAtUtc, DbType.DateTime2);
        parameters.Add("ExpectedDurationMinutes", context.DurationMinutes, DbType.Int16);
        parameters.Add("ExpectedPrice", context.Price, DbType.Decimal);
        parameters.Add(
            "ExpectedLocationTimeZoneId",
            context.LocationTimeZoneId,
            DbType.String,
            size: 100);
        parameters.Add("CustomerName", request.CustomerName, DbType.String, size: 120);
        parameters.Add("CustomerPhone", request.CustomerPhone, DbType.String, size: 32);
        parameters.Add("CustomerEmail", request.CustomerEmail, DbType.String, size: 254);
        parameters.Add("NormalizedEmail", normalizedEmail, DbType.String, size: 254);
        parameters.Add("Note", request.Note, DbType.String, size: 500);
        parameters.Add("CodeSalt", codeSalt, DbType.Binary, size: 16);
        parameters.Add("CodeHash", codeHash, DbType.Binary, size: 32);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_PublicBooking_CreateVerification",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<VerificationResultRow>(command);

        return row?.OutcomeCode switch
        {
            1 => throw new GuestBookingRateLimitException(),
            2 when row.VerificationId is Guid verificationId &&
                   row.ExpiresAtUtc is DateTime expiresAtUtc =>
                new GuestBookingVerification(verificationId, expiresAtUtc),
            _ => null
        };
    }

    public async Task<byte[]?> GetVerificationSaltAsync(
        Guid verificationId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_PublicBooking_GetVerificationSalt",
            new { VerificationId = verificationId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<byte[]>(command);
    }

    public async Task<GuestBookingConfirmation> ConfirmVerificationAsync(
        string publicSlug,
        Guid verificationId,
        byte[] codeHash,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(
            "dbo.usp_PublicBooking_ConfirmVerification",
            new { PublicSlug = publicSlug, VerificationId = verificationId, CodeHash = codeHash },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken);

        try
        {
            using var results = await connection.QueryMultipleAsync(command);
            var outcomeCode = await results.ReadSingleAsync<byte>();
            var appointment = outcomeCode == 2
                ? ToData(await results.ReadSingleAsync<AppointmentRow>())
                : null;

            return new GuestBookingConfirmation(outcomeCode, appointment);
        }
        catch (SqlException exception) when (exception.Number == 51180)
        {
            throw new AppointmentConflictException(exception);
        }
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

    private sealed record VerificationResultRow(
        byte OutcomeCode,
        Guid? VerificationId,
        DateTime? ExpiresAtUtc);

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
