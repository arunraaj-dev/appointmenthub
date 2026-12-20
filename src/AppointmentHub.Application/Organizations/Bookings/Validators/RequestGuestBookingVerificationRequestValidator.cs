using AppointmentHub.Application.Organizations.Bookings.DTOs;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Bookings.Validators;

public sealed class RequestGuestBookingVerificationRequestValidator
    : AbstractValidator<RequestGuestBookingVerificationRequest>
{
    public RequestGuestBookingVerificationRequestValidator()
    {
        RuleFor(request => request.StaffUserId).GreaterThan(0);
        RuleFor(request => request.LocationId).GreaterThan(0);
        RuleFor(request => request.ServiceId).GreaterThan(0);
        RuleFor(request => request.Date)
            .Must(date => date != default && date != DateOnly.MaxValue)
            .WithMessage("A valid appointment date is required.");
        RuleFor(request => request.StartsAt)
            .Must(time => time.Ticks % TimeSpan.TicksPerMinute == 0)
            .WithMessage("StartsAt must be on a whole minute.");
        RuleFor(request => request.CustomerName)
            .NotEmpty()
            .Must(name => !string.IsNullOrWhiteSpace(name))
            .MaximumLength(120);
        RuleFor(request => request.CustomerPhone)
            .NotEmpty()
            .Must(phone => !string.IsNullOrWhiteSpace(phone))
            .MaximumLength(32);
        RuleFor(request => request.CustomerEmail)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(254);
        RuleFor(request => request.Note).MaximumLength(500);
    }
}
