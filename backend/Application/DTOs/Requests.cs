using Domain.Entities;

namespace Application.DTOs;

/// <summary>
/// Request to register a new patient
/// </summary>
public record RegisterPatientRequest(
    /// <summary>Email address - must be unique</summary>
    string Email,

    /// <summary>Password - minimum 6 characters</summary>
    string Password,

    /// <summary>Patient's full name</summary>
    string Name,

    /// <summary>Patient's phone number</summary>
    string Phone,

    /// <summary>Patient's blood type (e.g., "A+", "O-")</summary>
    string BloodType,

    /// <summary>Patient's date of birth</summary>
    DateTime DateOfBirth
);

/// <summary>
/// Request to register a new doctor
/// </summary>
public record RegisterDoctorRequest(
    /// <summary>Email address - must be unique</summary>
    string Email,

    /// <summary>Password - minimum 6 characters</summary>
    string Password,

    /// <summary>Doctor's full name</summary>
    string Name,

    /// <summary>Doctor's phone number</summary>
    string Phone,

    /// <summary>Medical specialty (e.g., "Cardiology")</summary>
    string Specialty,

    /// <summary>Clinic physical address</summary>
    string ClinicAddress,

    /// <summary>Consultation fee in Egyptian Pounds</summary>
    decimal ConsultationFee
);

/// <summary>
/// Request for testing login functionality
/// </summary>
public record LoginRequest(
    /// <summary>User's email address</summary>
    string Email,

    /// <summary>User's password</summary>
    string Password
);
/// <summary>
/// Request to update patient profile
/// </summary>
public record UpdatePatientRequest(
    /// <summary>Patient's full name</summary>
    string Name,

    /// <summary>Patient's phone number</summary>
    string Phone,

    /// <summary>Patient's blood type</summary>
    string BloodType,

    /// <summary>Patient's date of birth</summary>
    DateTime DateOfBirth
);

/// <summary>
/// Request to update patient medical history
/// </summary>
public record UpdateMedicalHistoryRequest(
    /// <summary>Medical history notes (optional)</summary>
    string? MedicalHistory
);

/// <summary>
/// Request to update doctor profile
/// </summary>
public record UpdateDoctorProfileRequest(
    /// <summary>Doctor's full name</summary>
    string Name,

    /// <summary>Doctor's phone number</summary>
    string Phone,

    /// <summary>Clinic physical address</summary>
    string ClinicAddress,

    /// <summary>Consultation fee in Egyptian Pounds</summary>
    decimal ConsultationFee
);

public record UpdateDoctorScheduleRequest(
    ScheduleData Schedule
);

/// <summary>
/// Request to toggle doctor's accepting appointments status
/// </summary>
public record ToggleAcceptingAppointmentsRequest(
    /// <summary>Whether doctor is accepting appointments</summary>
    bool AcceptingAppointments
);

/// <summary>
/// Request to check available appointment slots for a specific doctor and date
/// </summary>
public record CheckAvailableSlotsRequest(
    /// <summary>Doctor's Firebase UID</summary>
    string DoctorId,

    /// <summary>Desired appointment date (must be today or future, within 30 days)</summary>
    DateTime AppointmentDate
);

/// <summary>
/// Request to book an appointment
/// </summary>
public record BookAppointmentRequest(
    /// <summary>Doctor's Firebase UID</summary>
    string DoctorId,

    /// <summary>Desired appointment date (today or future, within 30 days)</summary>
    DateTime AppointmentDate
);

/// <summary>
/// Request to update doctor's appointment capacity for a specific day
/// Updates only the capacity field, preserving other schedule properties (hours, open status)
/// </summary>
public record UpdateDoctorCapacityRequest(
    /// <summary>Day name (e.g., "Monday", "Tuesday", etc.) - must match existing schedule day</summary>
    string DayName,

    /// <summary>New capacity (must be >= number of existing appointments for that day)</summary>
    int Capacity
);

/// <summary>
/// Request to cancel an appointment
/// Can be used by both patient and doctor - role determines authorization
/// </summary>
public record CancelAppointmentRequest(
    /// <summary>The appointment ID to cancel</summary>
    string AppointmentId,

    /// <summary>Reason for cancellation (e.g., "Emergency", "Doctor unavailable", "Changed mind")</summary>
    string CancellationReason
);

/// <summary>
/// Request to update appointment status (doctor only)
/// Used to mark appointments as COMPLETED or NO_SHOW
/// </summary>
public record UpdateAppointmentStatusRequest(
    /// <summary>The appointment ID to update</summary>
    string AppointmentId,

    /// <summary>New status: "COMPLETED" or "NO_SHOW"</summary>
    string NewStatus
);

/// <summary>
/// Request to rate a completed appointment
/// </summary>
public record RateAppointmentRequest(
    /// <summary>Rating score (1-5)</summary>
    int Score,

    /// <summary>Optional review comment</summary>
    string? Comment
);

