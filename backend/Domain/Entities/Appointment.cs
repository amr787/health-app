using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Represents a booking between a patient and doctor.
/// Tracks appointment status, queue position, and fees.
/// </summary>
public class Appointment
{
    /// <summary>
    /// Unique appointment identifier (Firestore document ID)
    /// </summary>
    public required string Id { get; set; }

    /// <summary>
    /// Doctor's Firebase UID (reference to doctor profile)
    /// </summary>
    public required string DoctorId { get; set; }

    /// <summary>
    /// Patient's Firebase UID (reference to patient profile)
    /// </summary>
    public required string PatientId { get; set; }

    /// <summary>
    /// Scheduled appointment date and time (UTC)
    /// </summary>
    public required DateTime AppointmentDateTime { get; set; }

    /// <summary>
    /// Position in doctor's queue for this appointment's date
    /// Calculated based on appointment creation order for that date
    /// Starts at 1 for first appointment of the day
    /// </summary>
    public required int QueueNumber { get; set; }

    /// <summary>
    /// Current status of the appointment
    /// PENDING: Booked, awaiting completion
    /// COMPLETED: Doctor finished the consultation
    /// NO_SHOW: Patient did not arrive
    /// CANCELLED: Appointment cancelled by either party
    /// </summary>
    public required AppointmentStatus Status { get; set; }

    /// <summary>
    /// Consultation fee copied from doctor's profile at booking time
    /// Prevents fee changes from affecting historical appointments
    /// </summary>
    public required decimal ConsultationFee { get; set; }

    /// <summary>
    /// Snapshot of patient data at the moment of booking. Used for audit/history.
    /// </summary>
    public PatientDataSnapshot? PatientData { get; set; }

    /// <summary>
    /// Redundant doctor information stored with appointment for easy access and
    /// to preserve values if doctor's profile changes later.
    /// </summary>
    public string? DoctorName { get; set; }
    public string? DoctorSpecialty { get; set; }
    public string? DoctorAddress { get; set; }
    /// <summary>Copy of the consultation fee at booking (same as ConsultationFee but named explicitly)
    /// </summary>
    public decimal FeeSnapshot { get; set; }

    /// <summary>
    /// Cancellation info (optional)
    /// </summary>
    public string? CancellationReason { get; set; }
    public string? CancelledBy { get; set; }

    /// <summary>
    /// Chronological log of actions taken on this appointment (status changes,
    /// cancellations, manual edits, etc.).
    /// </summary>
    public List<AppointmentAction> LastActionLog { get; set; } = new();

    /// <summary>
    /// When the appointment was booked (UTC)
    /// </summary>
    public required DateTime CreatedAt { get; set; }

    /// <summary>
    /// When the appointment details were last modified (UTC)
    /// Updated when status changes or cancellation reason added
    /// </summary>
    public required DateTime UpdatedAt { get; set; }
}
