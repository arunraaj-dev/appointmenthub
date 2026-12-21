using AppointmentHub.Application.Organizations.Staff.Schedules.DTOs;
using FluentValidation;

namespace AppointmentHub.Application.Organizations.Staff.Schedules.Validators;

public sealed class ReplaceStaffWeeklyScheduleRequestValidator
    : AbstractValidator<ReplaceStaffWeeklyScheduleRequest>
{
    public ReplaceStaffWeeklyScheduleRequestValidator()
    {
        RuleFor(request => request.Days)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(ContainsEveryWeekdayExactlyOnce)
            .WithMessage("Provide each ISO-8601 weekday exactly once (Monday=1 through Sunday=7).");

        RuleForEach(request => request.Days)
            .NotNull()
            .ChildRules(day =>
            {
                day.RuleFor(value => value.DayOfWeek)
                    .InclusiveBetween(1, 7)
                    .WithMessage("DayOfWeek must use ISO-8601 numbering: Monday=1 through Sunday=7.");

                day.RuleFor(value => value.Intervals)
                    .Cascade(CascadeMode.Stop)
                    .NotNull()
                    .Must(intervals => intervals.Count <= byte.MaxValue)
                    .WithMessage("A day cannot contain more than 255 work intervals.")
                    .Must(HaveNoOverlaps)
                    .WithMessage("Work intervals on the same day must not overlap.");

                day.RuleForEach(value => value.Intervals)
                    .NotNull()
                    .ChildRules(interval =>
                    {
                        interval.RuleFor(value => value.ClosesAt)
                            .Must((request, closesAt) => closesAt > request.OpensAt)
                            .WithMessage(
                                "Closing time must be later than opening time; overnight intervals are not supported.");
                    });
            });
    }

    private static bool ContainsEveryWeekdayExactlyOnce(
        IReadOnlyList<StaffWorkScheduleDayRequest>? days) =>
        days is not null &&
        days.Count == 7 &&
        !days.Any(day => day is null) &&
        days.Select(day => day.DayOfWeek)
            .Order()
            .SequenceEqual(Enumerable.Range(1, 7));

    private static bool HaveNoOverlaps(
        IReadOnlyList<StaffWorkScheduleIntervalRequest>? intervals)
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
