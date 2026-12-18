using System.Globalization;
using AppointmentHub.Application.Organizations.Staff.Schedules.DTOs;
using AppointmentHub.Application.Organizations.Staff.Schedules.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppointmentHub.API.Controllers;

[ApiController]
[Route("api/staff/{staffUserId:long}/locations/{locationId:long}/schedule")]
[Authorize(Roles = "Owner,Admin")]
public sealed class StaffSchedulesController(
    IStaffWorkScheduleService staffWorkScheduleService) : ControllerBase
{
    /// <summary>Gets the staff member's weekly working hours at an assigned location.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(StaffWeeklyScheduleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StaffWeeklyScheduleResponse>> Get(
        long staffUserId,
        long locationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (staffUserId <= 0 || locationId <= 0)
        {
            return BadRequest();
        }

        var schedule = await staffWorkScheduleService.GetAsync(
            userId,
            organizationId,
            staffUserId,
            locationId,
            cancellationToken);

        return schedule is null ? NotFound() : Ok(schedule);
    }

    /// <summary>Replaces all seven days of a staff member's schedule at an assigned location.</summary>
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Replace(
        long staffUserId,
        long locationId,
        [FromBody] ReplaceStaffWeeklyScheduleRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (staffUserId <= 0 || locationId <= 0)
        {
            return BadRequest();
        }

        var updated = await staffWorkScheduleService.ReplaceAsync(
            userId,
            organizationId,
            staffUserId,
            locationId,
            request,
            cancellationToken);

        return updated ? NoContent() : NotFound();
    }

    private bool TryGetOrganizationContext(out long userId, out long organizationId)
    {
        userId = 0;
        organizationId = 0;

        return long.TryParse(
            User.FindFirst("sub")?.Value,
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out userId) &&
        userId > 0 &&
        long.TryParse(
            User.FindFirst("organization_id")?.Value,
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out organizationId) &&
        organizationId > 0;
    }
}
