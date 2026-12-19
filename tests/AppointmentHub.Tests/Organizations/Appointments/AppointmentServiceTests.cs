using AppointmentHub.Application.Organizations.Appointments.DTOs;
using AppointmentHub.Application.Organizations.Appointments.Repositories;
using AppointmentHub.Application.Organizations.Appointments.Services;
using AppointmentHub.Application.Organizations.Appointments.Validators;
using FluentValidation;

namespace AppointmentHub.Tests.Organizations.Appointments;

public sealed class AppointmentServiceTests
{
    [Fact]
    public async Task CreateAsync_WithValidRequest_ForwardsScopeAndRequest()
    {
        var repository = new FakeAppointmentRepository
        {
            CreateResult = CreateAppointmentData(),
            BookingContext = CreateBookingContext()
        };
        var service = CreateService(repository);
        var request = CreateValidRequest();

        var response = await service.CreateAsync(
            5,
            12,
            request,
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(91, response.AppointmentId);
        Assert.Equal(45, response.DurationMinutes);
        Assert.Equal(800m, response.Price);
        Assert.Equal("Scheduled", response.Status);
        Assert.Equal((5L, 12L), repository.RequestedScope);
        Assert.Same(request, repository.RequestedRequest);
        Assert.Equal(
            new DateTime(2026, 12, 28, 3, 30, 0, DateTimeKind.Utc),
            repository.RequestedStartsAtUtc);
        Assert.Equal(
            new DateTime(2026, 12, 28, 4, 15, 0, DateTimeKind.Utc),
            repository.RequestedEndsAtUtc);
    }

    [Fact]
    public async Task CreateAsync_WhenCustomerNameMissing_RejectsBeforeRepositoryCall()
    {
        var repository = new FakeAppointmentRepository();
        var service = CreateService(repository);
        var request = CreateValidRequest() with { CustomerName = string.Empty };

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(5, 12, request, CancellationToken.None));

        Assert.Contains(exception.Errors, error => error.PropertyName == "CustomerName");
        Assert.False(repository.WasCreateCalled);
    }

    [Fact]
    public async Task CreateAsync_WhenEmailIsMalformed_RejectsBeforeRepositoryCall()
    {
        var repository = new FakeAppointmentRepository();
        var service = CreateService(repository);
        var request = CreateValidRequest() with { CustomerEmail = "not-an-email" };

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(5, 12, request, CancellationToken.None));

