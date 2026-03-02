using Domain.Entities;

namespace Application.DTOs;

/// <summary>
/// Response after successful user registration
/// </summary>
public record RegisterResponse(
    /// <summary>Firebase UID assigned to the user</summary>
    string Id,

    /// <summary>User's email address</summary>
    string Email,

    /// <summary>Success message</summary>
    string Message = "Registration successful"
);

/// <summary>
/// Response for login operation (testing only)
/// </summary>
public record LoginResponse(
    /// <summary>JWT token for subsequent API calls</summary>
    string Token,

    /// <summary>User's Firebase UID</summary>
    string Id,

    /// <summary>User's role: "patient" or "doctor"</summary>
    string Role,

    /// <summary>User's email address</summary>
    string Email
);

/// <summary>
/// Response for token verification (testing only)
/// </summary>
public record VerifyTokenResponse(
    /// <summary>Whether the token is valid</summary>
    bool Valid,

    /// <summary>Role from token claims</summary>
    string? Role,

    /// <summary>User ID from token claims</summary>
    string? UserId,

    /// <summary>Email from token claims</summary>
    string? Email
);

/// <summary>
/// Generic error response
/// </summary>
public record ErrorResponse(
    /// <summary>False indicating error</summary>
    bool Success,

    /// <summary>Descriptive error message</summary>
    string Message
);
/// <summary>
/// Response for patient profile retrieval
/// </summary>
public record PatientProfileResponse(
    /// <summary>Patient's Firebase UID</summary>
    string Id,

    /// <summary>Patient's email address</summary>
    string Email,

    /// <summary>Patient's full name</summary>
    string Name,

    /// <summary>Patient's phone number</summary>
    string Phone,

    /// <summary>Patient's blood type</summary>
    string BloodType,

    /// <summary>Patient's date of birth</summary>
    DateTime DateOfBirth,

    /// <summary>Patient's medical history notes</summary>
    string? MedicalHistory,

    /// <summary>Account creation timestamp</summary>
    DateTime CreatedAt,

    /// <summary>Last profile update timestamp</summary>
    DateTime UpdatedAt
);

/// <summary>
/// Response for doctor profile retrieval
/// </summary>

public record DoctorProfileResponse(
    /// <summary>Doctor's Firebase UID</summary>
    string Id,

    /// <summary>Doctor's email address</summary>
    string Email,

    /// <summary>Doctor's full name</summary>
    string Name,

    /// <summary>Doctor's phone number</summary>
    string Phone,

    /// <summary>Medical specialty</summary>
    string Specialty,

    /// <summary>Clinic physical address</summary>
    string ClinicAddress,

    /// <summary>Consultation fee in Egyptian Pounds</summary>
    decimal ConsultationFee,

    /// <summary>Doctor's schedule (structured object)</summary>
    ScheduleData Schedule,

    /// <summary>Whether doctor is currently accepting appointments</summary>
    bool AcceptingAppointments,

    /// <summary>Average rating score</summary>
    decimal RatingScore,

    /// <summary>Total number of ratings</summary>
    int TotalRatings,

    /// <summary>Account creation timestamp</summary>
    DateTime CreatedAt,

    /// <summary>Last profile update timestamp</summary>
    DateTime UpdatedAt
);

/// <summary>
/// Response for accepting appointments toggle
/// </summary>
public record AcceptingAppointmentsResponse(
    /// <summary>Doctor's Firebase UID</summary>
    string Id,

    /// <summary>Updated accepting appointments status</summary>
    bool AcceptingAppointments,

    /// <summary>Timestamp of update</summary>
    DateTime UpdatedAt
);

/// <summary>
/// Response for doctor search results (patient discovery)
/// Returns essential doctor information without sensitive data
/// </summary>
public record DoctorSearchResponse(
    /// <summary>Doctor's Firebase UID</summary>
    string Id,

    /// <summary>Doctor's full name</summary>
    string Name,

    /// <summary>Medical specialty</summary>
    string Specialty,

    /// <summary>Clinic physical address</summary>
    string ClinicAddress,

    /// <summary>Consultation fee in Egyptian Pounds</summary>
    decimal ConsultationFee,

    /// <summary>Average rating score (0-5)</summary>
    decimal RatingScore,

    /// <summary>Total number of ratings received</summary>
    int TotalRatings
);

/// <summary>
/// Response for doctor detail view (patient viewing a specific doctor's public profile).
/// Kept separate from DoctorSearchResponse for independent future expansion.
/// Does NOT include: phone, email, schedule, acceptingAppointments (internal fields).
/// </summary>
public record DoctorDetailResponse(
    /// <summary>Doctor's Firebase UID</summary>
    string Id,

    /// <summary>Doctor's full name</summary>
    string Name,

    /// <summary>Medical specialty</summary>
    string Specialty,

    /// <summary>Clinic physical address</summary>
    string ClinicAddress,

    /// <summary>Consultation fee in Egyptian Pounds</summary>
    decimal ConsultationFee,

    /// <summary>Average rating score (0-5)</summary>
    decimal RatingScore,

    /// <summary>Total number of ratings received</summary>
    int TotalRatings
);
/// <summary>
/// Single available appointment slot
/// </summary>
public record AvailableSlot(
    /// <summary>Slot start time in HH:MM format (e.g., "09:00")</summary>
    string SlotTime,

    /// <summary>Whether this slot is available (based on remaining capacity)</summary>
    bool IsAvailable,

    /// <summary>Remaining daily capacity after this time
    /// Shows how many more appointments can be booked for this doctor on this day</summary>
    int RemainingCapacityForDay
);

