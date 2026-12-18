using AppointmentHub.Application.Organizations.Staff.Schedules.DTOs;
using AppointmentHub.Application.Organizations.Staff.Schedules.Repositories;
using AppointmentHub.Application.Organizations.Staff.Schedules.Services;
using AppointmentHub.Application.Organizations.Staff.Schedules.Validators;
using FluentValidation;

namespace AppointmentHub.Tests.Organizations.Staff.Schedules;

public sealed class StaffWorkScheduleServiceTests
{
    [Fact]
    public async Task ReplaceAsync_WithFullSchedule_SortsAndNumbersIntervalsAndAllowsDaysOff()
    {
        var repository = new FakeStaffWorkScheduleRepository();
        var service = CreateService(repository);
        var request = CreateValidRequest();
        request = request with
        {
            Days =
            [
                request.Days[0] with
                {
                    Intervals =
                    [
                        new StaffWorkScheduleIntervalRequest
                        {
                            OpensAt = new TimeOnly(14, 0),
                            ClosesAt = new TimeOnly(18, 0)
                        },
                        new StaffWorkScheduleIntervalRequest
                        {
                            OpensAt = new TimeOnly(9, 0),
                            ClosesAt = new TimeOnly(12, 0)
                        }
                    ]
                },
                .. request.Days.Skip(1).SkipLast(1),
                new StaffWorkScheduleDayRequest
                {
                    DayOfWeek = 7,
                    Intervals = []
                }
            ]
        };

        var updated = await service.ReplaceAsync(5, 12, 44, 34, request, CancellationToken.None);

        Assert.True(updated);
        Assert.Equal((5L, 12L, 44L, 34L), repository.RequestedScope);
        Assert.Equal(7, repository.Intervals.Count);
        Assert.Equal(
            new byte[] { 1, 2 },
            repository.Intervals
                .Where(interval => interval.DayOfWeek == 1)
                .Select(interval => interval.IntervalNumber));
        Assert.Equal(
            new TimeOnly(9, 0),
            repository.Intervals
                .Single(interval => interval.DayOfWeek == 1 && interval.IntervalNumber == 1)
                .OpensAt);
        Assert.DoesNotContain(repository.Intervals, interval => interval.DayOfWeek == 7);
    }

    [Fact]
    public async Task ReplaceAsync_WhenWeekdayIsMissing_RejectsBeforeRepositoryCall()
    {
        var repository = new FakeStaffWorkScheduleRepository();
        var service = CreateService(repository);
        var request = CreateValidRequest() with
        {
            Days = CreateValidRequest().Days.Take(6).ToArray()
        };

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.ReplaceAsync(5, 12, 44, 34, request, CancellationToken.None));

