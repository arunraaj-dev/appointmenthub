namespace AppointmentHub.Application.Organizations.Staff.TimeOff.DTOs;

/// <summary>Creates full-day or single-day partial time off at an assigned location.</summary>
public sealed record CreateStaffTimeOffRequest
{
    /// <summary>First local calendar date of the absence, inclusive.</summary>
    public required DateOnly StartDate { get; init; }

    /// <summary>Last local calendar date of the absence, inclusive.</summary>
    public required DateOnly EndDate { get; init; }

    /// <summary>Optional local start time; both times must be provided for partial-day time off.</summary>
    public TimeOnly? StartTime { get; init; }

    /// <summary>Optional local end time; both times must be provided for partial-day time off.</summary>
    public TimeOnly? EndTime { get; init; }

    /// <summary>Reason code: Vacation, SickLeave, Personal, or Other.</summary>
    public required string ReasonCode { get; init; }

    /// <summary>Optional note for the organization's internal use.</summary>
    public string? Note { get; init; }
}
