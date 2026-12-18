using AppointmentHub.Application.Organizations.Services.DTOs;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Services.Validators;

public sealed class SetServiceLocationOfferRequestValidator
    : AbstractValidator<SetServiceLocationOfferRequest>
{
    public SetServiceLocationOfferRequestValidator()
    {
        RuleFor(request => request.DurationMinutes)
            .InclusiveBetween(1, 1440);

        RuleFor(request => request.Price)
            .InclusiveBetween(0m, 99_999_999.99m)
            .Must(price => decimal.Round(price, 2) == price)
            .WithMessage("Price must have no more than two decimal places.");
    }
}
