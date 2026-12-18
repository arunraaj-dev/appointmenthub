using AppointmentHub.Application.Organizations.Staff.TimeOff.DTOs;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Staff.TimeOff.Validators;

public sealed class CreateStaffTimeOffRequestValidator
    : AbstractValidator<CreateStaffTimeOffRequest>
{
    private static readonly string[] ReasonCodes =
    [
        "Vacation",
        "SickLeave",
        "Personal",
        "Other"
    ];

    public CreateStaffTimeOffRequestValidator()
    {
        RuleFor(request => request.EndDate)
            .GreaterThanOrEqualTo(request => request.StartDate)
            .WithMessage("EndDate must be on or after StartDate.");

        RuleFor(request => request.EndTime)
            .Must((request, endTime) =>
                request.StartTime.HasValue == endTime.HasValue)
            .WithMessage("Provide both StartTime and EndTime for partial-day time off.")
            .Must((request, endTime) =>
                !endTime.HasValue || request.StartDate == request.EndDate)
            .WithMessage("Partial-day time off must start and end on the same date.")
            .Must((request, endTime) =>
                !endTime.HasValue || request.StartTime < endTime)
            .WithMessage("EndTime must be later than StartTime.");

        RuleFor(request => request.ReasonCode)
            .Must(reasonCode => ReasonCodes.Contains(reasonCode, StringComparer.Ordinal))
            .WithMessage("ReasonCode must be Vacation, SickLeave, Personal, or Other.");

        RuleFor(request => request.Note)
            .MaximumLength(500);
    }
}
