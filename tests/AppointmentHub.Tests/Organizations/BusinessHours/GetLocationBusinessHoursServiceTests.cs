using AppointmentHub.Application.Organizations.BusinessHours.DTOs;
using AppointmentHub.Application.Organizations.BusinessHours.Repositories;
using AppointmentHub.Application.Organizations.BusinessHours.Services;

namespace AppointmentHub.Tests.Organizations.BusinessHours;

public sealed class GetLocationBusinessHoursServiceTests
{
    [Fact]
    public async Task GetAsync_ReturnsAllWeekdaysAndOrdersIntervals()
    {
        var repository = new FakeLocationBusinessHoursRepository
        {
            Result =
            [
                new LocationBusinessHoursIntervalData(3, 2, new TimeOnly(14, 0), new TimeOnly(18, 0)),
                new LocationBusinessHoursIntervalData(1, 1, new TimeOnly(9, 0), new TimeOnly(17, 0)),
                new LocationBusinessHoursIntervalData(3, 1, new TimeOnly(9, 0), new TimeOnly(13, 0))
            ]
        };
        var service = new GetLocationBusinessHoursService(repository);

        var response = await service.GetAsync(5, 12, 34, CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(34, response.LocationId);
        Assert.Equal(7, response.Days.Count);
        Assert.Equal(Enumerable.Range(1, 7), response.Days.Select(day => day.DayOfWeek));
        Assert.Equal(
            new[]
            {
                new LocationBusinessHoursIntervalResponse(new TimeOnly(9, 0), new TimeOnly(13, 0)),
                new LocationBusinessHoursIntervalResponse(new TimeOnly(14, 0), new TimeOnly(18, 0))
            },
            response.Days.Single(day => day.DayOfWeek == 3).Intervals);
        Assert.Empty(response.Days.Single(day => day.DayOfWeek == 7).Intervals);
        Assert.Equal((5L, 12L, 34L), repository.RequestedScope);
    }

    [Fact]
    public async Task GetAsync_WhenLocationIsNotAccessible_ReturnsNull()
    {
        var service = new GetLocationBusinessHoursService(new FakeLocationBusinessHoursRepository());

        var response = await service.GetAsync(5, 12, 99, CancellationToken.None);

        Assert.Null(response);
    }

    private sealed class FakeLocationBusinessHoursRepository : ILocationBusinessHoursRepository
    {
        public IReadOnlyList<LocationBusinessHoursIntervalData>? Result { get; init; }

        public (long UserId, long OrganizationId, long LocationId) RequestedScope { get; private set; }

        public Task<IReadOnlyList<LocationBusinessHoursIntervalData>?> GetByMembershipAsync(
            long userId,
            long organizationId,
            long locationId,
            CancellationToken cancellationToken)
        {
            RequestedScope = (userId, organizationId, locationId);
            return Task.FromResult(Result);
        }

        public Task<bool> ReplaceAsync(
            long userId,
            long organizationId,
            long locationId,
            IReadOnlyList<LocationBusinessHoursIntervalData> intervals,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
