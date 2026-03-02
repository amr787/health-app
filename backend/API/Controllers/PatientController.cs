using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

/// <summary>
/// Patient profile management endpoints.
/// All endpoints require valid JWT token with "patient" role.
/// Patients can only access/modify their own profile.
/// </summary>
[ApiController]
[Route("api/patient")]
[Produces("application/json")]
[Authorize(Roles = "patient")]
public class PatientController : ControllerBase
{
    private readonly IPatientService _patientService;

    public PatientController(IPatientService patientService)
    {
        _patientService = patientService;
    }

    /// <summary>
    /// Get patient's own profile
    /// </summary>
    /// <returns>Patient profile data</returns>
    /// <response code="200">Patient profile retrieved successfully</response>
    /// <response code="401">Unauthorized - invalid or missing token</response>
    /// <response code="403">Forbidden - trying to access another patient's profile</response>
    /// <response code="404">Patient not found</response>
    /// <response code="500">Server error</response>
    [HttpGet("profile")]
    [ProducesResponseType(typeof(PatientProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetProfile()
    {
        try
        {
            var patientId = GetPatientIdFromToken();
            if (string.IsNullOrEmpty(patientId))
                return Unauthorized(new ErrorResponse(false, "Invalid token"));

            var profile = await _patientService.GetPatientProfileAsync(patientId);
            return Ok(profile);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            return NotFound(new ErrorResponse(false, "Patient not found"));
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"Failed to retrieve profile: {ex.Message}"));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"An unexpected error occurred: {ex.Message}"));
        }
    }

    /// <summary>
    /// Update patient's profile (name, phone, blood type, date of birth)
    /// Email cannot be changed - it's immutable
    /// </summary>
    /// <param name="request">Updated patient data</param>
    /// <returns>Updated patient profile</returns>
    /// <response code="200">Profile updated successfully</response>
    /// <response code="400">Validation error - missing or invalid fields</response>
    /// <response code="401">Unauthorized - invalid or missing token</response>
    /// <response code="403">Forbidden - trying to modify another patient's profile</response>
    /// <response code="404">Patient not found</response>
    /// <response code="500">Server error</response>
    [HttpPut("profile")]
    [ProducesResponseType(typeof(PatientProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdatePatientRequest request)
    {
        try
        {
            if (request == null)
                return BadRequest(new ErrorResponse(false, "Request body cannot be empty"));

            var patientId = GetPatientIdFromToken();
            if (string.IsNullOrEmpty(patientId))
                return Unauthorized(new ErrorResponse(false, "Invalid token"));

            var updatedProfile = await _patientService.UpdatePatientProfileAsync(patientId, request);
            return Ok(updatedProfile);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse(false, ex.Message));
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            return NotFound(new ErrorResponse(false, "Patient not found"));
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"Failed to update profile: {ex.Message}"));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"An unexpected error occurred: {ex.Message}"));
        }
    }

    /// <summary>
    /// Update patient's medical history
    /// </summary>
    /// <param name="request">Medical history note (optional)</param>
    /// <returns>Updated patient profile</returns>
    /// <response code="200">Medical history updated successfully</response>
    /// <response code="401">Unauthorized - invalid or missing token</response>
    /// <response code="403">Forbidden - trying to modify another patient's data</response>
    /// <response code="404">Patient not found</response>
    /// <response code="500">Server error</response>
    [HttpPut("medical-history")]
    [ProducesResponseType(typeof(PatientProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateMedicalHistory([FromBody] UpdateMedicalHistoryRequest request)
    {
        try
        {
            if (request == null)
                return BadRequest(new ErrorResponse(false, "Request body cannot be empty"));

            var patientId = GetPatientIdFromToken();
            if (string.IsNullOrEmpty(patientId))
                return Unauthorized(new ErrorResponse(false, "Invalid token"));

            var updatedProfile = await _patientService.UpdateMedicalHistoryAsync(patientId, request);
            return Ok(updatedProfile);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            return NotFound(new ErrorResponse(false, "Patient not found"));
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"Failed to update medical history: {ex.Message}"));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"An unexpected error occurred: {ex.Message}"));
        }
    }

    /// <summary>
    /// Book an appointment with a doctor
    /// Validates availability and creates the appointment
    /// </summary>
    /// <param name="request">Booking details (doctor, date, time)</param>
    /// <returns>Appointment confirmation with queue number</returns>
    /// <response code="201">Appointment booked successfully</response>
    /// <response code="400">Validation error - invalid date, time, doctor not accepting, etc.</response>
    /// <response code="401">Unauthorized - invalid or missing token</response>
    /// <response code="404">Doctor not found</response>
    /// <response code="409">No available capacity for requested date</response>
    /// <response code="500">Server error</response>
    [HttpPost("appointments/book")]
    [ProducesResponseType(typeof(BookAppointmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> BookAppointment([FromBody] BookAppointmentRequest request)
    {
        try
        {
            if (request == null)
                return BadRequest(new ErrorResponse(false, "Request body cannot be empty"));

            var patientId = GetPatientIdFromToken();
            if (string.IsNullOrEmpty(patientId))
                return Unauthorized(new ErrorResponse(false, "Invalid token"));

            var appointment = await _patientService.BookAppointmentAsync(patientId, request);
            return CreatedAtAction(nameof(BookAppointment), appointment);
        }
        catch (ArgumentException ex)
        {
            // Validation errors
            return BadRequest(new ErrorResponse(false, ex.Message));
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            // Doctor not found
            return NotFound(new ErrorResponse(false, ex.Message));
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("No available capacity"))
        {
            // No capacity
            return Conflict(new ErrorResponse(false, ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            // Database or other errors
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"Failed to book appointment: {ex.Message}"));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"An unexpected error occurred: {ex.Message}"));
        }
    }

    /// <summary>
    /// Get patient's upcoming appointments (status = PENDING, date >= today)
    /// Ordered by appointment date (soonest first)
    /// </summary>
    /// <returns>List of upcoming appointments with doctor details</returns>
    /// <response code="200">Upcoming appointments retrieved successfully</response>
    /// <response code="401">Unauthorized - invalid or missing token</response>
    /// <response code="500">Server error</response>
    [HttpGet("appointments/upcoming")]
    [ProducesResponseType(typeof(PatientAppointmentsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetUpcomingAppointments()
    {
        try
        {
            var patientId = GetPatientIdFromToken();
            if (string.IsNullOrEmpty(patientId))
                return Unauthorized(new ErrorResponse(false, "Invalid token"));

            var appointments = await _patientService.GetUpcomingAppointmentsAsync(patientId);
            return Ok(appointments);
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"Failed to retrieve upcoming appointments: {ex.Message}"));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"An unexpected error occurred: {ex.Message}"));
        }
    }

    /// <summary>
    /// Get patient's appointment history (date < today, all statuses)
    /// Includes COMPLETED, NO_SHOW, and CANCELLED appointments
    /// Ordered by appointment date (most recent first)
    /// </summary>
    /// <returns>List of past appointments with doctor details</returns>
    /// <response code="200">Appointment history retrieved successfully</response>
    /// <response code="401">Unauthorized - invalid or missing token</response>
    /// <response code="500">Server error</response>
    [HttpGet("appointments/history")]
    [ProducesResponseType(typeof(PatientAppointmentsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAppointmentHistory()
    {
        try
        {
            var patientId = GetPatientIdFromToken();
            if (string.IsNullOrEmpty(patientId))
                return Unauthorized(new ErrorResponse(false, "Invalid token"));

            var appointments = await _patientService.GetAppointmentHistoryAsync(patientId);
            return Ok(appointments);
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"Failed to retrieve appointment history: {ex.Message}"));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"An unexpected error occurred: {ex.Message}"));
        }
    }

    /// <summary>
    /// Cancel an appointment
    /// Patient can cancel any PENDING appointment anytime
    /// Cancellation reason is required and logged to audit trail
    /// </summary>
    /// <param name="request">Cancellation request (appointment ID and reason)</param>
    /// <returns>Updated appointment with CANCELLED status</returns>
    /// <response code="200">Appointment cancelled successfully</response>
    /// <response code="400">Validation error - appointment not PENDING or invalid reason</response>
    /// <response code="401">Unauthorized - invalid or missing token</response>
    /// <response code="404">Appointment not found or patient doesn't own it</response>
    /// <response code="500">Server error</response>
    [HttpPost("appointments/cancel")]
    [ProducesResponseType(typeof(BookAppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CancelAppointment([FromBody] CancelAppointmentRequest request)
    {
        try
        {
            if (request == null)
                return BadRequest(new ErrorResponse(false, "Request body cannot be empty"));

            var patientId = GetPatientIdFromToken();
            if (string.IsNullOrEmpty(patientId))
                return Unauthorized(new ErrorResponse(false, "Invalid token"));

            var result = await _patientService.CancelAppointmentAsync(patientId, request);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            // Validation errors (appointment not PENDING, invalid reason, etc.)
            return BadRequest(new ErrorResponse(false, ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            // Appointment not found or patient doesn't own it
            return NotFound(new ErrorResponse(false, ex.Message));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"Failed to cancel appointment: {ex.Message}"));
        }
    }

    /// <summary>
    /// Rate a completed appointment
    /// </summary>
    [HttpPost("appointments/{appointmentId}/rate")]
    [ProducesResponseType(typeof(RateAppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RateAppointment(string appointmentId, [FromBody] RateAppointmentRequest request)
    {
        try
        {
            if (request == null)
                return BadRequest(new ErrorResponse(false, "Request body cannot be empty"));

            var patientId = GetPatientIdFromToken();
            if (string.IsNullOrEmpty(patientId))
                return Unauthorized(new ErrorResponse(false, "Invalid token"));

            var result = await _patientService.RateAppointmentAsync(patientId, appointmentId, request);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse(false, ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ErrorResponse(false, ex.Message));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"Failed to rate appointment: {ex.Message}"));
        }
    }

    /// <summary>
    /// Get ratings for a doctor
    /// </summary>
    [HttpGet("doctors/{doctorId}/ratings")]
    [ProducesResponseType(typeof(DoctorRatingsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetDoctorRatings(string doctorId)
    {
        try
        {
            var result = await _patientService.GetDoctorRatingsAsync(doctorId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorResponse(false, $"Failed to retrieve ratings: {ex.Message}"));
        }
    }

    /// <summary>
    /// Extract patient ID from JWT token claims
    /// Returns null if patientId claim not found (401 will be returned)
    /// </summary>
    private string? GetPatientIdFromToken()
    {
        return User.FindFirst("userId")?.Value;
    }
}
