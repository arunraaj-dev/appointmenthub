namespace AppointmentHub.Application.Organizations.Registration.Exceptions;

public sealed class EmailAlreadyRegisteredException(Exception innerException)
    : Exception("An account with this email already exists.", innerException);
