using System.Globalization;
using AppointmentHub.Application.Organizations.Staff.TimeOff.DTOs;
using AppointmentHub.Application.Organizations.Staff.TimeOff.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppointmentHub.API.Controllers;

[ApiController]
[Route("api/staff/{staffUserId:long}/locations/{locationId:long}/time-off")]
[Authorize(Roles = "Owner,Admin")]
public sealed class StaffTimeOffController(
    IStaffTimeOffService staffTimeOffService) : ControllerBase
{
    /// <summary>Lists active time-off entries overlapping an inclusive local-date range.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<StaffTimeOffResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<StaffTimeOffResponse>>> GetAll(
        long staffUserId,
        long locationId,
        [FromQuery] DateOnly fromDate,
        [FromQuery] DateOnly toDate,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (staffUserId <= 0 || locationId <= 0 || toDate < fromDate)
        {
            return BadRequest();
        }

        var entries = await staffTimeOffService.GetAllAsync(
            userId,
            organizationId,
            staffUserId,
            locationId,
            fromDate,
            toDate,
            cancellationToken);

        return entries is null ? NotFound() : Ok(entries);
    }

    /// <summary>Gets one active time-off entry.</summary>
    [HttpGet("{timeOffId:long}")]
    [ProducesResponseType(typeof(StaffTimeOffResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StaffTimeOffResponse>> Get(
        long staffUserId,
        long locationId,
        long timeOffId,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (staffUserId <= 0 || locationId <= 0 || timeOffId <= 0)
        {
            return BadRequest();
        }

        var entry = await staffTimeOffService.GetAsync(
            userId,
            organizationId,
            staffUserId,
            locationId,
            timeOffId,
            cancellationToken);

        return entry is null ? NotFound() : Ok(entry);
    }

    /// <summary>Records non-overlapping full-day or partial-day time off.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(StaffTimeOffResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StaffTimeOffResponse>> Create(
        long staffUserId,
        long locationId,
        [FromBody] CreateStaffTimeOffRequest request,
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

        var entry = await staffTimeOffService.CreateAsync(
            userId,
            organizationId,
            staffUserId,
            locationId,
            request,
            cancellationToken);

        return entry is null
            ? NotFound()
            : CreatedAtAction(
                nameof(Get),
                new { staffUserId, locationId, timeOffId = entry.TimeOffId },
                entry);
    }

    /// <summary>Cancels a time-off entry without deleting its record.</summary>
    [HttpDelete("{timeOffId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(
        long staffUserId,
        long locationId,
        long timeOffId,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (staffUserId <= 0 || locationId <= 0 || timeOffId <= 0)
        {
            return BadRequest();
        }

        var cancelled = await staffTimeOffService.CancelAsync(
            userId,
            organizationId,
            staffUserId,
            locationId,
            timeOffId,
            cancellationToken);

        return cancelled ? NoContent() : NotFound();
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
