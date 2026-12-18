using System.Globalization;
using AppointmentHub.Application.Organizations.Current.DTOs;
using AppointmentHub.Application.Organizations.Current.Services;
using AppointmentHub.Application.Organizations.BusinessHours.DTOs;
using AppointmentHub.Application.Organizations.BusinessHours.Services;
using AppointmentHub.Application.Organizations.Locations.DTOs;
using AppointmentHub.Application.Organizations.Locations.Services;
using AppointmentHub.Application.Organizations.Registration.DTOs;
using AppointmentHub.Application.Organizations.Registration.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppointmentHub.API.Controllers;

[ApiController]
[Route("api/organizations")]
public sealed class OrganizationsController : ControllerBase
{
    private readonly IOrganizationRegistrationService _registrationService;
    private readonly ICurrentOrganizationService _currentOrganizationService;
    private readonly IUpdateLocationBusinessHoursService _businessHoursService;
    private readonly IGetLocationBusinessHoursService _getBusinessHoursService;
    private readonly ILocationManagementService _locationManagementService;

    public OrganizationsController(
        IOrganizationRegistrationService registrationService,
        ICurrentOrganizationService currentOrganizationService,
        IUpdateLocationBusinessHoursService businessHoursService,
        IGetLocationBusinessHoursService getBusinessHoursService,
        ILocationManagementService locationManagementService)
    {
        _registrationService = registrationService;
        _currentOrganizationService = currentOrganizationService;
        _businessHoursService = businessHoursService;
        _getBusinessHoursService = getBusinessHoursService;
        _locationManagementService = locationManagementService;
    }

    /// <summary>Gets the authenticated user's active organization and locations.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(CurrentOrganizationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CurrentOrganizationResponse>> GetCurrent(
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        var organization = await _currentOrganizationService.GetAsync(
            userId,
            organizationId,
            cancellationToken);

        return organization is null ? NotFound() : Ok(organization);
    }

    /// <summary>Gets an active location in the authenticated organization.</summary>
    [HttpGet("me/locations/{locationId:long}")]
    [Authorize]
    [ProducesResponseType(typeof(LocationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LocationResponse>> GetLocation(
        long locationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (locationId <= 0)
        {
            return BadRequest();
        }

        var location = await _locationManagementService.GetAsync(
            userId,
            organizationId,
            locationId,
            cancellationToken);

        return location is null ? NotFound() : Ok(location);
    }

    /// <summary>Creates an additional location in the authenticated organization.</summary>
    [HttpPost("me/locations")]
    [Authorize(Roles = "Owner,Admin")]
    [ProducesResponseType(typeof(LocationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LocationResponse>> CreateLocation(
        [FromBody] CreateLocationRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        var location = await _locationManagementService.CreateAsync(
            userId,
            organizationId,
            request,
            cancellationToken);

        return location is null
            ? NotFound()
            : CreatedAtAction(nameof(GetLocation), new { locationId = location.LocationId }, location);
    }

    /// <summary>Gets all seven weekdays of an accessible location's business-hours schedule.</summary>
    [HttpGet("me/locations/{locationId:long}/business-hours")]
    [Authorize]
    [ProducesResponseType(typeof(LocationBusinessHoursResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LocationBusinessHoursResponse>> GetBusinessHours(
        long locationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (locationId <= 0)
        {
            return BadRequest();
        }

        var schedule = await _getBusinessHoursService.GetAsync(
            userId,
            organizationId,
            locationId,
            cancellationToken);

        return schedule is null ? NotFound() : Ok(schedule);
    }

    /// <summary>Replaces all seven days of a location's weekly business-hours schedule.</summary>
    [HttpPut("me/locations/{locationId:long}/business-hours")]
    [Authorize(Roles = "Owner,Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateBusinessHours(
        long locationId,
        [FromBody] UpdateLocationBusinessHoursRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetOrganizationContext(out var userId, out var organizationId))
        {
            return Unauthorized();
        }

        if (locationId <= 0)
        {
            return BadRequest();
        }

        var updated = await _businessHoursService.UpdateAsync(
            userId,
            organizationId,
            locationId,
            request,
            cancellationToken);

        return updated ? NoContent() : NotFound();
    }

    /// <summary>Registers an organization, its owner, and its default location.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(OrganizationRegistrationResult), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrganizationRegistrationResult>> Register(
        [FromBody] RegisterOrganizationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _registrationService.RegisterAsync(request, cancellationToken);
        return Created($"/api/organizations/{result.OrganizationId}", result);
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
