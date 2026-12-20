using AppointmentHub.Application.Organizations.Staff.Availability.Repositories;
using AppointmentHub.Application.Organizations.Staff.Availability.Services;

namespace AppointmentHub.Tests.Organizations.Staff.Availability;

public sealed class StaffAvailabilityServiceTests
{
    [Fact]
    public async Task GetAsync_IntersectsLocationAndStaffWindowsAndCreatesDurationSizedSlots()
    {
        var repository = new FakeStaffAvailabilityRepository
        {
            Data = new StaffAvailabilityData(
                44,
                34,
                12,
                "Haircut",
                "Asia/Kolkata",
                45,
                [
                    new AvailabilityIntervalData(1, new TimeOnly(9, 0), new TimeOnly(18, 0))
                ],
                [
                    new AvailabilityIntervalData(1, new TimeOnly(10, 0), new TimeOnly(17, 0))
                ],
                [],
                [])
        };
        var service = new StaffAvailabilityService(repository);

        var response = await service.GetAsync(
            5,
            12,
            44,
            34,
            12,
            new DateOnly(2026, 12, 21),
            15,
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal("Haircut", response.ServiceName);
        Assert.Equal(45, response.DurationMinutes);
        Assert.Equal(26, response.Slots.Count);
        Assert.Collection(
            response.Slots.Take(3).ToArray(),
            slot =>
            {
                Assert.Equal(new TimeOnly(10, 0), slot.StartsAt);
                Assert.Equal(new TimeOnly(10, 45), slot.EndsAt);
            },
            slot =>
            {
                Assert.Equal(new TimeOnly(10, 15), slot.StartsAt);
                Assert.Equal(new TimeOnly(11, 0), slot.EndsAt);
            },
            slot =>
            {
                Assert.Equal(new TimeOnly(10, 30), slot.StartsAt);
                Assert.Equal(new TimeOnly(11, 15), slot.EndsAt);
            });
        Assert.Equal((5L, 12L, 44L, 34L, 12L), repository.RequestedScope);
    }

    [Fact]
    public async Task GetAsync_RemovesFullDayTimeOff()
    {
        var repository = new FakeStaffAvailabilityRepository
        {
            Data = CreateData([
                new UnavailableIntervalData(null, null)
            ])
        };
        var service = new StaffAvailabilityService(repository);

        var response = await service.GetAsync(
            5, 12, 44, 34, 12,
            new DateOnly(2026, 12, 21),
            15,
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Empty(response.Slots);
    }

    [Fact]
    public async Task GetAsync_RemovesOverlappingPartialDayTimeOff()
    {
        var repository = new FakeStaffAvailabilityRepository
        {
            Data = CreateData([
                new UnavailableIntervalData(new TimeOnly(12, 0), new TimeOnly(13, 0))
            ])
        };
        var service = new StaffAvailabilityService(repository);

        var response = await service.GetAsync(
            5, 12, 44, 34, 12,
            new DateOnly(2026, 12, 21),
            15,
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.DoesNotContain(response.Slots, slot =>
            slot.StartsAt < new TimeOnly(13, 0) &&
            slot.EndsAt > new TimeOnly(12, 0));
    }

    [Fact]
    public async Task GetAsync_RemovesSlotsOverlappingABookedAppointmentAtAnotherLocation()
    {
        var repository = new FakeStaffAvailabilityRepository
        {
            Data = CreateData([]) with
            {
                BookedAppointments =
                [
                    new BookedAppointmentData(
                        new DateTime(2026, 12, 28, 3, 30, 0, DateTimeKind.Utc),
                        new DateTime(2026, 12, 28, 4, 30, 0, DateTimeKind.Utc))
                ]
            }
        };
        var service = new StaffAvailabilityService(repository);

        var response = await service.GetAsync(
            5, 12, 44, 34, 12,
            new DateOnly(2026, 12, 28),
            15,
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.DoesNotContain(response.Slots, slot =>
            slot.StartsAt < new TimeOnly(10, 0) &&
            slot.EndsAt > new TimeOnly(9, 0));
        Assert.Contains(response.Slots, slot =>
            slot.StartsAt == new TimeOnly(10, 0));
    }

    [Fact]
    public async Task GetAsync_WhenAccessIsDenied_ReturnsNull()
    {
        var repository = new FakeStaffAvailabilityRepository();
        var service = new StaffAvailabilityService(repository);

        var response = await service.GetAsync(
            5, 12, 44, 99, 12,
            new DateOnly(2026, 12, 21),
            15,
            CancellationToken.None);

        Assert.Null(response);
    }

    [Fact]
    public async Task GetAsync_WhenIntervalHasNoDurationWindow_ReturnsEmptySlots()
    {
        var repository = new FakeStaffAvailabilityRepository
        {
            Data = new StaffAvailabilityData(
                44,
                34,
                12,
                "Haircut",
                "Asia/Kolkata",
                90,
                [new AvailabilityIntervalData(1, new TimeOnly(9, 0), new TimeOnly(10, 0))],
                [new AvailabilityIntervalData(1, new TimeOnly(9, 0), new TimeOnly(10, 0))],
                [],
                [])
        };
        var service = new StaffAvailabilityService(repository);

        var response = await service.GetAsync(
            5, 12, 44, 34, 12,
            new DateOnly(2026, 12, 21),
            15,
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Empty(response.Slots);
    }

    private static StaffAvailabilityData CreateData(
        IReadOnlyList<UnavailableIntervalData> timeOff) =>
        new(
            44,
            34,
            12,
            "Haircut",
            "Asia/Kolkata",
            45,
            [new AvailabilityIntervalData(1, new TimeOnly(9, 0), new TimeOnly(17, 0))],
            [new AvailabilityIntervalData(1, new TimeOnly(9, 0), new TimeOnly(17, 0))],
            timeOff,
            []);

    private sealed class FakeStaffAvailabilityRepository : IStaffAvailabilityRepository
    {
        public StaffAvailabilityData? Data { get; init; }

        public (long UserId, long OrganizationId, long StaffUserId, long LocationId, long ServiceId)
            RequestedScope { get; private set; }

        public Task<StaffAvailabilityData?> GetAsync(
            long userId,
            long organizationId,
            long staffUserId,
            long locationId,
            long serviceId,
            DateOnly date,
            CancellationToken cancellationToken)
        {
            RequestedScope = (userId, organizationId, staffUserId, locationId, serviceId);
            return Task.FromResult(Data);
        }

        public Task<StaffAvailabilityData?> GetPublicAsync(
            string publicSlug,
            long staffUserId,
            long locationId,
            long serviceId,
            DateOnly date,
            CancellationToken cancellationToken) =>
            Task.FromResult(Data);
    }
}
