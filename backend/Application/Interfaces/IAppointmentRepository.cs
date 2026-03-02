using Domain.Entities;

namespace Application.Interfaces;

/// <summary>
/// Repository for appointment data persistence in Firestore.
/// Handles CRUD operations and queries for appointment entities.
/// </summary>
public interface IAppointmentRepository
{
    /// <summary>
    /// Create a new appointment document in Firestore
    /// </summary>
    /// <param name="appointment">Appointment entity to create</param>
    /// <exception cref="InvalidOperationException">If creation fails</exception>
    Task CreateAppointmentAsync(Appointment appointment);

    /// <summary>
    /// Retrieve an appointment by ID
    /// </summary>
    /// <param name="appointmentId">Appointment document ID</param>
    /// <returns>Appointment entity or null if not found</returns>
    Task<Appointment?> GetAppointmentAsync(string appointmentId);

    /// <summary>
    /// Get all appointments for a doctor on a specific date
    /// </summary>
    /// <param name="doctorId">Doctor's Firebase UID</param>
    /// <param name="appointmentDate">Date to query (calendar date, not time)</param>
    /// <returns>List of appointments for that doctor on that date</returns>
    Task<List<Appointment>> GetDoctorAppointmentsByDateAsync(string doctorId, DateTime appointmentDate);

    /// <summary>
    /// Get all upcoming appointments for a doctor
    /// </summary>
    /// <param name="doctorId">Doctor's Firebase UID</param>
    /// <param name="fromDate">Start date (inclusive)</param>
    /// <returns>List of appointments from the given date onwards</returns>
    Task<List<Appointment>> GetDoctorUpcomingAppointmentsAsync(string doctorId, DateTime fromDate);

    /// <summary>
    /// Get all appointments for a patient
    /// </summary>
    /// <param name="patientId">Patient's Firebase UID</param>
    /// <returns>List of all appointments for this patient (upcoming and past)</returns>
    Task<List<Appointment>> GetPatientAppointmentsAsync(string patientId);

    /// <summary>
    /// Update an appointment (status changes, etc.)
    /// </summary>
    /// <param name="appointment">Updated appointment entity</param>
    Task UpdateAppointmentAsync(Appointment appointment);

    /// <summary>
    /// Delete/cancel an appointment
    /// </summary>
    /// <param name="appointmentId">Appointment to delete</param>
    Task DeleteAppointmentAsync(string appointmentId);
}
