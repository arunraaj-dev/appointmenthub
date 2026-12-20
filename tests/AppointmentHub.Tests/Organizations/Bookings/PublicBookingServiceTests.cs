using System.Security.Cryptography;
using System.Text;
using AppointmentHub.Application.Organizations.Appointments.DTOs;
using AppointmentHub.Application.Organizations.Appointments.Exceptions;
using AppointmentHub.Application.Organizations.Appointments.Repositories;
using AppointmentHub.Application.Organizations.Bookings.DTOs;
using AppointmentHub.Application.Organizations.Bookings.Exceptions;
using AppointmentHub.Application.Organizations.Bookings.Repositories;
using AppointmentHub.Application.Organizations.Bookings.Services;
using AppointmentHub.Application.Organizations.Bookings.Validators;
using AppointmentHub.Application.Organizations.Staff.Availability.DTOs;
using AppointmentHub.Application.Organizations.Staff.Availability.Services;

namespace AppointmentHub.Tests.Organizations.Bookings;

public sealed class PublicBookingServiceTests
{
    [Fact]
    public async Task RequestVerificationAsync_WhenSlotIsAvailable_SendsCodeAndStoresOnlyItsHash()
    {
        var repository = new FakePublicBookingRepository
        {
            BookingContext = CreateBookingContext(),
            Verification = new GuestBookingVerification(
                Guid.NewGuid(),
                new DateTime(2026, 12, 19, 7, 0, 0, DateTimeKind.Utc))
        };
        var emailSender = new FakeGuestBookingEmailSender();
        var service = CreateService(repository, CreateAvailability(), emailSender);

        var response = await service.RequestVerificationAsync(
            "org-1",
            CreateValidRequest(),
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(repository.Verification?.VerificationId, response.VerificationId);
        Assert.Equal("customer@example.invalid", emailSender.Email);
        Assert.Matches("^[0-9]{8}$", emailSender.Code);
        Assert.NotNull(repository.StoredCodeSalt);
        Assert.NotNull(repository.StoredCodeHash);
        Assert.Equal(
            Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(emailSender.Code!),
                repository.StoredCodeSalt!,
                120_000,
                HashAlgorithmName.SHA256,
                32),
            repository.StoredCodeHash);
    }

    [Fact]
    public async Task RequestVerificationAsync_WhenSlotIsUnavailable_DoesNotCreateVerification()
    {
        var repository = new FakePublicBookingRepository
        {
            BookingContext = CreateBookingContext()
        };
        var service = CreateService(
            repository,
            CreateAvailability(new TimeOnly(10, 0)),
            new FakeGuestBookingEmailSender());

        await Assert.ThrowsAsync<AppointmentConflictException>(() =>
            service.RequestVerificationAsync(
                "org-1",
                CreateValidRequest(),
                CancellationToken.None));

        Assert.False(repository.WasVerificationCreated);
    }

