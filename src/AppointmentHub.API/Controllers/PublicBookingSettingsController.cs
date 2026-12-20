using System.Globalization;
using AppointmentHub.Application.Organizations.Bookings.DTOs;
using AppointmentHub.Application.Organizations.Bookings.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppointmentHub.API.Controllers;

[ApiController]
[Route("api/organizations/me/public-booking")]
[Authorize(Roles = "Owner,Admin")]
public sealed class PublicBookingSettingsController(
    IPublicBookingService publicBookingService)
    : ControllerBase
{
    /// <summary>Gets the organization's public booking slug and enabled state.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PublicBookingSettingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublicBookingSettingsResponse>> Get(
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        var settings = await publicBookingService.GetSettingsAsync(
            userId,
            organizationId,
            cancellationToken);

        return settings is null ? NotFound() : Ok(settings);
    }

    /// <summary>Enables or disables public guest booking for the organization.</summary>
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetEnabled(
        [FromBody] UpdatePublicBookingSettingsRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        var updated = await publicBookingService.SetEnabledAsync(
            userId,
            organizationId,
            request.IsEnabled,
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
