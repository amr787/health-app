using Application.Interfaces;
using System.Security.Claims;

namespace API.Middleware;

/// <summary>
/// JWT authentication middleware that validates Firebase JWT tokens on all requests.
/// Extracts custom claims and attaches them to HttpContext.User for authorization.
/// </summary>
public class JwtAuthenticationMiddleware
{
    private readonly RequestDelegate _next;

    public JwtAuthenticationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    /// <summary>
    /// Process request: Extract JWT from Authorization header, verify, and attach claims
    /// </summary>
    public async Task InvokeAsync(HttpContext context, ITokenService tokenService)
    {
        var token = ExtractTokenFromHeader(context);

        if (!string.IsNullOrEmpty(token))
        {
            try
            {
                // Verify token and extract claims
                var claims = await tokenService.ExtractClaimsAsync(token);
                var identity = new ClaimsIdentity(claims, "Bearer");
                context.User = new ClaimsPrincipal(identity);
            }
            catch (Exception ex)
            {
                // Log invalid token attempt (optional)
                // For now, just continue without user principal
                Console.WriteLine($"Token validation failed: {ex.Message}");
            }
        }

        await _next(context);
    }

    /// <summary>
    /// Extract JWT token from Authorization header
    /// Expected format: "Bearer {token}"
    /// </summary>
    private static string? ExtractTokenFromHeader(HttpContext context)
    {
        var authHeader = context.Request.Headers["Authorization"].ToString();

        if (string.IsNullOrEmpty(authHeader))
            return null;

        const string bearerScheme = "Bearer ";
        if (authHeader.StartsWith(bearerScheme))
        {
            return authHeader[bearerScheme.Length..].Trim();
        }

        return null;
    }
}
