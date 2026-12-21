using AppointmentHub.Application.Organizations.BusinessHours.DTOs;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.BusinessHours.Validators;

public sealed class LocationBusinessHoursDayRequestValidator
    : AbstractValidator<LocationBusinessHoursDayRequest>
{
    public LocationBusinessHoursDayRequestValidator()
    {
        RuleFor(day => day.DayOfWeek)
            .InclusiveBetween(1, 7)
            .WithMessage("DayOfWeek must use ISO-8601 numbering: Monday=1 through Sunday=7.");

        RuleFor(day => day.Intervals)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(intervals => intervals.Count <= byte.MaxValue)
            .WithMessage("A day cannot contain more than 255 intervals.")
            .Must(HaveNoOverlaps)
            .WithMessage("Business-hour intervals on the same day must not overlap.");

        RuleForEach(day => day.Intervals)
            .NotNull()
            .SetValidator(new LocationBusinessHoursIntervalRequestValidator());
    }

    private static bool HaveNoOverlaps(
        IReadOnlyList<LocationBusinessHoursIntervalRequest>? intervals)
    {
        if (intervals is null || intervals.Any(interval => interval is null))
        {
            return false;
        }

        var ordered = intervals.OrderBy(interval => interval.OpensAt).ToArray();
        for (var index = 1; index < ordered.Length; index++)
        {
            if (ordered[index].OpensAt < ordered[index - 1].ClosesAt)
            {
                return false;
            }
        }

        return true;
    }
}
