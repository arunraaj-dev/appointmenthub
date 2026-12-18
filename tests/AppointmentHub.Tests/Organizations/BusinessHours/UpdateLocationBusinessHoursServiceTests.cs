using AppointmentHub.Application.Organizations.BusinessHours.DTOs;
using AppointmentHub.Application.Organizations.BusinessHours.Repositories;
using AppointmentHub.Application.Organizations.BusinessHours.Services;
using AppointmentHub.Application.Organizations.BusinessHours.Validators;
using FluentValidation;

namespace AppointmentHub.Tests.Organizations.BusinessHours;

public sealed class UpdateLocationBusinessHoursServiceTests
{
    [Fact]
    public async Task UpdateAsync_WithFullSchedule_SortsAndNumbersIntervalsAndAllowsClosedDays()
    {
        var repository = new FakeLocationBusinessHoursRepository();
        var service = CreateService(repository);
        var request = CreateValidRequest() with
        {
            Days =
            [
                new LocationBusinessHoursDayRequest
                {
                    DayOfWeek = 1,
                    Intervals =
                    [
                        new LocationBusinessHoursIntervalRequest
                        {
                            OpensAt = new TimeOnly(14, 0),
                            ClosesAt = new TimeOnly(18, 0)
                        },
                        new LocationBusinessHoursIntervalRequest
                        {
                            OpensAt = new TimeOnly(9, 0),
                            ClosesAt = new TimeOnly(12, 0)
                        }
                    ]
                },
                .. CreateValidRequest().Days.Skip(1)
            ]
        };
        request = request with
        {
            Days =
            [
                .. request.Days.SkipLast(1),
                new LocationBusinessHoursDayRequest
                {
                    DayOfWeek = 7,
                    Intervals = []
                }
            ]
        };

        var updated = await service.UpdateAsync(5, 12, 34, request, CancellationToken.None);

        Assert.True(updated);
        Assert.Equal((5L, 12L, 34L), repository.RequestedScope);
        Assert.Equal(7, repository.Intervals.Count);
        Assert.Equal(new byte[] { 1, 2 }, repository.Intervals
            .Where(interval => interval.DayOfWeek == 1)
            .Select(interval => interval.IntervalNumber));
        Assert.Equal(new TimeOnly(9, 0), repository.Intervals
            .Single(interval => interval.DayOfWeek == 1 && interval.IntervalNumber == 1)
            .OpensAt);
        Assert.DoesNotContain(repository.Intervals, interval => interval.DayOfWeek == 7);
    }

    [Fact]
    public async Task UpdateAsync_WhenAWeekdayIsMissing_RejectsRequestBeforeRepositoryCall()
    {
        var repository = new FakeLocationBusinessHoursRepository();
        var service = CreateService(repository);
        var request = CreateValidRequest() with
        {
            Days = CreateValidRequest().Days.Take(6).ToArray()
        };

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.UpdateAsync(5, 12, 34, request, CancellationToken.None));

        Assert.False(repository.WasCalled);
    }

    [Fact]
    public async Task UpdateAsync_WhenIntervalsOverlap_RejectsRequestBeforeRepositoryCall()
    {
        var repository = new FakeLocationBusinessHoursRepository();
        var service = CreateService(repository);
        var request = CreateValidRequest();
        var monday = request.Days[0] with
        {
            Intervals =
            [
                new LocationBusinessHoursIntervalRequest
                {
                    OpensAt = new TimeOnly(9, 0),
                    ClosesAt = new TimeOnly(13, 0)
                },
                new LocationBusinessHoursIntervalRequest
                {
                    OpensAt = new TimeOnly(12, 0),
                    ClosesAt = new TimeOnly(17, 0)
                }
            ]
        };
        request = request with { Days = [monday, .. request.Days.Skip(1)] };

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.UpdateAsync(5, 12, 34, request, CancellationToken.None));

        Assert.False(repository.WasCalled);
    }

    private static UpdateLocationBusinessHoursService CreateService(
        FakeLocationBusinessHoursRepository repository) =>
        new(repository, new UpdateLocationBusinessHoursRequestValidator());

    private static UpdateLocationBusinessHoursRequest CreateValidRequest() =>
        new()
        {
            Days = Enumerable.Range(1, 7)
                .Select(day => new LocationBusinessHoursDayRequest
                {
                    DayOfWeek = day,
                    Intervals = day == 7
                        ? []
                        : [
                            new LocationBusinessHoursIntervalRequest
                            {
                                OpensAt = new TimeOnly(9, 0),
                                ClosesAt = new TimeOnly(17, 0)
                            }
                        ]
                })
                .ToArray()
        };

    private sealed class FakeLocationBusinessHoursRepository : ILocationBusinessHoursRepository
    {
        public bool WasCalled { get; private set; }

        public (long UserId, long OrganizationId, long LocationId) RequestedScope { get; private set; }

        public IReadOnlyList<LocationBusinessHoursIntervalData> Intervals { get; private set; } = [];

        public Task<IReadOnlyList<LocationBusinessHoursIntervalData>?> GetByMembershipAsync(
            long userId,
            long organizationId,
            long locationId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<LocationBusinessHoursIntervalData>?>(null);

        public Task<bool> ReplaceAsync(
            long userId,
            long organizationId,
            long locationId,
            IReadOnlyList<LocationBusinessHoursIntervalData> intervals,
            CancellationToken cancellationToken)
        {
            WasCalled = true;
            RequestedScope = (userId, organizationId, locationId);
            Intervals = intervals;
            return Task.FromResult(true);
        }
    }
}
