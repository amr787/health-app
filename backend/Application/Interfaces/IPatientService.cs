using Application.DTOs;

namespace Application.Interfaces;

/// <summary>
/// Service for managing patient profile operations.
/// Handles retrieval and updates to patient information.
/// </summary>
public interface IPatientService
{
    /// <summary>
    /// Get patient profile by patient ID.
    /// </summary>
    /// <param name="patientId">Patient's Firebase UID</param>
    /// <returns>Patient profile data</returns>
    /// <exception cref="InvalidOperationException">If patient not found</exception>
    Task<PatientProfileResponse> GetPatientProfileAsync(string patientId);

    /// <summary>
    /// Update patient profile (name, phone, blood type, date of birth).
    /// Email cannot be updated - it's immutable.
    /// </summary>
    /// <param name="patientId">Patient's Firebase UID</param>
    /// <param name="request">Updated patient data</param>
    /// <returns>Updated patient profile</returns>
    /// <exception cref="InvalidOperationException">If patient not found or update fails</exception>
    Task<PatientProfileResponse> UpdatePatientProfileAsync(string patientId, UpdatePatientRequest request);

    /// <summary>
    /// Update patient medical history only.
    /// </summary>
    /// <param name="patientId">Patient's Firebase UID</param>
    /// <param name="request">Medical history update</param>
    /// <returns>Updated patient profile</returns>
    /// <exception cref="InvalidOperationException">If patient not found or update fails</exception>
    Task<PatientProfileResponse> UpdateMedicalHistoryAsync(string patientId, UpdateMedicalHistoryRequest request);

    /// <summary>
    /// Book an appointment with a doctor
    /// Validates all constraints and creates the appointment if valid
    /// </summary>
    /// <param name="patientId">Patient's Firebase UID</param>
    /// <param name="request">Booking details (doctor, date, time)</param>
    /// <returns>Confirmation with appointment details</returns>
    /// <exception cref="ArgumentException">If validation fails</exception>
    /// <exception cref="InvalidOperationException">If booking fails</exception>
    Task<BookAppointmentResponse> BookAppointmentAsync(string patientId, BookAppointmentRequest request);

    /// <summary>
    /// Get patient's upcoming appointments (status = PENDING, date >= today)
    /// Ordered chronologically (soonest first)
    /// </summary>
    /// <param name="patientId">Patient's Firebase UID</param>
    /// <returns>List of upcoming appointments with doctor details</returns>
    /// <exception cref="InvalidOperationException">If query fails</exception>
    Task<PatientAppointmentsResponse> GetUpcomingAppointmentsAsync(string patientId);

    /// <summary>
    /// Get patient's appointment history (date < today, all statuses)
    /// Includes COMPLETED, NO_SHOW, and CANCELLED appointments
    /// Ordered reverse chronologically (most recent first)
    /// </summary>
    /// <param name="patientId">Patient's Firebase UID</param>
    /// <returns>List of past appointments with doctor details</returns>
    /// <exception cref="InvalidOperationException">If query fails</exception>
    Task<PatientAppointmentsResponse> GetAppointmentHistoryAsync(string patientId);

    /// <summary>
    /// Cancel an appointment as a patient
    /// Patient can cancel any PENDING appointment anytime
    /// Appointment status is set to CANCELLED with reason and canceller info logged
    /// </summary>
    /// <param name="patientId">Patient's Firebase UID</param>
    /// <param name="request">Cancellation request (appointment ID and reason)</param>
    /// <returns>Updated appointment with CANCELLED status</returns>
    /// <exception cref="ArgumentException">If appointment ID invalid or appointment not PENDING</exception>
    /// <exception cref="InvalidOperationException">If appointment not found or patient doesn't own it</exception>
    Task<BookAppointmentResponse> CancelAppointmentAsync(string patientId, CancelAppointmentRequest request);

    /// <summary>
    /// Rate a completed appointment
    /// Patient can only rate appointments with COMPLETED status
    /// </summary>
    Task<RateAppointmentResponse> RateAppointmentAsync(string patientId, string appointmentId, RateAppointmentRequest request);

    /// <summary>
    /// Get ratings for a specific doctor
    /// </summary>
    Task<DoctorRatingsResponse> GetDoctorRatingsAsync(string doctorId);
}
