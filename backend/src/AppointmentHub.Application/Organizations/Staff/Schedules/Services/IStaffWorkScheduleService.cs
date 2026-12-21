using AppointmentHub.Application.Organizations.Staff.Schedules.DTOs;

namespace AppointmentHub.Application.Organizations.Staff.Schedules.Services;

public interface IStaffWorkScheduleService
{
    Task<StaffWeeklyScheduleResponse?> GetAsync(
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
        ReplaceStaffWeeklyScheduleRequest request,
        CancellationToken cancellationToken);
}
