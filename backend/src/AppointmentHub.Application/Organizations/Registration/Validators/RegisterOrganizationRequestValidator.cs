using FluentValidation;
using AppointmentHub.Application.Organizations.Registration.DTOs;

namespace AppointmentHub.Application.Organizations.Registration.Validators;

public sealed class RegisterOrganizationRequestValidator
    : AbstractValidator<RegisterOrganizationRequest>
{
    public RegisterOrganizationRequestValidator()
    {
        RuleFor(request => request.DisplayName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Display name is required.")
            .MaximumLength(120);

        RuleFor(request => request.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Email is required.")
            .EmailAddress()
            .MaximumLength(254);

        RuleFor(request => request.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Password is required.")
            .MinimumLength(12)
            .WithMessage("Password must be at least 12 characters.")
            .MaximumLength(128);

        RuleFor(request => request.OrganizationName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Organization name is required.")
            .MaximumLength(160);

        RuleFor(request => request.BusinessType)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Business type is required.")
            .MaximumLength(80);

        RuleFor(request => request.ContactEmail)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Contact email is required.")
            .EmailAddress()
            .MaximumLength(254);

        RuleFor(request => request.ContactPhone)
            .MaximumLength(32);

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
