using AppointmentHub.Application.Organizations.Locations.DTOs;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Locations.Validators;

public sealed class CreateLocationRequestValidator : AbstractValidator<CreateLocationRequest>
{
    public CreateLocationRequestValidator()
    {
        RuleFor(request => request.LocationName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Location name is required.")
            .MaximumLength(120);

        RuleFor(request => request.AddressLine1)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Address line 1 is required.")
            .MaximumLength(200);

        RuleFor(request => request.AddressLine2)
            .MaximumLength(200);

        RuleFor(request => request.City)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("City is required.")
            .MaximumLength(100);

        RuleFor(request => request.Region)
            .MaximumLength(100);

        RuleFor(request => request.PostalCode)
            .MaximumLength(20);

        RuleFor(request => request.TimeZoneId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Time zone ID is required.")
            .MaximumLength(100);

        RuleFor(request => request.CountryCode)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Country code is required.")
            .Length(2);
    }
}