    [Fact]
    public async Task ConfirmVerificationAsync_WhenCodeIsCorrect_ReturnsCreatedAppointment()
    {
        var repository = new FakePublicBookingRepository
        {
            VerificationSalt = new byte[16],
            Confirmation = new GuestBookingConfirmation(2, CreateAppointmentData())
        };
        var service = CreateService(
            repository,
            CreateAvailability(),
            new FakeGuestBookingEmailSender());

        var response = await service.ConfirmVerificationAsync(
            "org-1",
            Guid.NewGuid(),
            new ConfirmGuestBookingRequest { Code = "12345678" },
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(91, response.AppointmentId);
        Assert.Equal("Scheduled", response.Status);
        Assert.Equal("org-1", repository.ConfirmationPublicSlug);
        Assert.Equal(32, repository.ConfirmationCodeHash?.Length);
    }

    [Fact]
    public async Task ConfirmVerificationAsync_WhenCodeIsWrong_ThrowsCodeException()
    {
        var repository = new FakePublicBookingRepository
        {
            VerificationSalt = new byte[16],
            Confirmation = new GuestBookingConfirmation(1, null)
        };
        var service = CreateService(
            repository,
            CreateAvailability(),
            new FakeGuestBookingEmailSender());

        await Assert.ThrowsAsync<GuestBookingCodeException>(() =>
            service.ConfirmVerificationAsync(
                "org-1",
                Guid.NewGuid(),
                new ConfirmGuestBookingRequest { Code = "12345678" },
                CancellationToken.None));
    }

    private static PublicBookingService CreateService(
        FakePublicBookingRepository repository,
        FakeStaffAvailabilityService availability,
        FakeGuestBookingEmailSender emailSender) =>
        new(
            repository,
            availability,
            emailSender,
            new RequestGuestBookingVerificationRequestValidator(),
            new ConfirmGuestBookingRequestValidator());

    private static FakeStaffAvailabilityService CreateAvailability(
        TimeOnly? availableStart = null) =>
        new()
        {
            Availability = new AvailabilityResponse(
                44,
                34,
                12,
                "Haircut",
                "Asia/Kolkata",
                new DateOnly(2026, 12, 28),
                45,
                [new AvailabilitySlotResponse(
                    availableStart ?? new TimeOnly(9, 0),
                    (availableStart ?? new TimeOnly(9, 0)).AddMinutes(45))])
        };

    private static RequestGuestBookingVerificationRequest CreateValidRequest() =>
        new()
        {
            StaffUserId = 44,
            LocationId = 34,
            ServiceId = 12,
            Date = new DateOnly(2026, 12, 28),
            StartsAt = new TimeOnly(9, 0),
            CustomerName = "Example Customer",
            CustomerPhone = "+919000000000",
            CustomerEmail = "customer@example.invalid",
            Note = "Guest booking test"
        };

    private static PublicBookingContext CreateBookingContext() =>
        new(1, "Example Studio", "Haircut", 45, 800m, "Asia/Kolkata");

    private static AppointmentData CreateAppointmentData() =>
        new(
            91,
            44,
            34,
            12,
            "Haircut",
            "Asia/Kolkata",
            new DateTime(2026, 12, 28),
            new DateTime(2026, 12, 28, 9, 0, 0),
            new DateTime(2026, 12, 28, 9, 45, 0),
            new DateTime(2026, 12, 28, 3, 30, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 28, 4, 15, 0, DateTimeKind.Utc),
            45,
            800m,
            "Example Customer",
            "+919000000000",
            "customer@example.invalid",
            "Guest booking test",
            "Scheduled",
            new DateTime(2026, 12, 19, 5, 30, 0));

    private sealed class FakePublicBookingRepository : IPublicBookingRepository
    {
        public PublicBookingContext? BookingContext { get; init; }

        public GuestBookingVerification? Verification { get; init; }

        public byte[]? VerificationSalt { get; init; }

        public GuestBookingConfirmation Confirmation { get; init; } = new(0, null);

        public byte[]? StoredCodeSalt { get; private set; }

        public byte[]? StoredCodeHash { get; private set; }

        public byte[]? ConfirmationCodeHash { get; private set; }

        public string? ConfirmationPublicSlug { get; private set; }

        public bool WasVerificationCreated { get; private set; }

        public Task<PublicBookingSettingsData?> GetSettingsAsync(
            long userId,
            long organizationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<PublicBookingSettingsData?>(null);

        public Task<bool> SetEnabledAsync(
            long userId,
            long organizationId,
            bool isEnabled,
            CancellationToken cancellationToken) =>
            Task.FromResult(true);

        public Task<IReadOnlyList<PublicBookingOptionData>?> GetOptionsAsync(
            string publicSlug,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PublicBookingOptionData>?>([]);

        public Task<PublicBookingContext?> GetContextAsync(
            string publicSlug,
            long staffUserId,
            long locationId,
            long serviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult(BookingContext);

        public Task<GuestBookingVerification?> CreateVerificationAsync(
            string publicSlug,
            RequestGuestBookingVerificationRequest request,
            DateTime startsAtUtc,
            DateTime endsAtUtc,
            PublicBookingContext context,
            byte[] codeSalt,
            byte[] codeHash,
            string normalizedEmail,
            CancellationToken cancellationToken)
        {
            WasVerificationCreated = true;
            StoredCodeSalt = codeSalt;
            StoredCodeHash = codeHash;
            return Task.FromResult(Verification);
        }

        public Task<byte[]?> GetVerificationSaltAsync(
            Guid verificationId,
            CancellationToken cancellationToken) =>
            Task.FromResult(VerificationSalt);

        public Task<GuestBookingConfirmation> ConfirmVerificationAsync(
            string publicSlug,
            Guid verificationId,
            byte[] codeHash,
            CancellationToken cancellationToken)
        {
            ConfirmationPublicSlug = publicSlug;
            ConfirmationCodeHash = codeHash;
            return Task.FromResult(Confirmation);
        }
    }

    private sealed class FakeGuestBookingEmailSender : IGuestBookingEmailSender
    {
        public bool IsConfigured => true;

        public string? Email { get; private set; }

        public string? Code { get; private set; }

        public Task SendVerificationCodeAsync(
            string email,
            string customerName,
            string organizationName,
            string code,
            DateTimeOffset expiresAtUtc,
            CancellationToken cancellationToken)
        {
            Email = email;
            Code = code;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeStaffAvailabilityService : IStaffAvailabilityService
    {
        public AvailabilityResponse? Availability { get; init; }

        public Task<AvailabilityResponse?> GetAsync(
            long userId,
            long organizationId,
            long staffUserId,
            long locationId,
            long serviceId,
            DateOnly date,
            int slotIntervalMinutes,
            CancellationToken cancellationToken) =>
            Task.FromResult(Availability);

        public Task<AvailabilityResponse?> GetPublicAsync(
            string publicSlug,
            long staffUserId,
            long locationId,
            long serviceId,
            DateOnly date,
            int slotIntervalMinutes,
            CancellationToken cancellationToken) =>
            Task.FromResult(Availability);
    }
}
