namespace AppointmentHub.Application.Organizations.Staff.Availability.DTOs;

/// <summary>Available appointment slots for one staff member, location, service, and local date.</summary>
public sealed record AvailabilityResponse(
    long StaffUserId,
    long LocationId,
    long ServiceId,
    string ServiceName,
    string LocationTimeZoneId,
    DateOnly Date,
    int DurationMinutes,
    IReadOnlyList<AvailabilitySlotResponse> Slots);

/// <summary>One available local wall-clock appointment interval.</summary>
public sealed record AvailabilitySlotResponse(
    TimeOnly StartsAt,
    TimeOnly EndsAt);
