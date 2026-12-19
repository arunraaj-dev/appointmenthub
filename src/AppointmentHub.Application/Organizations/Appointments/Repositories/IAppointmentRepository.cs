using AppointmentHub.Application.Organizations.Appointments.DTOs;

namespace AppointmentHub.Application.Organizations.Appointments.Repositories;

public interface IAppointmentRepository
{
    Task<AppointmentBookingContext?> GetBookingContextAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        long serviceId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AppointmentData>?> GetAllAsync(
        long userId,
        long organizationId,
        DateOnly fromDate,
        DateOnly toDate,
        long? staffUserId,
        long? locationId,
        CancellationToken cancellationToken);

    Task<AppointmentData?> GetAsync(
        long userId,
        long organizationId,
        long appointmentId,
        CancellationToken cancellationToken);

    Task<AppointmentData?> CreateAsync(
        long userId,
        long organizationId,
        CreateAppointmentRequest request,
        DateTime startsAtUtc,
        DateTime endsAtUtc,
        AppointmentBookingContext bookingContext,
        CancellationToken cancellationToken);

    Task<bool> CancelAsync(
        long userId,
        long organizationId,
        long appointmentId,
        CancellationToken cancellationToken);

    Task<bool> CompleteAsync(
        long userId,
        long organizationId,
        long appointmentId,
        CancellationToken cancellationToken);

    Task<bool> MarkNoShowAsync(
        long userId,
        long organizationId,
        long appointmentId,
        CancellationToken cancellationToken);
}
