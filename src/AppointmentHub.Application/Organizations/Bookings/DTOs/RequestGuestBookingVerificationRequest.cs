namespace AppointmentHub.Application.Organizations.Bookings.DTOs;

/// <summary>Guest booking details awaiting email verification.</summary>
public sealed record RequestGuestBookingVerificationRequest
{
    /// <summary>Assigned staff member who will perform the service.</summary>
    public required long StaffUserId { get; init; }

    /// <summary>Location where the appointment takes place.</summary>
    public required long LocationId { get; init; }

    /// <summary>Active service offered at the selected location.</summary>
    public required long ServiceId { get; init; }

    /// <summary>Appointment date in the location's local calendar.</summary>
    public required DateOnly Date { get; init; }

    /// <summary>Appointment start time in the location's local timezone.</summary>
    public required TimeOnly StartsAt { get; init; }

    /// <summary>Guest's name.</summary>
    public required string CustomerName { get; init; }

    /// <summary>Guest's phone number.</summary>
    public required string CustomerPhone { get; init; }

    /// <summary>Email address that must be verified before an appointment is created.</summary>
    public required string CustomerEmail { get; init; }

    /// <summary>Optional booking note.</summary>
    public string? Note { get; init; }
}
