using AppointmentHub.Application.Organizations.Appointments.DTOs;

namespace AppointmentHub.Application.Organizations.Appointments.Services;

public interface IAppointmentService
{
    Task<IReadOnlyList<AppointmentResponse>?> GetAllAsync(
        long userId,
        long organizationId,
        DateOnly fromDate,
        DateOnly toDate,
        long? staffUserId,
        long? locationId,
        CancellationToken cancellationToken);

    Task<AppointmentResponse?> GetAsync(
        long userId,
        long organizationId,
        long appointmentId,
        CancellationToken cancellationToken);

    Task<AppointmentResponse?> CreateAsync(
        long userId,
        long organizationId,
        CreateAppointmentRequest request,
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
