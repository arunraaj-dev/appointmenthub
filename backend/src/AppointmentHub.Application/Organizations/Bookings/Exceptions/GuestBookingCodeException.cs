namespace AppointmentHub.Application.Organizations.Bookings.Exceptions;

public sealed class GuestBookingCodeException()
    : Exception("The guest booking verification code is invalid.");

public sealed class GuestBookingEmailNotConfiguredException()
    : Exception("Guest booking email delivery is not configured.");
