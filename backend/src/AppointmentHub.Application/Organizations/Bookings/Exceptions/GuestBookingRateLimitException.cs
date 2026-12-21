namespace AppointmentHub.Application.Organizations.Bookings.Exceptions;

public sealed class GuestBookingRateLimitException()
    : Exception("Too many guest booking verification requests were made.");
