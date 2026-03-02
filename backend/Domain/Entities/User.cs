using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Abstract base class for all user entities in the system.
/// Contains shared properties between Patient and Doctor entities.
/// </summary>
public abstract class User
{
    /// <summary>
    /// Unique identifier - Firebase UID used as Firestore document ID
    /// </summary>
    public required string Id { get; set; }

    /// <summary>
    /// User's email address - unique and used for authentication
    /// Stored in lowercase for case-insensitive matching
    /// </summary>
    public required string Email { get; set; }

    /// <summary>
    /// User's full name
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// User's phone number - no validation applied
    /// </summary>
    public required string Phone { get; set; }

    /// <summary>
    /// The role of this user - patient or doctor
    /// Determined at registration and immutable
    /// </summary>
    public abstract UserRole Role { get; }

    /// <summary>
    /// Timestamp when the user account was created
    /// Stored in UTC
    /// </summary>
    public required DateTime CreatedAt { get; set; }

    /// <summary>
    /// Timestamp of the last profile update
    /// Stored in UTC
    /// </summary>
    public required DateTime UpdatedAt { get; set; }
}
