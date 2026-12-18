namespace AppointmentHub.Application.Authentication.Login.Exceptions;

public sealed class InvalidLoginCredentialsException()
    : Exception("The email or password is incorrect.");
