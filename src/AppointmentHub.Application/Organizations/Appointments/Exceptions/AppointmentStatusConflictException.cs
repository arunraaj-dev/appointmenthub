namespace AppointmentHub.Application.Organizations.Appointments.Exceptions;

public sealed class AppointmentStatusConflictException()
    : Exception("Only scheduled appointments can change status.");
