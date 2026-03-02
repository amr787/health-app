namespace Domain.Entities;

/// <summary>
/// Patient rating for a completed appointment
/// </summary>
public class Rating
{
    public required string Id { get; set; }
    public required string DoctorId { get; set; }
    public required string PatientId { get; set; }
    public required string AppointmentId { get; set; }
    public required int Score { get; set; } // 1-5
    public string? Comment { get; set; }
    public required DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
