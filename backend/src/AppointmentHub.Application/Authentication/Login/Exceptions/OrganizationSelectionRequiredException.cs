namespace AppointmentHub.Application.Authentication.Login.Exceptions;

public sealed class OrganizationSelectionRequiredException()
    : Exception("OrganizationId is required when the account belongs to multiple organizations.");
