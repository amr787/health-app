using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

/// <summary>
/// Authentication endpoints for user registration.
/// All endpoints in this controller are public (no authentication required).
/// </summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthenticationService _authService;

    public AuthController(IAuthenticationService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Register a new patient
    /// </summary>
    /// <param name="request">Patient registration details</param>
    /// <returns>Registered patient ID and email</returns>
    /// <response code="201">Patient registered successfully</response>
    /// <response code="400">Validation error - missing or invalid fields</response>
    /// <response code="409">Email already registered</response>
    /// <response code="500">Server error - Firebase or database failure</response>
    [HttpPost("register/patient")]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RegisterPatient([FromBody] RegisterPatientRequest request)
    {
        try
        {
            // Validate request body is not null
            if (request == null)
                return BadRequest(new ErrorResponse(
                    false,
                    "Request body cannot be empty"));

            // Call service to register patient
            var uid = await _authService.RegisterPatientAsync(
                request.Email,
                request.Password,
                request.Name,
                request.Phone,
                request.BloodType,
                request.DateOfBirth);

            // Return success response
            var response = new RegisterResponse(
                uid,
                request.Email,
                "Patient registration successful");

            return CreatedAtAction(nameof(RegisterPatient), response);
        }
        catch (ArgumentException ex)
        {
            // Validation errors
            return BadRequest(new ErrorResponse(false, ex.Message));
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("already registered"))
        {
            // Email already exists
            return Conflict(new ErrorResponse(false, ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            // Firebase or database errors
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"Registration failed: {ex.Message}"));
        }
        catch (Exception ex)
        {
            // Unexpected errors
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"An unexpected error occurred: {ex.Message}"));
        }
    }

    /// <summary>
    /// Register a new doctor
    /// </summary>
    /// <param name="request">Doctor registration details</param>
    /// <returns>Registered doctor ID and email</returns>
    /// <response code="201">Doctor registered successfully</response>
    /// <response code="400">Validation error - missing or invalid fields</response>
    /// <response code="409">Email already registered</response>
    /// <response code="500">Server error - Firebase or database failure</response>
    [HttpPost("register/doctor")]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RegisterDoctor([FromBody] RegisterDoctorRequest request)
    {
        try
        {
            // Validate request body is not null
            if (request == null)
                return BadRequest(new ErrorResponse(
                    false,
                    "Request body cannot be empty"));

            // Call service to register doctor
            var uid = await _authService.RegisterDoctorAsync(
                request.Email,
                request.Password,
                request.Name,
                request.Phone,
                request.Specialty,
                request.ClinicAddress,
                request.ConsultationFee);

            // Return success response
            var response = new RegisterResponse(
                uid,
                request.Email,
                "Doctor registration successful");

            return CreatedAtAction(nameof(RegisterDoctor), response);
        }
        catch (ArgumentException ex)
        {
            // Validation errors
            return BadRequest(new ErrorResponse(false, ex.Message));
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("already registered"))
        {
            // Email already exists
            return Conflict(new ErrorResponse(false, ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            // Firebase or database errors
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"Registration failed: {ex.Message}"));
        }
        catch (Exception ex)
        {
            // Unexpected errors
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"An unexpected error occurred: {ex.Message}"));
        }
    }
}
