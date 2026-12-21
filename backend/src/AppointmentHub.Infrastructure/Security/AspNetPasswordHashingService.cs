using AppointmentHub.Application.Security;
using Microsoft.AspNetCore.Identity;

namespace AppointmentHub.Infrastructure.Security;

public sealed class AspNetPasswordHashingService : IPasswordHashingService
{
    private static readonly object UserContext = new();
    private readonly PasswordHasher<object> _passwordHasher = new();

    public string HashPassword(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        return _passwordHasher.HashPassword(UserContext, password);
    }

    public bool VerifyPassword(string passwordHash, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        var result = _passwordHasher.VerifyHashedPassword(
            UserContext,
            passwordHash,
            password);

        return result is PasswordVerificationResult.Success
            or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
