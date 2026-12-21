using AppointmentHub.Application.Organizations.Staff.TimeOff.DTOs;
using AppointmentHub.Application.Organizations.Staff.TimeOff.Repositories;
using AppointmentHub.Application.Organizations.Staff.TimeOff.Services;
using AppointmentHub.Application.Organizations.Staff.TimeOff.Validators;
using FluentValidation;

namespace AppointmentHub.Tests.Organizations.Staff.TimeOff;

public sealed class StaffTimeOffServiceTests
{
    [Fact]
    public async Task CreateAsync_WhenOnlyOneTimeIsProvided_RejectsWithEndTimeError()
    {
        var repository = new FakeStaffTimeOffRepository();
        var service = CreateService(repository);

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(
                5,
                12,
                44,
                34,
                CreateValidRequest() with { EndTime = null },
                CancellationToken.None));

        Assert.Contains(exception.Errors, error => error.PropertyName == "EndTime");
        Assert.False(repository.WasCreateCalled);
    }

    [Fact]
    public async Task CreateAsync_WhenPartialDaySpansMultipleDates_RejectsBeforeRepositoryCall()
    {
        var repository = new FakeStaffTimeOffRepository();
        var service = CreateService(repository);
        var request = CreateValidRequest() with
        {
            EndDate = new DateOnly(2026, 12, 29)
        };

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(5, 12, 44, 34, request, CancellationToken.None));

        Assert.Contains(exception.Errors, error => error.PropertyName == "EndTime");
        Assert.False(repository.WasCreateCalled);
    }

    [Fact]
    public async Task CreateAsync_WithValidPartialDay_ForwardsRequestAndScope()
    {
        var response = new StaffTimeOffResponse(
            91,
            44,
            34,
            "Asia/Kolkata",
            new DateOnly(2026, 12, 28),
            new DateOnly(2026, 12, 28),
            new TimeOnly(13, 0),
            new TimeOnly(15, 0),
            "Personal",
            null,
            true,
            DateTimeOffset.UtcNow);
        var repository = new FakeStaffTimeOffRepository { CreateResult = response };
        var service = CreateService(repository);
        var request = CreateValidRequest();

        var result = await service.CreateAsync(
            5,
            12,
            44,
            34,
            request,
            CancellationToken.None);

        Assert.Same(response, result);
        Assert.True(repository.WasCreateCalled);
        Assert.Equal((5L, 12L, 44L, 34L), repository.RequestedScope);
        Assert.Same(request, repository.RequestedRequest);
    }

    [Fact]
    public async Task CreateAsync_WhenEndDatePrecedesStartDate_RejectsBeforeRepositoryCall()
    {
        var repository = new FakeStaffTimeOffRepository();
        var service = CreateService(repository);
        var request = CreateValidRequest() with
        {
            StartTime = null,
            EndTime = null,
            EndDate = new DateOnly(2026, 12, 27)
        };

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(5, 12, 44, 34, request, CancellationToken.None));

        Assert.Contains(exception.Errors, error => error.PropertyName == "EndDate");
        Assert.False(repository.WasCreateCalled);
    }

    private static StaffTimeOffService CreateService(
        FakeStaffTimeOffRepository repository) =>
        new(repository, new CreateStaffTimeOffRequestValidator());

    private static CreateStaffTimeOffRequest CreateValidRequest() =>
        new()
        {
            StartDate = new DateOnly(2026, 12, 28),
            EndDate = new DateOnly(2026, 12, 28),
            StartTime = new TimeOnly(13, 0),
            EndTime = new TimeOnly(15, 0),
            ReasonCode = "Personal"
        };

    private sealed class FakeStaffTimeOffRepository : IStaffTimeOffRepository
    {
        public StaffTimeOffResponse? CreateResult { get; init; }

        public bool WasCreateCalled { get; private set; }

        public (long UserId, long OrganizationId, long StaffUserId, long LocationId)
            RequestedScope { get; private set; }

        public CreateStaffTimeOffRequest? RequestedRequest { get; private set; }

        public Task<IReadOnlyList<StaffTimeOffResponse>?> GetAllAsync(
            long userId,
            long organizationId,
            long staffUserId,
            long locationId,
            DateOnly fromDate,
            DateOnly toDate,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<StaffTimeOffResponse>?>([]);

        public Task<StaffTimeOffResponse?> GetAsync(
            long userId,
            long organizationId,
            long staffUserId,
            long locationId,
            long timeOffId,
            CancellationToken cancellationToken) =>
            Task.FromResult<StaffTimeOffResponse?>(null);

        public Task<StaffTimeOffResponse?> CreateAsync(
            long userId,
            long organizationId,
            long staffUserId,
            long locationId,
            CreateStaffTimeOffRequest request,
            CancellationToken cancellationToken)
        {
            WasCreateCalled = true;
            RequestedScope = (userId, organizationId, staffUserId, locationId);
            RequestedRequest = request;
            return Task.FromResult(CreateResult);
        }

        public Task<bool> CancelAsync(
            long userId,
            long organizationId,
            long staffUserId,
            long locationId,
            long timeOffId,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);
    }
}
