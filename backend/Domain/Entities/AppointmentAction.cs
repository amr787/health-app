namespace Domain.Entities;

/// <summary>
/// Represents a single action taken on an appointment (status change, cancellation, etc.).
/// Stored as a log inside the appointment document for auditing purposes.
/// </summary>
public class AppointmentAction
{
    /// <summary>ISO UTC timestamp when the action occurred</summary>
    public DateTime Timestamp { get; set; }

    /// <summary>Short description of the action, e.g. "Booked", "Cancelled"</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>Identifier of the user who performed the action (doctor/patient/system)</summary>
    public string PerformedBy { get; set; } = string.Empty;
}