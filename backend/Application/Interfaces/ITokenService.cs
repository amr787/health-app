using System.Security.Claims;

namespace Application.Interfaces;

/// <summary>
/// Service for managing Firebase custom claims and JWT token operations.
/// Handles setting, extracting, and validating custom claims embedded in JWT tokens.
/// </summary>
public interface ITokenService
{
    /// <summary>
    /// Set custom claims on a Firebase user.
    /// These claims will be automatically included in all future JWT tokens issued by Firebase.
    /// </summary>
    /// <param name="uid">Firebase user ID</param>
    /// <param name="claims">Dictionary of custom claims to set</param>
    /// <exception cref="InvalidOperationException">If Firebase operation fails</exception>
    Task SetCustomClaimsAsync(string uid, Dictionary<string, object> claims);

    /// <summary>
    /// Extract and validate claims from a Firebase JWT token.
    /// Verifies token signature without making external calls.
    /// </summary>
    /// <param name="token">JWT token string</param>
    /// <returns>Collection of claims extracted from the token</returns>
    /// <exception cref="InvalidOperationException">If token is invalid or signature verification fails</exception>
    Task<IEnumerable<Claim>> ExtractClaimsAsync(string token);

    /// <summary>
    /// Get the ID token from Firebase for a user using email and password.
    /// Used for testing purposes only.
    /// </summary>
    /// <param name="email">User's email</param>
    /// <param name="password">User's password</param>
    /// <returns>Valid JWT ID token</returns>
    /// <exception cref="InvalidOperationException">If authentication fails</exception>
    Task<string> GetIdTokenAsync(string email, string password);
}
