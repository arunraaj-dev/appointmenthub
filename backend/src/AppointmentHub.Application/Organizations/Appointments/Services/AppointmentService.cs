using AppointmentHub.Application.Organizations.Appointments.DTOs;
using AppointmentHub.Application.Organizations.Appointments.Exceptions;
using AppointmentHub.Application.Organizations.Appointments.Repositories;
using AppointmentHub.Application.Organizations.Appointments.Validators;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Appointments.Services;

public sealed class AppointmentService(
    IAppointmentRepository repository,
    IValidator<CreateAppointmentRequest> validator)
    : IAppointmentService
{
    public async Task<IReadOnlyList<AppointmentResponse>?> GetAllAsync(
        long userId,
        long organizationId,
        DateOnly fromDate,
        DateOnly toDate,
        long? staffUserId,
        long? locationId,
        CancellationToken cancellationToken)
    {
        var appointments = await repository.GetAllAsync(
            userId,
            organizationId,
            fromDate,
            toDate,
            staffUserId,
            locationId,
            cancellationToken);

        return appointments?.Select(ToResponse).ToArray();
    }

    public async Task<AppointmentResponse?> GetAsync(
        long userId,
        long organizationId,
        long appointmentId,
        CancellationToken cancellationToken)
    {
        var appointment = await repository.GetAsync(
            userId,
            organizationId,
            appointmentId,
            cancellationToken);

        return appointment is null ? null : ToResponse(appointment);
    }

    public async Task<AppointmentResponse?> CreateAsync(
        long userId,
        long organizationId,
        CreateAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var bookingContext = await repository.GetBookingContextAsync(
            userId,
            organizationId,
            request.StaffUserId,
            request.LocationId,
            request.ServiceId,
            cancellationToken);

        if (bookingContext is null)
        {
            return null;
        }

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(bookingContext.LocationTimeZoneId);
        var endTime = request.StartsAt.AddMinutes(bookingContext.DurationMinutes);

        if (endTime < request.StartsAt ||
            !AppointmentTimeConverter.TryConvertToUtc(
                request.Date,
                request.StartsAt,
                timeZone,
                out var startsAtUtc) ||
            !AppointmentTimeConverter.TryConvertToUtc(
                request.Date,
                endTime,
                timeZone,
                out var endsAtUtc) ||
            endsAtUtc - startsAtUtc != TimeSpan.FromMinutes(bookingContext.DurationMinutes))
        {
            throw new AppointmentConflictException(
                new ArgumentException("The selected local time is invalid or ambiguous."));
        }

        var appointment = await repository.CreateAsync(
            userId,
            organizationId,
            request,
            startsAtUtc,
            endsAtUtc,
            bookingContext,
            cancellationToken);

        return appointment is null ? null : ToResponse(appointment);
    }

    public Task<bool> CancelAsync(
        long userId,
        long organizationId,
        long appointmentId,
        CancellationToken cancellationToken) =>
        repository.CancelAsync(userId, organizationId, appointmentId, cancellationToken);

    public Task<bool> CompleteAsync(
        long userId,
        long organizationId,
        long appointmentId,
        CancellationToken cancellationToken) =>
        repository.CompleteAsync(userId, organizationId, appointmentId, cancellationToken);

    public Task<bool> MarkNoShowAsync(
        long userId,
        long organizationId,
        long appointmentId,
        CancellationToken cancellationToken) =>
        repository.MarkNoShowAsync(userId, organizationId, appointmentId, cancellationToken);

    private static AppointmentResponse ToResponse(AppointmentData appointment) =>
        new(
            appointment.AppointmentId,
            appointment.StaffUserId,
            appointment.LocationId,
            appointment.ServiceId,
            appointment.ServiceName,
            appointment.LocationTimeZoneId,
            DateOnly.FromDateTime(appointment.AppointmentDate),
            TimeOnly.FromDateTime(appointment.StartsAtLocal),
            TimeOnly.FromDateTime(appointment.EndsAtLocal),
            new DateTimeOffset(DateTime.SpecifyKind(appointment.StartsAtUtc, DateTimeKind.Utc)),
            new DateTimeOffset(DateTime.SpecifyKind(appointment.EndsAtUtc, DateTimeKind.Utc)),
            appointment.DurationMinutes,
            appointment.Price,
            appointment.CustomerName,
            appointment.CustomerPhone,
            appointment.CustomerEmail,
            appointment.Note,
            appointment.StatusCode,
            new DateTimeOffset(DateTime.SpecifyKind(appointment.CreatedAtUtc, DateTimeKind.Utc)));
}
