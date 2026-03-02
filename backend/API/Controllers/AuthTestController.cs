using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

/// <summary>
/// Testing-only endpoints for authentication.
/// These endpoints are NOT used by Flutter app in production.
/// Used for Postman/manual testing during development.
/// WARNING: Remove or disable these endpoints in production!
/// </summary>
[ApiController]
[Route("api/auth/test")]
[Produces("application/json")]
public class AuthTestController : ControllerBase
{
    private readonly IAuthenticationService _authService;
    private readonly ITokenService _tokenService;

    public AuthTestController(
        IAuthenticationService authService,
        ITokenService tokenService)
    {
        _authService = authService;
        _tokenService = tokenService;
    }

    /// <summary>
    /// TEST ONLY: Login with email and password to get JWT token
    /// In production, Flutter uses Firebase SDK directly for login.
    /// This endpoint exists only for Postman testing.
    /// </summary>
    /// <param name="request">Email and password</param>
    /// <returns>JWT token and user info</returns>
    /// <response code="200">Login successful</response>
    /// <response code="400">Validation error</response>
    /// <response code="401">Invalid credentials</response>
    /// <response code="500">Server error</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            if (request == null)
                return BadRequest(new ErrorResponse(false, "Request body cannot be empty"));

            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new ErrorResponse(false, "Email and password are required"));

            // Get token from Firebase using REST API
            var token = await _tokenService.GetIdTokenAsync(request.Email, request.Password);

            // Extract claims from token to get user info
            var claims = await _tokenService.ExtractClaimsAsync(token);
            var userId = claims.FirstOrDefault(c => c.Type == "uid")?.Value ?? "";
            var email = claims.FirstOrDefault(c => c.Type == "email")?.Value ?? request.Email;
            var role = claims.FirstOrDefault(c => c.Type == "role")?.Value ?? "";

            return Ok(new LoginResponse(token, userId, role, email));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse(false, $"Validation error: {ex.Message}"));
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Invalid") || ex.Message.Contains("authentication"))
        {
            return Unauthorized(new ErrorResponse(false, "Invalid email or password"));
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"Login failed: {ex.Message}"));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"An unexpected error occurred: {ex.Message}"));
        }
    }

    /// <summary>
    /// TEST ONLY: Verify a JWT token and extract claims
    /// Used to debug token validity and claims content.
    /// </summary>
    /// <param name="request">Token to verify</param>
    /// <returns>Token validity and extracted claims</returns>
    /// <response code="200">Token verified successfully</response>
    /// <response code="400">Token is invalid or missing</response>
    /// <response code="500">Verification error</response>
    [HttpPost("verify-token")]
    [ProducesResponseType(typeof(VerifyTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> VerifyToken([FromBody] VerifyTokenRequest request)
    {
        try
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Token))
                return BadRequest(new ErrorResponse(false, "Token is required"));

            var claims = await _tokenService.ExtractClaimsAsync(request.Token);

            var role = claims.FirstOrDefault(c => c.Type == "role")?.Value;
            var userId = claims.FirstOrDefault(c => c.Type == "userId")?.Value;
            var email = claims.FirstOrDefault(c => c.Type == "email")?.Value;

            return Ok(new VerifyTokenResponse(
                Valid: true,
                Role: role,
                UserId: userId,
                Email: email));
        }
        catch (InvalidOperationException)
        {
            return Ok(new VerifyTokenResponse(
                Valid: false,
                Role: null,
                UserId: null,
                Email: null));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"Token verification error: {ex.Message}"));
        }
    }
}

/// <summary>
/// Request for token verification with token string
/// </summary>
public record VerifyTokenRequest(
    /// <summary>JWT token to verify</summary>
    string Token
);
