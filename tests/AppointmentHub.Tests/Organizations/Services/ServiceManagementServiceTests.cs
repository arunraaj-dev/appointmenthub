using AppointmentHub.Application.Organizations.Services.DTOs;
using AppointmentHub.Application.Organizations.Services.Repositories;
using AppointmentHub.Application.Organizations.Services.Services;
using AppointmentHub.Application.Organizations.Services.Validators;
using FluentValidation;

namespace AppointmentHub.Tests.Organizations.Services;

public sealed class ServiceManagementServiceTests
{
    [Fact]
    public async Task CreateAsync_WithValidRequest_CreatesOrganizationService()
    {
        var repository = new FakeServiceManagementRepository
        {
            CreatedService = CreateServiceData(25)
        };
        var service = CreateService(repository);

        var response = await service.CreateAsync(
            5,
            12,
            CreateValidRequest(),
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(25, response.ServiceId);
        Assert.Equal("Haircut", response.Name);
        Assert.Empty(response.Locations);
        Assert.Equal((5L, 12L), repository.CreateScope);
    }

    [Fact]
    public async Task CreateAsync_WhenNameIsMissing_RejectsRequestBeforeRepositoryCall()
    {
        var repository = new FakeServiceManagementRepository();
        var service = CreateService(repository);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(
                5,
                12,
                CreateValidRequest() with { Name = " " },
                CancellationToken.None));

        Assert.False(repository.CreateWasCalled);
    }

