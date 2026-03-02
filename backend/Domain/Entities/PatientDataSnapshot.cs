namespace Domain.Entities;

/// <summary>
/// A lightweight snapshot of patient information stored with an appointment.
/// Reflects the patient's details at the time the booking was made.
/// </summary>
public class PatientDataSnapshot
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string BloodType { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    // additional fields can be added in the future if desired
}