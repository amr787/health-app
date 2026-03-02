using Application.Interfaces;
using Application.Utilities;
using Domain.Entities;
using Infrastructure.Firebase;
using System.Text.Json;

namespace Infrastructure.Services;

/// <summary>
/// Main authentication service handling user registration and login workflows.
/// Orchestrates Firebase Auth and Firestore operations.
/// </summary>
public class AuthenticationService : IAuthenticationService
{
    private readonly FirebaseAuthProvider _firebaseAuth;
    private readonly FirebaseClaimsManager _claimsManager;
    private readonly IUserRepository _userRepository;
    private const int MinPasswordLength = 6;

    public AuthenticationService(
        FirebaseAuthProvider firebaseAuth,
        FirebaseClaimsManager claimsManager,
        IUserRepository userRepository)
    {
        _firebaseAuth = firebaseAuth;
        _claimsManager = claimsManager;
        _userRepository = userRepository;
    }

    /// <summary>
    /// Register a new patient: Validate → Check email → Create Firebase user → 
    /// Create Firestore document → Set custom claims
    /// </summary>
    public async Task<string> RegisterPatientAsync(
        string email,
        string password,
        string name,
        string phone,
        string bloodType,
        DateTime dateOfBirth)
    {
        // Validate input
        ValidatePatientInput(email, password, name, phone, bloodType, dateOfBirth);

        // Check if email already exists
        var emailExists = await _userRepository.CheckEmailExistsAsync(email);
        if (emailExists)
            throw new InvalidOperationException("Email already registered");

        // Create Firebase user
        string uid;
        try
        {
            uid = await _firebaseAuth.CreateUserAsync(email, password);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to create user account: {ex.Message}", ex);
        }

        // Create Firestore document
        var patient = new Patient
        {
            Id = uid,
            Email = email.ToLower(),
            Name = name,
            Phone = phone,
            BloodType = bloodType,
            DateOfBirth = dateOfBirth,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        try
        {
            await _userRepository.CreatePatientAsync(patient);
        }
        catch (Exception ex)
        {
            // Rollback: Delete Firebase user if Firestore creation fails
            try
            {
                // Note: Would need to delete Firebase user if repository fails
                // For now, just throw the error
                throw new InvalidOperationException(
                    $"Failed to create patient profile: {ex.Message}", ex);
            }
            catch
            {
                throw;
            }
        }

        // Set custom claims
        var claims = FirebaseClaimsManager.BuildPatientClaims(uid, email, bloodType);
        try
        {
            await _claimsManager.SetCustomClaimsAsync(uid, claims);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to set authentication claims: {ex.Message}", ex);
        }

        return uid;
    }

    /// <summary>
    /// Register a new doctor: Validate → Check email → Create Firebase user → 
    /// Create Firestore document with default schedule → Set custom claims
    /// </summary>
    public async Task<string> RegisterDoctorAsync(
        string email,
        string password,
        string name,
        string phone,
        string specialty,
        string clinicAddress,
        decimal consultationFee)
    {
        // Validate input
        ValidateDoctorInput(email, password, name, phone, specialty, clinicAddress, consultationFee);

        // Check if email already exists
        var emailExists = await _userRepository.CheckEmailExistsAsync(email);
        if (emailExists)
            throw new InvalidOperationException("Email already registered");

        // Create Firebase user
        string uid;
        try
        {
            uid = await _firebaseAuth.CreateUserAsync(email, password);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to create user account: {ex.Message}", ex);
        }

        // Create default schedule (Monday-Friday, 9 AM - 5 PM, capacity 20)
        var defaultSchedule = CreateDefaultSchedule();

        // Create Firestore document
        var doctor = new Doctor
        {
            Id = uid,
            Email = email.ToLower(),
            Name = name,
            Phone = phone,
            Specialty = specialty,
            ClinicAddress = clinicAddress,
            ConsultationFee = consultationFee,
            Schedule = defaultSchedule,
            RatingScore = 0,
            TotalRatings = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        try
        {
            await _userRepository.CreateDoctorAsync(doctor);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to create doctor profile: {ex.Message}", ex);
        }

        // Set custom claims
        var claims = FirebaseClaimsManager.BuildDoctorClaims(uid, email, specialty);
        try
        {
            await _claimsManager.SetCustomClaimsAsync(uid, claims);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to set authentication claims: {ex.Message}", ex);
        }

        return uid;
    }

    /// <summary>
    /// Validate patient registration input
    /// </summary>
    private static void ValidatePatientInput(
        string email,
        string password,
        string name,
        string phone,
        string bloodType,
        DateTime dateOfBirth)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required");

        if (string.IsNullOrWhiteSpace(password) || password.Length < MinPasswordLength)
            throw new ArgumentException($"Password must be at least {MinPasswordLength} characters");

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required");

        if (string.IsNullOrWhiteSpace(phone))
            throw new ArgumentException("Phone is required");

        if (string.IsNullOrWhiteSpace(bloodType))
            throw new ArgumentException("Blood type is required");

        if (dateOfBirth >= DateTime.UtcNow)
            throw new ArgumentException("Date of birth must be in the past");

        if (!IsValidEmail(email))
            throw new ArgumentException("Invalid email format");
    }

    /// <summary>
    /// Validate doctor registration input
    /// </summary>
    private static void ValidateDoctorInput(
        string email,
        string password,
        string name,
        string phone,
        string specialty,
        string clinicAddress,
        decimal consultationFee)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required");

        if (string.IsNullOrWhiteSpace(password) || password.Length < MinPasswordLength)
            throw new ArgumentException($"Password must be at least {MinPasswordLength} characters");

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required");

        if (string.IsNullOrWhiteSpace(phone))
            throw new ArgumentException("Phone is required");

        if (string.IsNullOrWhiteSpace(specialty))
            throw new ArgumentException("Specialty is required");

        if (string.IsNullOrWhiteSpace(clinicAddress))
            throw new ArgumentException("Clinic address is required");

        if (consultationFee <= 0)
            throw new ArgumentException("Consultation fee must be greater than 0");

        if (!IsValidEmail(email))
            throw new ArgumentException("Invalid email format");
    }

    /// <summary>
    /// Simple email validation
    /// </summary>
    private static bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Create default schedule: Monday-Friday 9 AM - 5 PM, capacity 20
    /// Returns ScheduleData object (nested object structure).
    /// </summary>
    private static ScheduleData CreateDefaultSchedule()
    {
        var schedule = new ScheduleData
        {
            { "Monday", new ScheduleDayInfo { Open = true, StartTime = "09:00", EndTime = "17:00", Capacity = 20 } },
            { "Tuesday", new ScheduleDayInfo { Open = true, StartTime = "09:00", EndTime = "17:00", Capacity = 20 } },
            { "Wednesday", new ScheduleDayInfo { Open = true, StartTime = "09:00", EndTime = "17:00", Capacity = 20 } },
            { "Thursday", new ScheduleDayInfo { Open = true, StartTime = "09:00", EndTime = "17:00", Capacity = 20 } },
            { "Friday", new ScheduleDayInfo { Open = true, StartTime = "09:00", EndTime = "17:00", Capacity = 20 } },
            { "Saturday", new ScheduleDayInfo { Open = false, StartTime = "", EndTime = "", Capacity = 0 } },
            { "Sunday", new ScheduleDayInfo { Open = false, StartTime = "", EndTime = "", Capacity = 0 } }
        };

        return schedule;
    }
}
