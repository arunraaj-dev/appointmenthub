using System.Globalization;
using AppointmentHub.Application.Organizations.Appointments.DTOs;
using AppointmentHub.Application.Organizations.Appointments.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppointmentHub.API.Controllers;

[ApiController]
[Route("api/appointments")]
[Authorize(Roles = "Owner,Admin")]
public sealed class AppointmentsController(IAppointmentService appointmentService)
    : ControllerBase
{
    /// <summary>Lists appointments in an inclusive local-date range.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AppointmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<AppointmentResponse>>> GetAll(
        [FromQuery] DateOnly fromDate,
        [FromQuery] DateOnly toDate,
        [FromQuery] long? staffUserId,
        [FromQuery] long? locationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (fromDate == default ||
            toDate < fromDate ||
            staffUserId is <= 0 ||
            locationId is <= 0)
        {
            return BadRequest();
        }

        var appointments = await appointmentService.GetAllAsync(
            userId,
            organizationId,
            fromDate,
            toDate,
            staffUserId,
            locationId,
            cancellationToken);

        return appointments is null ? Forbid() : Ok(appointments);
    }

    /// <summary>Gets one appointment belonging to the caller's organization.</summary>
    [HttpGet("{appointmentId:long}")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentResponse>> Get(
        long appointmentId,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (appointmentId <= 0)
        {
            return BadRequest();
        }

        var appointment = await appointmentService.GetAsync(
            userId,
            organizationId,
            appointmentId,
            cancellationToken);

        return appointment is null ? NotFound() : Ok(appointment);
    }

    /// <summary>Creates an appointment if the staff member is available.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppointmentResponse>> Create(
        [FromBody] CreateAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        var appointment = await appointmentService.CreateAsync(
            userId,
            organizationId,
            request,
            cancellationToken);

        return appointment is null
            ? NotFound()
            : CreatedAtAction(
                nameof(Get),
                new { appointmentId = appointment.AppointmentId },
                appointment);
    }

    /// <summary>Cancels a scheduled appointment without deleting its record.</summary>
    [HttpDelete("{appointmentId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(
        long appointmentId,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (appointmentId <= 0)
        {
            return BadRequest();
        }

        var cancelled = await appointmentService.CancelAsync(
            userId,
            organizationId,
            appointmentId,
            cancellationToken);

        return cancelled ? NoContent() : NotFound();
    }

    /// <summary>Marks a scheduled appointment as completed.</summary>
    [HttpPatch("{appointmentId:long}/complete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Complete(
        long appointmentId,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (appointmentId <= 0)
        {
            return BadRequest();
        }

        var completed = await appointmentService.CompleteAsync(
            userId,
            organizationId,
            appointmentId,
            cancellationToken);

        return completed ? NoContent() : NotFound();
    }

    /// <summary>Marks a scheduled appointment as a no-show.</summary>
    [HttpPatch("{appointmentId:long}/no-show")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MarkNoShow(
        long appointmentId,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (appointmentId <= 0)
        {
            return BadRequest();
        }

        var markedNoShow = await appointmentService.MarkNoShowAsync(
            userId,
            organizationId,
            appointmentId,
            cancellationToken);

        return markedNoShow ? NoContent() : NotFound();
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
