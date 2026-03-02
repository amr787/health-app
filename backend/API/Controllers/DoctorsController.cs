using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

/// <summary>
/// Doctor discovery endpoints for patients.
/// Allows authenticated patients to search for doctors and view doctor profiles.
/// All endpoints require a valid patient JWT token.
/// </summary>
[ApiController]
[Route("api/doctors")]
[Produces("application/json")]
[Authorize(Roles = "patient")]
public class DoctorsController : ControllerBase
{
    private readonly IDoctorService _doctorService;

    public DoctorsController(IDoctorService doctorService)
    {
        _doctorService = doctorService;
    }

    /// <summary>
    /// Search for doctors who are currently accepting appointments.
    /// Optionally filter by specialty (case-insensitive).
    /// Always returns only doctors with acceptingAppointments = true.
    /// </summary>
    /// <param name="specialty">Optional: Filter by medical specialty keyword (case-insensitive, partial match)</param>
    /// <returns>List of matching doctors</returns>
    /// <response code="200">Doctor list returned successfully</response>
    /// <response code="401">Unauthorized - invalid or missing patient token</response>
    /// <response code="500">Server error</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<DoctorSearchResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> SearchDoctors([FromQuery] string? specialty)
    {
        try
        {
            var patientId = User.FindFirst("userId")?.Value;
            if (string.IsNullOrEmpty(patientId))
                return Unauthorized(new ErrorResponse(false, "Invalid token"));

            var results = await _doctorService.SearchDoctorsAsync(specialty);
            return Ok(results);
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"Failed to search doctors: {ex.Message}"));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"An unexpected error occurred: {ex.Message}"));
        }
    }

    /// <summary>
    /// Get a doctor's public profile by ID.
    /// Returns public-facing fields only (name, specialty, clinic address, fee, rating).
    /// Returns the profile regardless of the doctor's acceptingAppointments status.
    /// </summary>
    /// <param name="doctorId">Doctor's Firebase UID</param>
    /// <returns>Doctor's public profile</returns>
    /// <response code="200">Doctor profile returned successfully</response>
    /// <response code="401">Unauthorized - invalid or missing patient token</response>
    /// <response code="404">Doctor not found</response>
    /// <response code="500">Server error</response>
    [HttpGet("{doctorId}")]
    [ProducesResponseType(typeof(DoctorDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetDoctorDetail([FromRoute] string doctorId)
    {
        try
        {
            var patientId = User.FindFirst("userId")?.Value;
            if (string.IsNullOrEmpty(patientId))
                return Unauthorized(new ErrorResponse(false, "Invalid token"));

            if (string.IsNullOrWhiteSpace(doctorId))
                return BadRequest(new ErrorResponse(false, "Doctor ID is required"));

            var detail = await _doctorService.GetDoctorDetailAsync(doctorId);
            if (detail == null)
                return NotFound(new ErrorResponse(false, "Doctor not found"));

            return Ok(detail);
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"Failed to retrieve doctor profile: {ex.Message}"));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"An unexpected error occurred: {ex.Message}"));
        }
    }
}
