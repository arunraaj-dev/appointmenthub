using AppointmentHub.Application.Organizations.Staff.DTOs;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Staff.Validators;

public sealed class AcceptStaffInvitationRequestValidator
    : AbstractValidator<AcceptStaffInvitationRequest>
{
    public AcceptStaffInvitationRequestValidator()
    {
        RuleFor(request => request.Token)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Length(64)
            .Must(token => token.All(character =>
                char.IsAsciiHexDigit(character)));

        RuleFor(request => request.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MinimumLength(12)
            .MaximumLength(128);
    }
}
