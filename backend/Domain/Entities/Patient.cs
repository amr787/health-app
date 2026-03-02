using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Represents a patient user in the system.
/// Patients can search for doctors and book appointments.
/// </summary>
public class Patient : User
{
    /// <summary>
    /// Patient's blood type (e.g., "A+", "O-", "AB")
    /// </summary>
    public required string BloodType { get; set; }

    /// <summary>
    /// Patient's date of birth
    /// </summary>
    public required DateTime DateOfBirth { get; set; }

    /// <summary>
    /// Optional medical history notes provided by patient
    /// </summary>
    public string? MedicalHistory { get; set; }

    /// <summary>
    /// Patient role - always Patient for this entity
    /// </summary>
    public override UserRole Role => UserRole.Patient;
}
