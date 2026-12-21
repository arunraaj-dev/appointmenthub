namespace AppointmentHub.Application.Authentication.Login.Security;

public sealed record IssuedAccessToken(string Value, DateTimeOffset ExpiresAtUtc);
