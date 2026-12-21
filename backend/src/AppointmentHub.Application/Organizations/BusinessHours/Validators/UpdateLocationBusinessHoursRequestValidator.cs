using AppointmentHub.Application.Organizations.BusinessHours.DTOs;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.BusinessHours.Validators;

public sealed class UpdateLocationBusinessHoursRequestValidator
    : AbstractValidator<UpdateLocationBusinessHoursRequest>
{
    public UpdateLocationBusinessHoursRequestValidator()
    {
        RuleFor(request => request.Days)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(ContainsEveryWeekdayExactlyOnce)
            .WithMessage("Provide each ISO-8601 weekday exactly once (Monday=1 through Sunday=7).");

        RuleForEach(request => request.Days)
            .NotNull()
            .SetValidator(new LocationBusinessHoursDayRequestValidator());
    }

    private static bool ContainsEveryWeekdayExactlyOnce(
        IReadOnlyList<LocationBusinessHoursDayRequest>? days) =>
        days is not null &&
        days.Count == 7 &&
        !days.Any(day => day is null) &&
        days.Select(day => day.DayOfWeek)
            .Order()
            .SequenceEqual(Enumerable.Range(1, 7));
}
