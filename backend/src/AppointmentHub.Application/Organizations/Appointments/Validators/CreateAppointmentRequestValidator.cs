using AppointmentHub.Application.Organizations.Appointments.DTOs;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Appointments.Validators;

public sealed class CreateAppointmentRequestValidator
    : AbstractValidator<CreateAppointmentRequest>
{
    public CreateAppointmentRequestValidator()
    {
        RuleFor(request => request.StaffUserId)
            .GreaterThan(0);

        RuleFor(request => request.LocationId)
            .GreaterThan(0);

        RuleFor(request => request.ServiceId)
            .GreaterThan(0);

        RuleFor(request => request.Date)
            .Must(date => date != default)
            .WithMessage("Date is required.");

        RuleFor(request => request.StartsAt)
            .Must(startsAt => startsAt.Ticks % TimeSpan.TicksPerMinute == 0)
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
            .EmailAddress()
            .When(request => !string.IsNullOrWhiteSpace(request.CustomerEmail))
            .MaximumLength(254);

        RuleFor(request => request.Note)
            .MaximumLength(500);
    }
}
