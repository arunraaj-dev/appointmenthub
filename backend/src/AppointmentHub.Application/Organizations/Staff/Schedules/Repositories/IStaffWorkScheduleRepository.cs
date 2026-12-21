namespace AppointmentHub.Application.Organizations.Staff.Schedules.Repositories;

public interface IStaffWorkScheduleRepository
{
    Task<IReadOnlyList<StaffWorkScheduleIntervalData>?> GetAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        CancellationToken cancellationToken);

    Task<bool> ReplaceAsync(
        long userId,
        long organizationId,
        long staffUserId,
        long locationId,
        IReadOnlyList<StaffWorkScheduleIntervalData> intervals,
        CancellationToken cancellationToken);
}
