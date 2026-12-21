namespace AppointmentHub.Application.Organizations.Appointments.Exceptions;

public sealed class AppointmentConflictException(Exception innerException)
    : Exception("The appointment slot is no longer available.", innerException);
