using AppointmentHub.Application.Organizations.Services.DTOs;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Services.Validators;

public sealed class UpdateServiceRequestValidator : AbstractValidator<UpdateServiceRequest>
{
    public UpdateServiceRequestValidator()
    {
        RuleFor(request => request.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Service name is required.")
            .MaximumLength(120);

        RuleFor(request => request.Description)
            .MaximumLength(500);
    }
}
