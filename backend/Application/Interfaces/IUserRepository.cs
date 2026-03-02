using Domain.Entities;

namespace Application.Interfaces;

/// <summary>
/// Repository for user data persistence in Firestore.
/// Handles CRUD operations for patient and doctor entities.
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Check if an email already exists in the system for either patients or doctors.
    /// </summary>
    /// <param name="email">Email to check (case-insensitive)</param>
    /// <returns>True if email exists, false otherwise</returns>
    Task<bool> CheckEmailExistsAsync(string email);

    /// <summary>
    /// Create a new patient document in Firestore at /patients/{uid}
    /// </summary>
    /// <param name="patient">Patient entity to create</param>
    /// <exception cref="InvalidOperationException">If Firestore operation fails</exception>
    Task CreatePatientAsync(Patient patient);

    /// <summary>
    /// Create a new doctor document in Firestore at /doctors/{uid}
    /// </summary>
    /// <param name="doctor">Doctor entity to create</param>
    /// <exception cref="InvalidOperationException">If Firestore operation fails</exception>
    Task CreateDoctorAsync(Doctor doctor);

    /// <summary>
    /// Retrieve a patient by their Firebase UID
    /// </summary>
    /// <param name="uid">Patient's Firebase UID</param>
    /// <returns>Patient entity or null if not found</returns>
    Task<Patient?> GetPatientAsync(string uid);

    /// <summary>
    /// Retrieve a doctor by their Firebase UID
    /// </summary>
    /// <param name="uid">Doctor's Firebase UID</param>
    /// <returns>Doctor entity or null if not found</returns>
    Task<Doctor?> GetDoctorAsync(string uid);

    /// <summary>
    /// Get user's role by checking if they exist in patients or doctors collections
    /// </summary>
    /// <param name="uid">User's Firebase UID</param>
    /// <returns>Tuple of (isPatient, isDoctor) booleans</returns>
    Task<(bool IsPatient, bool IsDoctor)> GetUserRoleAsync(string uid);

    /// <summary>
    /// Update an existing patient document in Firestore.
    /// All provided fields will be updated (except email which is immutable).
    /// </summary>
    /// <param name="patient">Patient entity with updated data</param>
    /// <exception cref="InvalidOperationException">If Firestore operation fails</exception>
    Task UpdatePatientAsync(Patient patient);
    /// <summary>
    /// Update an existing doctor document in Firestore.
    /// All provided fields will be updated (except email which is immutable).
    /// </summary>
    /// <param name="doctor">Doctor entity with updated data</param>
    /// <exception cref="InvalidOperationException">If Firestore operation fails</exception>
    Task UpdateDoctorAsync(Doctor doctor);

    /// <summary>
    /// Search for doctors by specialty and appointment acceptance status.
    /// Used for patient discovery and booking.
    /// </summary>
    /// <param name="specialty">Optional: Medical specialty to filter by (case-insensitive)</param>
    /// <param name="acceptingAppointments">Optional: Filter by appointment acceptance status</param>
    /// <returns>List of matching doctor entities</returns>
    /// <exception cref="InvalidOperationException">If Firestore query fails</exception>
    Task<List<Doctor>> SearchDoctorsAsync(string? specialty = null, bool? acceptingAppointments = null);
}
