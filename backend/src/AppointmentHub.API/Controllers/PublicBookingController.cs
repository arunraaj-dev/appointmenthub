using System.Globalization;
using AppointmentHub.Application.Organizations.Appointments.DTOs;
using AppointmentHub.Application.Organizations.Bookings.DTOs;
using AppointmentHub.Application.Organizations.Bookings.Services;
using AppointmentHub.Application.Organizations.Staff.Availability.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AppointmentHub.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/public/organizations/{publicSlug}/booking")]
public sealed class PublicBookingController(IPublicBookingService publicBookingService)
    : ControllerBase
{
    /// <summary>Lists active public locations, services, offers, and assigned staff.</summary>
    [HttpGet("options")]
    [EnableRateLimiting("PublicBookingRead")]
    [ProducesResponseType(typeof(IReadOnlyList<PublicBookingOptionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<IReadOnlyList<PublicBookingOptionResponse>>> GetOptions(
        string publicSlug,
        CancellationToken cancellationToken)
    {
        if (!IsValidPublicSlug(publicSlug))
        {
            return BadRequest();
        }

        var options = await publicBookingService.GetOptionsAsync(publicSlug, cancellationToken);
        return options is null ? NotFound() : Ok(options);
    }

    /// <summary>Gets public available slots for one staff member, service, and location.</summary>
    [HttpGet("availability")]
    [EnableRateLimiting("PublicBookingRead")]
    [ProducesResponseType(typeof(AvailabilityResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AvailabilityResponse>> GetAvailability(
        string publicSlug,
        [FromQuery] long staffUserId,
        [FromQuery] long locationId,
        [FromQuery] long serviceId,
        [FromQuery] DateOnly date,
        [FromQuery] int slotIntervalMinutes = 15,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidPublicSlug(publicSlug) ||
            staffUserId <= 0 ||
            locationId <= 0 ||
            serviceId <= 0 ||
            date == default ||
            date == DateOnly.MaxValue ||
            slotIntervalMinutes is < 5 or > 60)
        {
            return BadRequest();
        }

        var availability = await publicBookingService.GetAvailabilityAsync(
            publicSlug,
            staffUserId,
            locationId,
            serviceId,
            date,
            slotIntervalMinutes,
            cancellationToken);

        return availability is null ? NotFound() : Ok(availability);
    }

    /// <summary>Sends an email verification code before creating a guest appointment.</summary>
    [HttpPost("verifications")]
    [EnableRateLimiting("GuestBookingWrite")]
    [ProducesResponseType(typeof(GuestBookingVerificationResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<GuestBookingVerificationResponse>> RequestVerification(
        string publicSlug,
        [FromBody] RequestGuestBookingVerificationRequest request,
        CancellationToken cancellationToken)
    {
        if (!IsValidPublicSlug(publicSlug))
        {
            return BadRequest();
        }

        var verification = await publicBookingService.RequestVerificationAsync(
            publicSlug,
            request,
            cancellationToken);

        return verification is null ? NotFound() : Accepted(verification);
    }

    /// <summary>Verifies the guest email code and creates a scheduled appointment.</summary>
    [HttpPost("verifications/{verificationId:guid}/confirm")]
    [EnableRateLimiting("GuestBookingWrite")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AppointmentResponse>> ConfirmVerification(
        string publicSlug,
        Guid verificationId,
        [FromBody] ConfirmGuestBookingRequest request,
        CancellationToken cancellationToken)
    {
        if (!IsValidPublicSlug(publicSlug) || verificationId == Guid.Empty)
        {
            return BadRequest();
        }

        var appointment = await publicBookingService.ConfirmVerificationAsync(
            publicSlug,
            verificationId,
            request,
            cancellationToken);

        return appointment is null ? NotFound() : Ok(appointment);
    }

    private static bool IsValidPublicSlug(string publicSlug) =>
        !string.IsNullOrWhiteSpace(publicSlug) &&
        publicSlug.Length <= 32 &&
        publicSlug.StartsWith("org-", StringComparison.Ordinal) &&
        long.TryParse(
            publicSlug.AsSpan(4),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var organizationId) &&
        organizationId > 0;
}