/// <summary>
/// Response containing all available appointment slots for a doctor on a specific date
/// </summary>
public record AvailableSlotsResponse(
    /// <summary>Doctor's Firebase UID</summary>
    string DoctorId,

    /// <summary>Doctor's full name</summary>
    string DoctorName,

    /// <summary>Appointment date requested</summary>
    DateTime AppointmentDate,

    /// <summary>Day of week name (e.g., "Monday")</summary>
    string DayOfWeek,

    /// <summary>Daily capacity for this day</summary>
    int DailyCapacity,

    /// <summary>Number of appointments already booked for this day</summary>
    int BookedCount,

    /// <summary>Total remaining slots available for this day</summary>
    int TotalRemainingCapacity,

    /// <summary>List of hourly slots available</summary>
    List<AvailableSlot> AvailableSlots
);

/// <summary>
/// Response after successful appointment booking
/// </summary>
public record BookAppointmentResponse(
    /// <summary>Appointment's Firestore document ID</summary>
    string AppointmentId,

    /// <summary>Doctor's Firebase UID</summary>
    string DoctorId,

    /// <summary>Doctor's full name</summary>
    string DoctorName,

    /// <summary>Doctor's medical specialty</summary>
    string DoctorSpecialty,

    /// <summary>Doctor's clinic address</summary>
    string ClinicAddress,

    /// <summary>Patient's Firebase UID</summary>
    string PatientId,

    /// <summary>Appointment scheduled date and time</summary>
    DateTime AppointmentDateTime,

    /// <summary>Position in doctor's queue for this date</summary>
    int QueueNumber,

    /// <summary>Consultation fee charged</summary>
    decimal ConsultationFee,

    /// <summary>Appointment status (PENDING, COMPLETED, NO_SHOW, CANCELLED)</summary>
    string Status,

    /// <summary>Timestamp when appointment was created</summary>
    DateTime CreatedAt,

    /// <summary>Cancellation reason (if status is CANCELLED)</summary>
    string? CancellationReason = null,

    /// <summary>Who cancelled the appointment (format: "patient:{id}" or "doctor:{id}")</summary>
    string? CancelledBy = null
);

/// <summary>
/// Response for a single appointment in a list view
/// Used for upcoming appointments and history
/// </summary>
public record AppointmentListItemResponse(
    /// <summary>Appointment's Firestore document ID</summary>
    string AppointmentId,

    /// <summary>Doctor's Firebase UID</summary>
    string DoctorId,

    /// <summary>Doctor's full name</summary>
    string DoctorName,

    /// <summary>Doctor's specialty</summary>
    string DoctorSpecialty,

    /// <summary>Clinic address</summary>
    string ClinicAddress,

    /// <summary>Appointment date and time</summary>
    DateTime AppointmentDateTime,

    /// <summary>Queue number (patient's position)</summary>
    int QueueNumber,

    /// <summary>Consultation fee</summary>
    decimal ConsultationFee,

    /// <summary>Current status: PENDING, COMPLETED, NO_SHOW, CANCELLED</summary>
    string Status,

    /// <summary>When appointment was booked</summary>
    DateTime CreatedAt
);

/// <summary>
/// Response for patient's upcoming and history appointment lists
/// </summary>
public record PatientAppointmentsResponse(
    /// <summary>List of appointments</summary>
    List<AppointmentListItemResponse> Appointments,

    /// <summary>Total count of appointments</summary>
    int TotalCount
);

/// <summary>
/// Response for a single appointment in doctor's queue view
/// Includes patient information snapshot for doctor's reference
/// </summary>
public record QueueAppointmentResponse(
    /// <summary>Appointment's Firestore document ID</summary>
    string AppointmentId,

    /// <summary>Patient's Firebase UID</summary>
    string PatientId,

    /// <summary>Patient's name (from snapshot)</summary>
    string PatientName,

    /// <summary>Patient's phone number (from snapshot)</summary>
    string PatientPhone,

    /// <summary>Patient's blood type (from snapshot)</summary>
    string PatientBloodType,

    /// <summary>Patient's date of birth (from snapshot)</summary>
    DateTime PatientDateOfBirth,

    /// <summary>Appointment date and time</summary>
    DateTime AppointmentDateTime,

    /// <summary>Queue number (patient's position)</summary>
    int QueueNumber,

    /// <summary>Consultation fee</summary>
    decimal ConsultationFee,

    /// <summary>Current status: PENDING, COMPLETED, NO_SHOW, CANCELLED</summary>
    string Status,

    /// <summary>When appointment was booked</summary>
    DateTime CreatedAt
);

/// <summary>
/// Response for doctor's today queue or future appointments
/// </summary>
public record DoctorAppointmentsResponse(
    /// <summary>List of appointments</summary>
    List<QueueAppointmentResponse> Appointments,

    /// <summary>Total count of appointments</summary>
    int TotalCount,

    /// <summary>Date for which appointments are shown</summary>
    DateTime? Date = null
);

/// <summary>
/// Response after updating appointment status
/// </summary>
public record UpdateAppointmentStatusResponse(
    /// <summary>Appointment's Firestore document ID</summary>
    string AppointmentId,

    /// <summary>Updated status</summary>
    string Status,

    /// <summary>Timestamp of update</summary>
    DateTime UpdatedAt,

    /// <summary>Success message</summary>
    string Message
);

/// <summary>
/// Response after rating an appointment
/// </summary>
public record RateAppointmentResponse(
    string RatingId,
    string AppointmentId,
    int Score,
    string? Comment,
    DateTime CreatedAt
);

/// <summary>
/// Single rating in doctor's reviews list
/// </summary>
public record RatingResponse(
    string RatingId,
    string PatientName,
    int Score,
    string? Comment,
    DateTime CreatedAt
);

/// <summary>
/// List of ratings for a doctor
/// </summary>
public record DoctorRatingsResponse(
    List<RatingResponse> Ratings,
    int TotalCount,
    decimal AverageScore
);
