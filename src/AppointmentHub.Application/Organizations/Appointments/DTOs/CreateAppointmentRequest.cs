namespace AppointmentHub.Application.Organizations.Appointments.DTOs;

/// <summary>Creates a staff appointment using the service offer configured at its location.</summary>
public sealed record CreateAppointmentRequest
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

    /// <summary>Customer name recorded by the manager.</summary>
    public required string CustomerName { get; init; }

    /// <summary>Customer phone number.</summary>
    public required string CustomerPhone { get; init; }

    /// <summary>Optional customer email address.</summary>
    public string? CustomerEmail { get; init; }

    /// <summary>Optional internal note, limited to 500 characters.</summary>
    public string? Note { get; init; }
}
