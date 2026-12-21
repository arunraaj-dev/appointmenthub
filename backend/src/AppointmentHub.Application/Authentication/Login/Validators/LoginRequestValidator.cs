using AppointmentHub.Application.Authentication.Login.DTOs;
using FluentValidation;

namespace AppointmentHub.Application.Authentication.Login.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(request => request.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(254);

        RuleFor(request => request.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(128);

        RuleFor(request => request.OrganizationId)
            .GreaterThan(0)
            .When(request => request.OrganizationId.HasValue);
    }
}
