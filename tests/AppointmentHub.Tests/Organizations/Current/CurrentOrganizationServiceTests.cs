using AppointmentHub.Application.Organizations.Current.Repositories;
using AppointmentHub.Application.Organizations.Current.Services;

namespace AppointmentHub.Tests.Organizations.Current;

public sealed class CurrentOrganizationServiceTests
{
    [Fact]
    public async Task GetAsync_WhenMembershipExists_ReturnsOrganizationAndLocations()
    {
        var configuredAt = new DateTime(2026, 12, 17, 8, 0, 0, DateTimeKind.Utc);
        var repository = new FakeCurrentOrganizationRepository(
            (
                new CurrentOrganizationData(
                    12,
                    "Example Studio",
                    "Salon",
                    "contact@example.invalid",
                    null,
                    "INR"),
                new[]
                {
                    new CurrentLocationData(
                        34,
                        "Main Studio",
                        "1 Example Street",
                        null,
                        "Bengaluru",
                        "Karnataka",
                        "560001",
                        "IN",
                        "Asia/Kolkata",
                        true,
                        configuredAt)
                }));
        var service = new CurrentOrganizationService(repository);

        var response = await service.GetAsync(5, 12, CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(12, response.OrganizationId);
        var location = Assert.Single(response.Locations);
        Assert.Equal(34, location.LocationId);
        Assert.Equal(new DateTimeOffset(configuredAt), location.BusinessHoursConfiguredAtUtc);
        Assert.Equal((5L, 12L), repository.RequestedMembership);
    }

    [Fact]
    public async Task GetAsync_WhenMembershipIsInactiveOrMissing_ReturnsNull()
    {
        var service = new CurrentOrganizationService(
            new FakeCurrentOrganizationRepository(null));

        var response = await service.GetAsync(5, 12, CancellationToken.None);

        Assert.Null(response);
    }

    private sealed class FakeCurrentOrganizationRepository(
        (CurrentOrganizationData Organization, IReadOnlyList<CurrentLocationData> Locations)? result)
        : ICurrentOrganizationRepository
    {
        public (long UserId, long OrganizationId) RequestedMembership { get; private set; }

        public Task<(CurrentOrganizationData Organization, IReadOnlyList<CurrentLocationData> Locations)?>
            GetByMembershipAsync(
                long userId,
                long organizationId,
                CancellationToken cancellationToken)
        {
            RequestedMembership = (userId, organizationId);
            return Task.FromResult(result);
        }
    }
}
