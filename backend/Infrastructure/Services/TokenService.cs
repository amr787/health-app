using Application.Interfaces;
using FirebaseAdmin.Auth;
using Infrastructure.Firebase;
using System.Security.Claims;
using System.Text.Json;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Services;

/// <summary>
/// Service for managing Firebase JWT tokens and custom claims.
/// Handles token verification and claims extraction without making external API calls
/// (after token is obtained).
/// </summary>
public class TokenService : ITokenService
{
    private readonly FirebaseClaimsManager _claimsManager;
    private readonly FirebaseAuth _auth;
    private readonly HttpClient _httpClient;
    private readonly string _firebaseApiKey;

    public TokenService(
        FirebaseClaimsManager claimsManager,
        FirebaseAuth auth,
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _claimsManager = claimsManager;
        _auth = auth;
        _httpClient = httpClient;
        _firebaseApiKey = configuration["Firebase:ApiKey"] ?? "";
    }

    /// <summary>
    /// Set custom claims on a Firebase user.
    /// </summary>
    public async Task SetCustomClaimsAsync(string uid, Dictionary<string, object> claims)
    {
        await _claimsManager.SetCustomClaimsAsync(uid, claims);
    }

    /// <summary>
    /// Extract claims from a Firebase JWT token by verifying its signature.
    /// </summary>
    public async Task<IEnumerable<Claim>> ExtractClaimsAsync(string token)
    {
        try
        {
            // Verify token signature and decode
            var decodedToken = await _auth.VerifyIdTokenAsync(token);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, decodedToken.Uid),
                new("uid", decodedToken.Uid)
            };

            // Add custom claims if they exist (map 'role' to ClaimTypes.Role for ASP.NET authorization)
            if (decodedToken.Claims != null)
            {
                foreach (var claim in decodedToken.Claims)
                {
                    var type = claim.Key;
                    if (string.Equals(type, "role", StringComparison.OrdinalIgnoreCase))
                    {
                        // ASP.NET expects role claims to use ClaimTypes.Role
                        type = ClaimTypes.Role;
                    }

                    claims.Add(new Claim(type, claim.Value?.ToString() ?? ""));
                }
            }

            return claims;
        }
        catch (FirebaseAuthException ex)
        {
            throw new InvalidOperationException(
                $"Failed to extract claims from token: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get ID token from Firebase using email and password via REST API.
    /// Used for testing purposes only (Flutter handles this in production).
    /// Calls Firebase's signInWithPassword endpoint directly.
    /// </summary>
    public async Task<string> GetIdTokenAsync(string email, string password)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("Email and password are required");

            // Call Firebase REST API to sign in with email/password
            var url = $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={_firebaseApiKey}";

            var requestPayload = new { email, password, returnSecureToken = true };
            var jsonContent = JsonSerializer.Serialize(requestPayload);
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(url, content);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new InvalidOperationException(
                    $"Firebase authentication failed: {response.StatusCode} - {errorContent}");
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            using var jsonDoc = JsonDocument.Parse(responseContent);

            if (!jsonDoc.RootElement.TryGetProperty("idToken", out var tokenElement))
                throw new InvalidOperationException("No idToken in Firebase response");

            var idToken = tokenElement.GetString();
            return idToken ?? throw new InvalidOperationException("Firebase returned empty token");
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException(
                $"Failed to connect to Firebase service: {ex.Message}", ex);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                $"Failed to parse Firebase response: {ex.Message}", ex);
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to get ID token: {ex.Message}", ex);
        }
    }
}
