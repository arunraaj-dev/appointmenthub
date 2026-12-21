using AppointmentHub.Application.Organizations.BusinessHours.DTOs;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.BusinessHours.Validators;

public sealed class LocationBusinessHoursIntervalRequestValidator
    : AbstractValidator<LocationBusinessHoursIntervalRequest>
{
    public LocationBusinessHoursIntervalRequestValidator()
    {
        RuleFor(interval => interval.ClosesAt)
            .Must((interval, closesAt) => closesAt > interval.OpensAt)
            .WithMessage("Closing time must be later than opening time; overnight intervals are not supported.");
    }
}