        Assert.False(repository.WasReplaceCalled);
    }

    [Fact]
    public async Task ReplaceAsync_WhenIntervalsOverlap_RejectsBeforeRepositoryCall()
    {
        var repository = new FakeStaffWorkScheduleRepository();
        var service = CreateService(repository);
        var request = CreateValidRequest();
        request = request with
        {
            Days =
            [
                request.Days[0] with
                {
                    Intervals =
                    [
                        new StaffWorkScheduleIntervalRequest
                        {
                            OpensAt = new TimeOnly(9, 0),
                            ClosesAt = new TimeOnly(13, 0)
                        },
                        new StaffWorkScheduleIntervalRequest
                        {
                            OpensAt = new TimeOnly(12, 0),
                            ClosesAt = new TimeOnly(17, 0)
                        }
                    ]
                },
                .. request.Days.Skip(1)
            ]
        };

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.ReplaceAsync(5, 12, 44, 34, request, CancellationToken.None));

        Assert.False(repository.WasReplaceCalled);
    }

    [Fact]
    public async Task ReplaceAsync_WhenIntervalCrossesMidnight_RejectsBeforeRepositoryCall()
    {
        var repository = new FakeStaffWorkScheduleRepository();
        var service = CreateService(repository);
        var request = CreateValidRequest();
        request = request with
        {
            Days =
            [
                request.Days[0] with
                {
                    Intervals =
                    [
                        new StaffWorkScheduleIntervalRequest
                        {
                            OpensAt = new TimeOnly(22, 0),
                            ClosesAt = new TimeOnly(6, 0)
                        }
                    ]
                },
                .. request.Days.Skip(1)
            ]
        };

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.ReplaceAsync(5, 12, 44, 34, request, CancellationToken.None));

        Assert.False(repository.WasReplaceCalled);
    }

    [Fact]
    public async Task GetAsync_ReturnsAllWeekdaysAndOrdersIntervals()
    {
        var repository = new FakeStaffWorkScheduleRepository
        {
            GetResult =
            [
                new StaffWorkScheduleIntervalData(3, 2, new TimeOnly(14, 0), new TimeOnly(18, 0)),
                new StaffWorkScheduleIntervalData(3, 1, new TimeOnly(9, 0), new TimeOnly(13, 0))
            ]
        };
        var service = CreateService(repository);

        var response = await service.GetAsync(5, 12, 44, 34, CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(44, response.StaffUserId);
        Assert.Equal(34, response.LocationId);
        Assert.Equal(7, response.Days.Count);
        Assert.Equal(Enumerable.Range(1, 7), response.Days.Select(day => day.DayOfWeek));
        Assert.Collection(
            response.Days.Single(day => day.DayOfWeek == 3).Intervals,
            interval => Assert.Equal(new TimeOnly(9, 0), interval.OpensAt),
            interval => Assert.Equal(new TimeOnly(14, 0), interval.OpensAt));
        Assert.Empty(response.Days.Single(day => day.DayOfWeek == 7).Intervals);
        Assert.Equal((5L, 12L, 44L, 34L), repository.RequestedScope);
    }

    [Fact]
    public async Task GetAsync_WhenStaffIsNotAssignedToLocation_ReturnsNull()
    {
        var service = CreateService(new FakeStaffWorkScheduleRepository());

        var response = await service.GetAsync(5, 12, 44, 99, CancellationToken.None);

        Assert.Null(response);
    }

    private static StaffWorkScheduleService CreateService(
        FakeStaffWorkScheduleRepository repository) =>
        new(repository, new ReplaceStaffWeeklyScheduleRequestValidator());

    private static ReplaceStaffWeeklyScheduleRequest CreateValidRequest() =>
        new()
        {
            Days = Enumerable.Range(1, 7)
                .Select(day => new StaffWorkScheduleDayRequest
                {
                    DayOfWeek = day,
                    Intervals = day == 7
                        ? []
                        : [
                            new StaffWorkScheduleIntervalRequest
                            {
                                OpensAt = new TimeOnly(9, 0),
                                ClosesAt = new TimeOnly(17, 0)
                            }
                        ]
                })
                .ToArray()
        };

    private sealed class FakeStaffWorkScheduleRepository : IStaffWorkScheduleRepository
    {
        public IReadOnlyList<StaffWorkScheduleIntervalData>? GetResult { get; init; }

        public bool ReplaceResult { get; init; } = true;

        public bool WasReplaceCalled { get; private set; }

        public IReadOnlyList<StaffWorkScheduleIntervalData> Intervals { get; private set; } = [];

        public (long UserId, long OrganizationId, long StaffUserId, long LocationId)
            RequestedScope { get; private set; }

        public Task<IReadOnlyList<StaffWorkScheduleIntervalData>?> GetAsync(
            long userId,
            long organizationId,
            long staffUserId,
            long locationId,
            CancellationToken cancellationToken)
        {
            RequestedScope = (userId, organizationId, staffUserId, locationId);
            return Task.FromResult(GetResult);
        }

        public Task<bool> ReplaceAsync(
            long userId,
            long organizationId,
            long staffUserId,
            long locationId,
            IReadOnlyList<StaffWorkScheduleIntervalData> intervals,
            CancellationToken cancellationToken)
        {
            WasReplaceCalled = true;
            RequestedScope = (userId, organizationId, staffUserId, locationId);
            Intervals = intervals;
            return Task.FromResult(ReplaceResult);
        }
    }
}
