namespace AppointmentHub.Application.Organizations.Staff.TimeOff.Exceptions;

public sealed class StaffTimeOffConflictException(Exception innerException)
    : Exception("The time-off entry overlaps an existing active entry.", innerException);
