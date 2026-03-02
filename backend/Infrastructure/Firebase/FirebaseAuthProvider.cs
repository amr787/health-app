using FirebaseAdmin.Auth;

namespace Infrastructure.Firebase;

/// <summary>
/// Provides Firebase Authentication operations.
/// Handles user creation and credential verification using Firebase Admin SDK.
/// </summary>
public class FirebaseAuthProvider
{
    private readonly FirebaseAuth _auth;

    public FirebaseAuthProvider(FirebaseAuth auth)
    {
        _auth = auth;
    }

    /// <summary>
    /// Create a new Firebase user with email and password.
    /// </summary>
    /// <param name="email">User's email (lowercase)</param>
    /// <param name="password">User's password</param>
    /// <returns>Firebase UID of the created user</returns>
    /// <exception cref="FirebaseAuthException">If user creation fails</exception>
    public async Task<string> CreateUserAsync(string email, string password)
    {
        try
        {
            var args = new UserRecordArgs()
            {
                Email = email.ToLower(),
                Password = password
            };

            var userRecord = await _auth.CreateUserAsync(args);
            return userRecord.Uid;
        }
        catch (FirebaseAuthException ex)
        {
            throw new InvalidOperationException(
                $"Failed to create Firebase user: {GetFirebaseErrorMessage(ex)}", ex);
        }
    }

    /// <summary>
    /// Verify a Firebase ID token and get the decoded token.
    /// </summary>
    /// <param name="idToken">Firebase ID token</param>
    /// <returns>Decoded token with user information</returns>
    /// <exception cref="FirebaseAuthException">If token verification fails</exception>
    public async Task<FirebaseToken> VerifyIdTokenAsync(string idToken)
    {
        try
        {
            return await _auth.VerifyIdTokenAsync(idToken);
        }
        catch (FirebaseAuthException ex)
        {
            throw new InvalidOperationException(
                $"Failed to verify token: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get Firebase user by email.
    /// </summary>
    /// <param name="email">User's email</param>
    /// <returns>Firebase user record or null if not found</returns>
    public async Task<UserRecord?> GetUserByEmailAsync(string email)
    {
        try
        {
            return await _auth.GetUserByEmailAsync(email.ToLower());
        }
        catch (FirebaseAuthException ex) when (ex.AuthErrorCode == AuthErrorCode.UserNotFound)
        {
            return null;
        }
        catch (FirebaseAuthException ex)
        {
            throw new InvalidOperationException(
                $"Failed to get user by email: {GetFirebaseErrorMessage(ex)}", ex);
        }
    }

    /// <summary>
    /// Get Firebase user by UID.
    /// </summary>
    /// <param name="uid">Firebase UID</param>
    /// <returns>Firebase user record</returns>
    /// <exception cref="FirebaseAuthException">If user not found or query fails</exception>
    public async Task<UserRecord> GetUserAsync(string uid)
    {
        try
        {
            return await _auth.GetUserAsync(uid);
        }
        catch (FirebaseAuthException ex)
        {
            throw new InvalidOperationException(
                $"Failed to get user: {GetFirebaseErrorMessage(ex)}", ex);
        }
    }

    /// <summary>
    /// Convert Firebase error codes to user-friendly messages.
    /// </summary>
    private static string GetFirebaseErrorMessage(FirebaseAuthException ex)
    {
        if (ex.AuthErrorCode == AuthErrorCode.EmailAlreadyExists)
            return "Email already registered";

        if (ex.Message?.Contains("INVALID_PASSWORD", StringComparison.InvariantCultureIgnoreCase) == true)
            return "Password is too weak";

        if (ex.Message?.Contains("INVALID_EMAIL", StringComparison.InvariantCultureIgnoreCase) == true)
            return "Invalid email format";

        if (ex.AuthErrorCode == AuthErrorCode.UserNotFound)
            return "User not found";

        return ex.Message ?? "Unknown Firebase error";
    }
}