    [Fact]
    public async Task GetAllAsync_MapsLocationSpecificPriceAndDuration()
    {
        var repository = new FakeServiceManagementRepository
        {
            Services =
            [
                new ServiceData(
                    25,
                    "Haircut",
                    "Wash, cut, and style",
                    true,
                    [
                        new ServiceLocationOfferData(34, "Main Studio", 45, 800m, true),
                        new ServiceLocationOfferData(35, "Indiranagar Branch", 60, 900m, true)
                    ])
            ]
        };
        var service = CreateService(repository);

        var response = await service.GetAllAsync(5, 12, CancellationToken.None);

        var serviceResponse = Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<ServiceResponse>>(response));
        Assert.Equal((5L, 12L), repository.GetAllScope);
        Assert.Collection(
            serviceResponse.Locations,
            main =>
            {
                Assert.Equal(34, main.LocationId);
                Assert.Equal(45, main.DurationMinutes);
                Assert.Equal(800m, main.Price);
            },
            branch =>
            {
                Assert.Equal(35, branch.LocationId);
                Assert.Equal(60, branch.DurationMinutes);
                Assert.Equal(900m, branch.Price);
            });
    }

    [Theory]
    [InlineData(0, 800, true)]
    [InlineData(1441, 800, true)]
    [InlineData(45, -1, true)]
    [InlineData(45, 800.001, true)]
    public async Task SetLocationOfferAsync_WhenDurationOrPriceIsInvalid_RejectsBeforeRepositoryCall(
        int durationMinutes,
        decimal price,
        bool isActive)
    {
        var repository = new FakeServiceManagementRepository();
        var service = CreateService(repository);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.SetLocationOfferAsync(
                5,
                12,
                25,
                34,
                new SetServiceLocationOfferRequest
                {
                    DurationMinutes = durationMinutes,
                    Price = price,
                    IsActive = isActive
                },
                CancellationToken.None));

        Assert.False(repository.SetOfferWasCalled);
    }

    [Fact]
    public async Task SetLocationOfferAsync_PassesOrganizationAndLocationSpecificOfferToRepository()
    {
        var repository = new FakeServiceManagementRepository
        {
            SetOfferResult = new ServiceLocationOfferData(34, "Main Studio", 45, 800m, true)
        };
        var service = CreateService(repository);
        var request = new SetServiceLocationOfferRequest
        {
            DurationMinutes = 45,
            Price = 800m
        };

        var response = await service.SetLocationOfferAsync(
            5,
            12,
            25,
            34,
            request,
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(800m, response.Price);
        Assert.Equal((5L, 12L, 25L, 34L), repository.SetOfferScope);
        Assert.Equal(request, repository.SetOfferRequest);
    }

    [Fact]
    public async Task DeactivateLocationOfferAsync_UsesAuthenticatedOrganizationScope()
    {
        var repository = new FakeServiceManagementRepository
        {
            DeactivateOfferResult = true
        };
        var service = CreateService(repository);

        var deactivated = await service.DeactivateLocationOfferAsync(
            5,
            12,
            25,
            34,
            CancellationToken.None);

        Assert.True(deactivated);
        Assert.Equal((5L, 12L, 25L, 34L), repository.DeactivateOfferScope);
    }

    private static ServiceManagementService CreateService(
        FakeServiceManagementRepository repository) =>
        new(
            repository,
            new CreateServiceRequestValidator(),
            new UpdateServiceRequestValidator(),
            new SetServiceLocationOfferRequestValidator());

    private static CreateServiceRequest CreateValidRequest() =>
        new()
        {
            Name = "Haircut",
            Description = "Wash, cut, and style"
        };

    private static ServiceData CreateServiceData(long serviceId) =>
        new(serviceId, "Haircut", "Wash, cut, and style", true, []);

    private sealed class FakeServiceManagementRepository : IServiceManagementRepository
    {
        public IReadOnlyList<ServiceData>? Services { get; init; }

        public ServiceData? GetResult { get; init; }

        public ServiceData? CreatedService { get; init; }

        public ServiceLocationOfferData? SetOfferResult { get; init; }

        public bool DeactivateOfferResult { get; init; }

        public bool CreateWasCalled { get; private set; }

        public bool SetOfferWasCalled { get; private set; }

        public (long UserId, long OrganizationId) CreateScope { get; private set; }

        public (long UserId, long OrganizationId) GetAllScope { get; private set; }

        public (long UserId, long OrganizationId, long ServiceId, long LocationId)
            SetOfferScope { get; private set; }

        public (long UserId, long OrganizationId, long ServiceId, long LocationId)
            DeactivateOfferScope { get; private set; }

        public SetServiceLocationOfferRequest? SetOfferRequest { get; private set; }

        public Task<IReadOnlyList<ServiceData>?> GetAllAsync(
            long userId,
            long organizationId,
            CancellationToken cancellationToken)
        {
            GetAllScope = (userId, organizationId);
            return Task.FromResult(Services);
        }

        public Task<ServiceData?> GetAsync(
            long userId,
            long organizationId,
            long serviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult(GetResult);

        public Task<ServiceData?> CreateAsync(
            long userId,
            long organizationId,
            CreateServiceRequest request,
            CancellationToken cancellationToken)
        {
            CreateWasCalled = true;
            CreateScope = (userId, organizationId);
            return Task.FromResult(CreatedService);
        }

        public Task<bool> UpdateAsync(
            long userId,
            long organizationId,
            long serviceId,
            UpdateServiceRequest request,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<bool> DeactivateAsync(
            long userId,
            long organizationId,
            long serviceId,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<ServiceLocationOfferData?> SetLocationOfferAsync(
            long userId,
            long organizationId,
            long serviceId,
            long locationId,
            SetServiceLocationOfferRequest request,
            CancellationToken cancellationToken)
        {
            SetOfferWasCalled = true;
            SetOfferScope = (userId, organizationId, serviceId, locationId);
            SetOfferRequest = request;
            return Task.FromResult(SetOfferResult);
        }

        public Task<bool> DeactivateLocationOfferAsync(
            long userId,
            long organizationId,
            long serviceId,
            long locationId,
            CancellationToken cancellationToken)
        {
            DeactivateOfferScope = (userId, organizationId, serviceId, locationId);
            return Task.FromResult(DeactivateOfferResult);
        }
    }
}
