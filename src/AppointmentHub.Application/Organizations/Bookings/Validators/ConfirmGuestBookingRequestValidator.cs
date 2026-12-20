using AppointmentHub.Application.Organizations.Bookings.DTOs;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Bookings.Validators;

public sealed class ConfirmGuestBookingRequestValidator
    : AbstractValidator<ConfirmGuestBookingRequest>
{
    public ConfirmGuestBookingRequestValidator()
    {
        RuleFor(request => request.Code)
            .NotEmpty()
            .Matches("^[0-9]{8}$");
    }
}
