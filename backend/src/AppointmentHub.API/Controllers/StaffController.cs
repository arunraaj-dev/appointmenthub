using System.Globalization;
using AppointmentHub.Application.Organizations.Staff.DTOs;
using AppointmentHub.Application.Organizations.Staff.Security;
using AppointmentHub.Application.Organizations.Staff.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppointmentHub.API.Controllers;

[ApiController]
[Route("api/staff")]
public sealed class StaffController(
    IStaffManagementService staffManagementService,
    IStaffInvitationEmailSender emailSender,
    IConfiguration configuration) : ControllerBase
{
    /// <summary>Lists staff and location assignments for the authenticated organization.</summary>
    [HttpGet]
    [Authorize(Roles = "Owner,Admin")]
    [ProducesResponseType(typeof(IReadOnlyList<StaffResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<StaffResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        var staff = await staffManagementService.GetAllAsync(
            userId,
            organizationId,
            cancellationToken);

        return staff is null ? NotFound() : Ok(staff);
    }

    /// <summary>Creates a 24-hour staff invitation and sends it to the invited email.</summary>
    [HttpPost("invites")]
    [Authorize(Roles = "Owner,Admin")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Invite(
        [FromBody] InviteStaffRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        var invitation = await staffManagementService.InviteAsync(
            userId,
            organizationId,
            request,
            cancellationToken);

        if (invitation is null)
        {
            return NotFound();
        }

        var acceptanceBaseUrl = configuration["StaffInvitations:AcceptanceBaseUrl"]
            ?? "http://localhost:5131/api/staff/accept";
        var acceptanceUrl = $"{acceptanceBaseUrl.TrimEnd('/')}?token={invitation.Token}";

        await emailSender.SendAsync(
            request.Email,
            request.DisplayName,
            invitation.OrganizationName,
            acceptanceUrl,
            cancellationToken);

        return Accepted();
    }

    /// <summary>Accepts a valid staff invitation and sets the invited password.</summary>
    [HttpPost("accept")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Accept(
        [FromBody] AcceptStaffInvitationRequest request,
        CancellationToken cancellationToken)
    {
        var accepted = await staffManagementService.AcceptAsync(
            request,
            cancellationToken);

        return accepted ? NoContent() : NotFound();
    }

    /// <summary>Replaces a staff member's active location assignments.</summary>
    [HttpPut("{staffUserId:long}/locations")]
    [Authorize(Roles = "Owner,Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReplaceLocations(
        long staffUserId,
        [FromBody] ReplaceStaffLocationAssignmentsRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (staffUserId <= 0)
        {
            return BadRequest();
        }

        var replaced = await staffManagementService.ReplaceLocationAssignmentsAsync(
            userId,
            organizationId,
            staffUserId,
            request.LocationIds,
            cancellationToken);

        return replaced ? NoContent() : NotFound();
    }

    /// <summary>Deactivates a staff member's organization membership.</summary>
    [HttpDelete("{staffUserId:long}")]
    [Authorize(Roles = "Owner,Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(
        long staffUserId,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (staffUserId <= 0)
        {
            return BadRequest();
        }

        var deactivated = await staffManagementService.DeactivateAsync(
            userId,
            organizationId,
            staffUserId,
            cancellationToken);

        return deactivated ? NoContent() : NotFound();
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
