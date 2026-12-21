using System.Globalization;
using AppointmentHub.Application.Organizations.Staff.Availability.DTOs;
using AppointmentHub.Application.Organizations.Staff.Availability.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppointmentHub.API.Controllers;

[ApiController]
[Route("api/staff/{staffUserId:long}/locations/{locationId:long}/services/{serviceId:long}/availability")]
[Authorize(Roles = "Owner,Admin")]
public sealed class StaffAvailabilityController(
    IStaffAvailabilityService staffAvailabilityService) : ControllerBase
{
    /// <summary>Gets available local-time slots for a staff member, location, service, and date.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(AvailabilityResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AvailabilityResponse>> Get(
        long staffUserId,
        long locationId,
        long serviceId,
        [FromQuery] DateOnly date,
        [FromQuery] int slotIntervalMinutes = 15,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (staffUserId <= 0 ||
            locationId <= 0 ||
            serviceId <= 0 ||
            date == default ||
            date == DateOnly.MaxValue ||
            slotIntervalMinutes is < 5 or > 60)
        {
            return BadRequest();
        }

        var availability = await staffAvailabilityService.GetAsync(
            userId,
            organizationId,
            staffUserId,
            locationId,
            serviceId,
            date,
            slotIntervalMinutes,
            cancellationToken);

        return availability is null ? NotFound() : Ok(availability);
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
