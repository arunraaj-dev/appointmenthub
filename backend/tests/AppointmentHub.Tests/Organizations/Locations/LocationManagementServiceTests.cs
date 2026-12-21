using AppointmentHub.Application.Organizations.Locations.DTOs;
using AppointmentHub.Application.Organizations.Locations.Repositories;
using AppointmentHub.Application.Organizations.Locations.Services;
using AppointmentHub.Application.Organizations.Locations.Validators;
using FluentValidation;

namespace AppointmentHub.Tests.Organizations.Locations;

public sealed class LocationManagementServiceTests
{
    [Fact]
    public async Task CreateAsync_WithValidRequest_CreatesNonDefaultLocationForAuthenticatedOrganization()
    {
        var repository = new FakeLocationRepository
        {
            CreateResult = CreateLocationData(34)
        };
        var service = CreateService(repository);

        var response = await service.CreateAsync(
            5,
            12,
            CreateValidRequest(),
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(34, response.LocationId);
        Assert.False(response.IsDefault);
        Assert.Equal((5L, 12L), repository.CreateScope);
        Assert.Equal(
            new LocationCreationData(
                "Indiranagar Branch",
                "42 Example Road",
                null,
                "Bengaluru",
                "Karnataka",
                "560038",
                "IN",
                "Asia/Kolkata"),
            repository.CreatedLocation);
    }

    [Fact]
    public async Task CreateAsync_WhenRequiredDetailsAreMissing_RejectsRequestBeforeRepositoryCall()
    {
        var repository = new FakeLocationRepository();
        var service = CreateService(repository);
        var request = CreateValidRequest() with { LocationName = " " };

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(5, 12, request, CancellationToken.None));

        Assert.False(repository.CreateWasCalled);
    }

    [Fact]
    public async Task GetAsync_WhenLocationBelongsToAuthenticatedOrganization_ReturnsLocation()
    {
        var repository = new FakeLocationRepository
        {
            GetResult = CreateLocationData(34)
        };
        var service = CreateService(repository);

        var response = await service.GetAsync(5, 12, 34, CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal("Indiranagar Branch", response.LocationName);
        Assert.Equal((5L, 12L, 34L), repository.GetScope);
    }

    [Fact]
    public async Task GetAsync_WhenLocationIsNotAccessible_ReturnsNull()
    {
        var service = CreateService(new FakeLocationRepository());

        var response = await service.GetAsync(5, 12, 99, CancellationToken.None);

        Assert.Null(response);
    }

    private static LocationManagementService CreateService(FakeLocationRepository repository) =>
        new(repository, new CreateLocationRequestValidator());

    private static CreateLocationRequest CreateValidRequest() =>
        new()
        {
            LocationName = "Indiranagar Branch",
            AddressLine1 = "42 Example Road",
            City = "Bengaluru",
            Region = "Karnataka",
            PostalCode = "560038",
            TimeZoneId = "Asia/Kolkata"
        };

    private static LocationData CreateLocationData(long locationId) =>
        new(
            locationId,
            "Indiranagar Branch",
            "42 Example Road",
            null,
            "Bengaluru",
            "Karnataka",
            "560038",
            "IN",
            "Asia/Kolkata",
            false,
            null);

    private sealed class FakeLocationRepository : ILocationRepository
    {
        public LocationData? CreateResult { get; init; }

        public LocationData? GetResult { get; init; }

        public bool CreateWasCalled { get; private set; }

        public (long UserId, long OrganizationId) CreateScope { get; private set; }

        public (long UserId, long OrganizationId, long LocationId) GetScope { get; private set; }

        public LocationCreationData? CreatedLocation { get; private set; }

        public Task<LocationData?> CreateAsync(
            long userId,
            long organizationId,
            LocationCreationData location,
            CancellationToken cancellationToken)
        {
            CreateWasCalled = true;
            CreateScope = (userId, organizationId);
            CreatedLocation = location;
            return Task.FromResult(CreateResult);
        }

        public Task<LocationData?> GetByMembershipAsync(
            long userId,
            long organizationId,
            long locationId,
            CancellationToken cancellationToken)
        {
            GetScope = (userId, organizationId, locationId);
            return Task.FromResult(GetResult);
        }
    }
}
