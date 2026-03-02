using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Represents a doctor user in the system.
/// Doctors set schedules and manage appointments.
/// </summary>
public class Doctor : User
{
    /// <summary>
    /// Doctor's medical specialty (e.g., "Cardiology", "Pediatrics")
    /// </summary>
    public required string Specialty { get; set; }

    /// <summary>
    /// Physical address of the clinic
    /// </summary>
    public required string ClinicAddress { get; set; }

    /// <summary>
    /// Consultation fee in Egyptian Pounds (EGP)
    /// </summary>
    public required decimal ConsultationFee { get; set; }

    /// <summary>
    /// Doctor's weekly operating schedule
    /// Dictionary with day names (Monday-Sunday) as keys and ScheduleDayInfo as values
    /// Automatically serialized to nested map in Firestore
    /// </summary>
    public required ScheduleData Schedule { get; set; }

    /// <summary>
    /// Average patient rating (0-5)
    /// Calculated field from reviews sub-collection
    /// Initialized to 0 at registration
    /// </summary>
    public decimal RatingScore { get; set; } = 0;

    /// <summary>
    /// Total number of ratings received
    /// Initialized to 0 at registration
    /// </summary>
    public int TotalRatings { get; set; } = 0;

    /// <summary>
    /// Whether the doctor is currently accepting new appointments
    /// Initialized to false at registration (doctor is hidden until toggled ON)
    /// </summary>
    public bool AcceptingAppointments { get; set; } = false;

    /// <summary>
    /// Doctor role - always Doctor for this entity
    /// </summary>
    public override UserRole Role => UserRole.Doctor;
}
