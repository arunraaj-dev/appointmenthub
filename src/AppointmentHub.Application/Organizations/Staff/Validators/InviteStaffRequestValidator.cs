using AppointmentHub.Application.Organizations.Staff.DTOs;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Staff.Validators;

public sealed class InviteStaffRequestValidator : AbstractValidator<InviteStaffRequest>
{
    public InviteStaffRequestValidator()
    {
        RuleFor(request => request.DisplayName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(120);

        RuleFor(request => request.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(254);

        RuleFor(request => request.RoleCode)
            .NotEmpty()
            .Must(role => role is "Staff" or "Admin");

        RuleFor(request => request.LocationIds)
            .Must(ids => ids is null || ids.All(id => id > 0))
            .WithMessage("Location IDs must be positive.");

        RuleFor(request => request.LocationIds)
            .Must(ids => ids is null || ids.Distinct().Count() == ids.Count)
            .WithMessage("Location IDs must not contain duplicates.");
    }
}
