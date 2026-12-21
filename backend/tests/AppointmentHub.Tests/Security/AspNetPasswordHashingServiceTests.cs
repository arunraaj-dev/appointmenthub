using AppointmentHub.Infrastructure.Security;

namespace AppointmentHub.Tests.Security;

public sealed class AspNetPasswordHashingServiceTests
{
    [Fact]
    public void VerifyPassword_WithOriginalPassword_ReturnsTrue()
    {
        var service = new AspNetPasswordHashingService();
        var passwordHash = service.HashPassword("correct-password");

        Assert.True(service.VerifyPassword(passwordHash, "correct-password"));
    }

    [Fact]
    public void VerifyPassword_WithDifferentPassword_ReturnsFalse()
    {
        var service = new AspNetPasswordHashingService();
        var passwordHash = service.HashPassword("correct-password");

        Assert.False(service.VerifyPassword(passwordHash, "wrong-password"));
    }
}
