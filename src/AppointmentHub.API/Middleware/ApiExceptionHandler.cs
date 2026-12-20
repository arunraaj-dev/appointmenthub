using AppointmentHub.Application.Organizations.Registration.Exceptions;
using AppointmentHub.Application.Authentication.Login.Exceptions;
using AppointmentHub.Application.Organizations.Staff.TimeOff.Exceptions;
using AppointmentHub.Application.Organizations.Appointments.Exceptions;
using AppointmentHub.Application.Organizations.Bookings.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AppointmentHub.API.Middleware;

public sealed class ApiExceptionHandler(
    ILogger<ApiExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ProblemDetails problemDetails;

        if (exception is InvalidLoginCredentialsException)
        {
            logger.LogWarning(
                "Authentication failed at {Path}.",
                httpContext.Request.Path);

            problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = "The email or password is incorrect.",
                Instance = httpContext.Request.Path
            };
            httpContext.Response.Headers.WWWAuthenticate = "Bearer";
        }
        else if (exception is OrganizationSelectionRequiredException)
        {
            problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Organization selection required",
                Detail = "Provide an OrganizationId when the account belongs to multiple organizations.",
                Instance = httpContext.Request.Path
            };
        }
        else if (exception is EmailAlreadyRegisteredException)
        {
            logger.LogWarning(
                "Organization registration conflict at {Path}.",
                httpContext.Request.Path);

            problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflict",
                Detail = "An account with this email already exists.",
                Instance = httpContext.Request.Path
            };
        }
        else if (exception is StaffTimeOffConflictException)
        {
            logger.LogInformation(
                "Staff time-off conflict at {Path}.",
                httpContext.Request.Path);

            problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflict",
                Detail = "This time off overlaps an existing active entry.",
                Instance = httpContext.Request.Path
            };
        }
        else if (exception is AppointmentConflictException)
        {
            logger.LogInformation(
                "Appointment conflict at {Path}.",
                httpContext.Request.Path);

            problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflict",
                Detail = "The requested appointment slot is no longer available.",
                Instance = httpContext.Request.Path
            };
        }
        else if (exception is AppointmentStatusConflictException)
        {
            logger.LogInformation(
                "Appointment status transition conflict at {Path}.",
                httpContext.Request.Path);

            problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflict",
                Detail = "Only scheduled appointments can change status.",
                Instance = httpContext.Request.Path
            };
        }
        else if (exception is GuestBookingRateLimitException)
        {
            logger.LogInformation(
                "Guest booking verification rate limit reached at {Path}.",
                httpContext.Request.Path);

            problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Too Many Requests",
                Detail = "Too many verification codes were requested. Try again later.",
                Instance = httpContext.Request.Path
            };
        }
        else if (exception is GuestBookingCodeException)
        {
            logger.LogInformation(
                "Guest booking verification code rejected at {Path}.",
                httpContext.Request.Path);

            problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid verification code",
                Detail = "The verification code is incorrect or has exceeded the allowed attempts.",
                Instance = httpContext.Request.Path
            };
        }
        else if (exception is GuestBookingEmailNotConfiguredException)
        {
            logger.LogError(
                "Guest booking email delivery is not configured for {Path}.",
                httpContext.Request.Path);

            problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Service Unavailable",
                Detail = "Guest booking email verification is temporarily unavailable.",
                Instance = httpContext.Request.Path
            };
        }
        else if (exception is ValidationException validationException)
        {
            logger.LogInformation(
                "Request validation failed at {Path}.",
                httpContext.Request.Path);

            var errors = validationException.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.ErrorMessage).ToArray());

            problemDetails = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred.",
                Instance = httpContext.Request.Path
            };
        }
        else
        {
            return false;
        }

        httpContext.Response.StatusCode = problemDetails.Status!.Value;

        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails
        });
        return true;
    }
}
