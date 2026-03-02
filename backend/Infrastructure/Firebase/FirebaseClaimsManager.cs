using FirebaseAdmin.Auth;
using System.Text.Json;

namespace Infrastructure.Firebase;

/// <summary>
/// Manages Firebase custom claims for JWT token enhancement.
/// Custom claims are embedded in JWT tokens issued by Firebase and are automatically
/// included in all future tokens for that user.
/// </summary>
public class FirebaseClaimsManager
{
    private readonly FirebaseAuth _auth;

    public FirebaseClaimsManager(FirebaseAuth auth)
    {
        _auth = auth;
    }

    /// <summary>
    /// Set custom claims on a Firebase user.
    /// These claims will be automatically included in all future tokens.
    /// </summary>
    /// <param name="uid">Firebase UID</param>
    /// <param name="claims">Dictionary of claims to set</param>
    /// <exception cref="InvalidOperationException">If operation fails</exception>
    public async Task SetCustomClaimsAsync(string uid, Dictionary<string, object> claims)
    {
        try
        {
            // Firebase Admin SDK converts dictionary to custom claims
            await _auth.SetCustomUserClaimsAsync(uid, claims);
        }
        catch (FirebaseAuthException ex)
        {
            throw new InvalidOperationException(
                $"Failed to set custom claims: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get custom claims for a user from Firebase (not from token).
    /// </summary>
    /// <param name="uid">Firebase UID</param>
    /// <returns>Dictionary of custom claims or empty dict if none set</returns>
    public async Task<Dictionary<string, object>> GetCustomClaimsAsync(string uid)
    {
        try
        {
            var user = await _auth.GetUserAsync(uid);
            var claims = user.CustomClaims ?? new Dictionary<string, object>();
            return new Dictionary<string, object>(claims);
        }
        catch (FirebaseAuthException ex)
        {
            throw new InvalidOperationException(
                $"Failed to get custom claims: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Clear all custom claims from a user.
    /// </summary>
    /// <param name="uid">Firebase UID</param>
    public async Task ClearCustomClaimsAsync(string uid)
    {
        try
        {
            await _auth.SetCustomUserClaimsAsync(uid, null);
        }
        catch (FirebaseAuthException ex)
        {
            throw new InvalidOperationException(
                $"Failed to clear custom claims: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Build patient custom claims dictionary.
    /// </summary>
    public static Dictionary<string, object> BuildPatientClaims(
        string uid,
        string email,
        string bloodType)
    {
        return new Dictionary<string, object>
        {
            { "role", "patient" },
            { "userId", uid },
            { "email", email },
            { "bloodType", bloodType }
        };
    }

    /// <summary>
    /// Build doctor custom claims dictionary.
    /// </summary>
    public static Dictionary<string, object> BuildDoctorClaims(
        string uid,
        string email,
        string specialty)
    {
        return new Dictionary<string, object>
        {
            { "role", "doctor" },
            { "userId", uid },
            { "email", email },
            { "specialty", specialty },
            { "acceptingAppointments", false }
        };
    }
}
