namespace Application.Interfaces;

/// <summary>
/// Service for handling user authentication operations.
/// Manages registration and authentication flow for patients and doctors.
/// </summary>
public interface IAuthenticationService
{
    /// <summary>
    /// Register a new patient in the system.
    /// Creates Firebase user, Firestore document, and sets custom claims.
    /// </summary>
    /// <param name="email">Patient's email</param>
    /// <param name="password">Patient's password (minimum 6 characters)</param>
    /// <param name="name">Patient's full name</param>
    /// <param name="phone">Patient's phone number</param>
    /// <param name="bloodType">Patient's blood type</param>
    /// <param name="dateOfBirth">Patient's date of birth</param>
    /// <returns>Firebase UID of the created patient</returns>
    /// <exception cref="ArgumentException">If validation fails</exception>
    /// <exception cref="InvalidOperationException">If email already exists or Firebase error occurs</exception>
    Task<string> RegisterPatientAsync(
        string email,
        string password,
        string name,
        string phone,
        string bloodType,
        DateTime dateOfBirth);

    /// <summary>
    /// Register a new doctor in the system.
    /// Creates Firebase user, Firestore document with default schedule, and sets custom claims.
    /// </summary>
    /// <param name="email">Doctor's email</param>
    /// <param name="password">Doctor's password (minimum 6 characters)</param>
    /// <param name="name">Doctor's full name</param>
    /// <param name="phone">Doctor's phone number</param>
    /// <param name="specialty">Doctor's medical specialty</param>
    /// <param name="clinicAddress">Clinic physical address</param>
    /// <param name="consultationFee">Consultation fee in EGP</param>
    /// <returns>Firebase UID of the created doctor</returns>
    /// <exception cref="ArgumentException">If validation fails</exception>
    /// <exception cref="InvalidOperationException">If email already exists or Firebase error occurs</exception>
    Task<string> RegisterDoctorAsync(
        string email,
        string password,
        string name,
        string phone,
        string specialty,
        string clinicAddress,
        decimal consultationFee);
}
