namespace AppointmentHub.Application.Security;

public interface IPasswordHashingService
{
    string HashPassword(string password);

    bool VerifyPassword(string passwordHash, string password);
}
