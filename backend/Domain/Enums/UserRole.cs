namespace Domain.Enums;

/// <summary>
/// Represents the role of a user in the system.
/// Each user has exactly one role and cannot switch between roles.
/// </summary>
public enum UserRole
{
    /// <summary>
    /// Patient role - can search for doctors and book appointments
    /// </summary>
    Patient = 0,

    /// <summary>
    /// Doctor role - can set schedule and manage appointments
    /// </summary>
    Doctor = 1
}