        Assert.False(repository.WasCreateCalled);
    }

    [Fact]
    public async Task CreateAsync_WhenStartTimeHasSeconds_RejectsBeforeRepositoryCall()
    {
        var repository = new FakeAppointmentRepository();
        var service = CreateService(repository);
        var request = CreateValidRequest() with
        {
            StartsAt = new TimeOnly(9, 0, 1)
        };

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(5, 12, request, CancellationToken.None));

        Assert.Contains(exception.Errors, error => error.PropertyName == "StartsAt");
        Assert.False(repository.WasCreateCalled);
    }

    [Fact]
    public async Task GetAllAsync_MapsAppointmentRowsToResponses()
    {
        var repository = new FakeAppointmentRepository
        {
            ListResult = [CreateAppointmentData()],
            BookingContext = CreateBookingContext()
        };
        var service = CreateService(repository);

        var response = await service.GetAllAsync(
            5,
            12,
            new DateOnly(2026, 12, 1),
            new DateOnly(2026, 12, 31),
            44,
            34,
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Single(response);
        Assert.Equal(new DateOnly(2026, 12, 28), response[0].Date);
        Assert.Equal(new TimeOnly(9, 0), response[0].StartsAt);
        Assert.Equal(new TimeOnly(9, 45), response[0].EndsAt);
    }

    [Fact]
    public async Task CompleteAsync_ForwardsScopeAndAppointmentId()
    {
        var repository = new FakeAppointmentRepository { TransitionResult = true };
        var service = CreateService(repository);

        var completed = await service.CompleteAsync(5, 12, 91, CancellationToken.None);

        Assert.True(completed);
        Assert.Equal((5L, 12L, 91L), repository.RequestedTransition);
        Assert.Equal("Completed", repository.RequestedTargetStatus);
    }

    [Fact]
    public async Task MarkNoShowAsync_ForwardsScopeAndAppointmentId()
    {
        var repository = new FakeAppointmentRepository { TransitionResult = true };
        var service = CreateService(repository);

        var markedNoShow = await service.MarkNoShowAsync(5, 12, 91, CancellationToken.None);

        Assert.True(markedNoShow);
        Assert.Equal((5L, 12L, 91L), repository.RequestedTransition);
        Assert.Equal("NoShow", repository.RequestedTargetStatus);
    }

    private static AppointmentService CreateService(FakeAppointmentRepository repository) =>
        new(repository, new CreateAppointmentRequestValidator());

    private static CreateAppointmentRequest CreateValidRequest() =>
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
            Note = "Test booking"
        };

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
            "Test booking",
            "Scheduled",
            new DateTime(2026, 12, 19, 5, 30, 0));

    private static AppointmentBookingContext CreateBookingContext() =>
        new("Haircut", 45, 800m, "Asia/Kolkata");

    private sealed class FakeAppointmentRepository : IAppointmentRepository
    {
        public AppointmentData? CreateResult { get; init; }

        public IReadOnlyList<AppointmentData>? ListResult { get; init; }

        public AppointmentBookingContext? BookingContext { get; init; } = CreateBookingContext();

        public bool WasCreateCalled { get; private set; }

        public (long UserId, long OrganizationId) RequestedScope { get; private set; }

        public CreateAppointmentRequest? RequestedRequest { get; private set; }

        public DateTime RequestedStartsAtUtc { get; private set; }

        public DateTime RequestedEndsAtUtc { get; private set; }

        public bool TransitionResult { get; init; }

        public (long UserId, long OrganizationId, long AppointmentId) RequestedTransition { get; private set; }

        public string? RequestedTargetStatus { get; private set; }

        public Task<AppointmentBookingContext?> GetBookingContextAsync(
            long userId,
            long organizationId,
            long staffUserId,
            long locationId,
            long serviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult(BookingContext);

        public Task<IReadOnlyList<AppointmentData>?> GetAllAsync(
            long userId,
            long organizationId,
            DateOnly fromDate,
            DateOnly toDate,
            long? staffUserId,
            long? locationId,
            CancellationToken cancellationToken)
        {
            RequestedScope = (userId, organizationId);
            return Task.FromResult(ListResult);
        }

        public Task<AppointmentData?> GetAsync(
            long userId,
            long organizationId,
            long appointmentId,
            CancellationToken cancellationToken) =>
            Task.FromResult<AppointmentData?>(null);

        public Task<AppointmentData?> CreateAsync(
            long userId,
            long organizationId,
            CreateAppointmentRequest request,
            DateTime startsAtUtc,
            DateTime endsAtUtc,
            AppointmentBookingContext bookingContext,
            CancellationToken cancellationToken)
        {
            WasCreateCalled = true;
            RequestedScope = (userId, organizationId);
            RequestedRequest = request;
            RequestedStartsAtUtc = startsAtUtc;
            RequestedEndsAtUtc = endsAtUtc;
            return Task.FromResult(CreateResult);
        }

        public Task<bool> CancelAsync(
            long userId,
            long organizationId,
            long appointmentId,
            CancellationToken cancellationToken) =>
            TransitionAsync(userId, organizationId, appointmentId, "Cancelled");

        public Task<bool> CompleteAsync(
            long userId,
            long organizationId,
            long appointmentId,
            CancellationToken cancellationToken) =>
            TransitionAsync(userId, organizationId, appointmentId, "Completed");

        public Task<bool> MarkNoShowAsync(
            long userId,
            long organizationId,
            long appointmentId,
            CancellationToken cancellationToken) =>
            TransitionAsync(userId, organizationId, appointmentId, "NoShow");

        private Task<bool> TransitionAsync(
            long userId,
            long organizationId,
            long appointmentId,
            string targetStatus)
        {
            RequestedTransition = (userId, organizationId, appointmentId);
            RequestedTargetStatus = targetStatus;
            return Task.FromResult(TransitionResult);
        }
    }
}
