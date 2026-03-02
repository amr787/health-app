using Application.DTOs;
using Domain.Entities;

namespace Application.Interfaces;

public interface IDoctorService
{
    /// <summary>
    /// Get doctor profile by ID (for the doctor's own use — returns full profile)
    /// </summary>
    Task<DoctorProfileResponse?> GetDoctorProfileAsync(string doctorId);

    /// <summary>
    /// Search for doctors accepting appointments, optionally filtered by specialty (case-insensitive).
    /// Always filters to acceptingAppointments = true.
    /// In-memory specialty filtering applied after Firestore query.
    /// </summary>
    /// <param name="specialty">Optional specialty keyword (case-insensitive partial or exact match)</param>
    /// <returns>List of matching doctors as DoctorSearchResponse</returns>
    Task<List<DoctorSearchResponse>> SearchDoctorsAsync(string? specialty = null);

    /// <summary>
    /// Get a doctor's public detail profile by ID.
    /// Returns public-facing fields only (no phone, email, schedule, acceptingAppointments).
    /// Returns the profile regardless of acceptingAppointments status.
    /// </summary>
    /// <param name="doctorId">Doctor's Firebase UID</param>
    /// <returns>DoctorDetailResponse or null if not found</returns>
    Task<DoctorDetailResponse?> GetDoctorDetailAsync(string doctorId);

    /// <summary>
    /// Update doctor profile (name, phone, clinicAddress, consultationFee, ratingScore, totalRatings)
    /// </summary>
    Task<DoctorProfileResponse> UpdateDoctorProfileAsync(string doctorId, UpdateDoctorProfileRequest request);

    Task<DoctorProfileResponse> UpdateDoctorScheduleAsync(string doctorId, ScheduleData schedule);

    /// <summary>
    /// Toggle doctor's accepting appointments status
    /// </summary>
    Task<AcceptingAppointmentsResponse> ToggleAcceptingAppointmentsAsync(string doctorId, bool acceptingAppointments);

    /// <summary>
    /// Get available appointment slots for a doctor on a specific date
    /// Used by patients to see available times before booking
    /// </summary>
    /// <param name="doctorId">Doctor's Firebase UID</param>
    /// <param name="appointmentDate">Desired appointment date</param>
    /// <returns>Response containing available slots for the day</returns>
    Task<AvailableSlotsResponse> GetAvailableSlotsAsync(string doctorId, DateTime appointmentDate);

    /// <summary>
    /// Update doctor's appointment capacity for a specific day
    /// Modifies only the capacity field, preserving schedule hours and open status
    /// Validates that new capacity is not less than current appointments for that day
    /// </summary>
    /// <param name="doctorId">Doctor's Firebase UID</param>
    /// <param name="request">Capacity update request (day name and new capacity)</param>
    /// <returns>Updated doctor profile with new schedule</returns>
    /// <exception cref="ArgumentException">If day doesn't exist, capacity is invalid, or capacity is less than current appointments</exception>
    /// <exception cref="InvalidOperationException">If doctor not found or update fails</exception>
    Task<DoctorProfileResponse> UpdateDoctorCapacityAsync(string doctorId, UpdateDoctorCapacityRequest request);

    /// <summary>
    /// Cancel an appointment as a doctor
    /// Doctor can cancel any PENDING appointment anytime (for any patient)
    /// Appointment status is set to CANCELLED with reason and canceller info logged
    /// </summary>
    /// <param name="doctorId">Doctor's Firebase UID</param>
    /// <param name="request">Cancellation request (appointment ID and reason)</param>
    /// <returns>Updated appointment with CANCELLED status</returns>
    /// <exception cref="ArgumentException">If appointment ID invalid or appointment not PENDING</exception>
    /// <exception cref="InvalidOperationException">If appointment not found or doctor doesn't own it</exception>
    Task<BookAppointmentResponse> CancelAppointmentAsync(string doctorId, CancelAppointmentRequest request);

    /// <summary>
    /// Get today's appointment queue for a doctor
    /// Returns all appointments for today ordered by queue number
    /// </summary>
    /// <param name="doctorId">Doctor's Firebase UID</param>
    /// <returns>List of today's appointments with patient information</returns>
    Task<DoctorAppointmentsResponse> GetTodayQueueAsync(string doctorId);

    /// <summary>
    /// Get future appointments for a doctor (from tomorrow onwards)
    /// Returns appointments grouped by date
    /// </summary>
    /// <param name="doctorId">Doctor's Firebase UID</param>
    /// <returns>List of future appointments with patient information</returns>
    Task<DoctorAppointmentsResponse> GetFutureAppointmentsAsync(string doctorId);

    /// <summary>
    /// Update appointment status (PENDING → COMPLETED or NO_SHOW)
    /// Validates status transitions and updates lastActionLog
    /// </summary>
    /// <param name="doctorId">Doctor's Firebase UID</param>
    /// <param name="request">Status update request (appointment ID and new status)</param>
    /// <returns>Updated appointment status response</returns>
    /// <exception cref="ArgumentException">If status transition is invalid</exception>
    /// <exception cref="InvalidOperationException">If appointment not found or doctor doesn't own it</exception>
    Task<UpdateAppointmentStatusResponse> UpdateAppointmentStatusAsync(string doctorId, UpdateAppointmentStatusRequest request);
}

