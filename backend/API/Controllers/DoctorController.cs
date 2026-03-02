using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.Interfaces;

namespace API.Controllers;

[ApiController]
[Route("api/doctor")]
[Authorize(Roles = "doctor")]
public class DoctorController : ControllerBase
{
    private readonly IDoctorService _doctorService;

    public DoctorController(IDoctorService doctorService)
    {
        _doctorService = doctorService;
    }

    /// <summary>
    /// Get doctor profile (authenticated doctor only - retrieves own profile)
    /// </summary>
    [HttpGet("profile")]
    public async Task<ActionResult<DoctorProfileResponse>> GetProfile()
    {
        var doctorId = User.FindFirst("userId")?.Value;
        if (string.IsNullOrEmpty(doctorId))
            return Unauthorized(new ErrorResponse(false, "Invalid token"));

        try
        {
            var profile = await _doctorService.GetDoctorProfileAsync(doctorId);
            if (profile == null)
                return NotFound(new ErrorResponse(false, "Doctor profile not found"));

            return Ok(profile);
        }
        catch
        {
            return StatusCode(500, new ErrorResponse(false, "Error retrieving profile"));
        }
    }

    /// <summary>
    /// Update doctor profile (name, phone, clinicAddress, consultationFee)
    /// Immutable fields: email, specialty, schedule
    /// Separate endpoint: accepting appointments toggle
    /// </summary>
    [HttpPut("profile")]
    public async Task<ActionResult<DoctorProfileResponse>> UpdateProfile([FromBody] UpdateDoctorProfileRequest request)
    {
        var doctorId = User.FindFirst("userId")?.Value;
        if (string.IsNullOrEmpty(doctorId))
            return Unauthorized(new ErrorResponse(false, "Invalid token"));

        try
        {
            var updatedProfile = await _doctorService.UpdateDoctorProfileAsync(doctorId, request);
            return Ok(updatedProfile);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse(false, ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ErrorResponse(false, ex.Message));
        }
        catch
        {
            return StatusCode(500, new ErrorResponse(false, "Error updating profile"));
        }
    }

    [HttpPut("schedule")]
    public async Task<ActionResult<DoctorProfileResponse>> UpdateSchedule([FromBody] UpdateDoctorScheduleRequest request)
    {
        var doctorId = User.FindFirst("userId")?.Value;
        if (string.IsNullOrEmpty(doctorId))
            return Unauthorized(new ErrorResponse(false, "Invalid token"));

        try
        {
            if (request == null)
                return BadRequest(new ErrorResponse(false, "Request body cannot be empty"));

            var updatedProfile = await _doctorService.UpdateDoctorScheduleAsync(doctorId, request.Schedule);
            return Ok(updatedProfile);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse(false, ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ErrorResponse(false, ex.Message));
        }
        catch
        {
            return StatusCode(500, new ErrorResponse(false, "Error updating schedule"));
        }
    }

    /// <summary>
    /// Update appointment capacity for a specific day
    /// Modifies only the capacity, preserving hours and open status
    /// Cannot reduce capacity below current appointments count
    /// </summary>
    [HttpPut("capacity")]
    public async Task<ActionResult<DoctorProfileResponse>> UpdateCapacity([FromBody] UpdateDoctorCapacityRequest request)
    {
        var doctorId = User.FindFirst("userId")?.Value;
        if (string.IsNullOrEmpty(doctorId))
            return Unauthorized(new ErrorResponse(false, "Invalid token"));

        try
        {
            if (request == null)
                return BadRequest(new ErrorResponse(false, "Request body cannot be empty"));

            var updatedProfile = await _doctorService.UpdateDoctorCapacityAsync(doctorId, request);
            return Ok(updatedProfile);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse(false, ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ErrorResponse(false, ex.Message));
        }
        catch
        {
            return StatusCode(500, new ErrorResponse(false, "Error updating capacity"));
        }
    }

    /// <summary>
    /// Toggle accepting appointments status
    /// </summary>
    [HttpPut("accepting-appointments")]
    public async Task<ActionResult<AcceptingAppointmentsResponse>> ToggleAcceptingAppointments([FromBody] ToggleAcceptingAppointmentsRequest request)
    {
        var doctorId = User.FindFirst("userId")?.Value;
        if (string.IsNullOrEmpty(doctorId))
            return Unauthorized(new ErrorResponse(false, "Invalid token"));

        try
        {
            var result = await _doctorService.ToggleAcceptingAppointmentsAsync(doctorId, request.AcceptingAppointments);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ErrorResponse(false, ex.Message));
        }
        catch
        {
            return StatusCode(500, new ErrorResponse(false, "Error updating accepting appointments status"));
        }
    }

    /// <summary>
    /// Cancel an appointment
    /// Doctor can cancel any PENDING appointment anytime (for any assigned patient)
    /// Cancellation reason is required and logged to audit trail
    /// </summary>
    [HttpPost("appointments/cancel")]
    public async Task<ActionResult<BookAppointmentResponse>> CancelAppointment([FromBody] CancelAppointmentRequest request)
    {
        var doctorId = User.FindFirst("userId")?.Value;
        if (string.IsNullOrEmpty(doctorId))
            return Unauthorized(new ErrorResponse(false, "Invalid token"));

        try
        {
            if (request == null)
                return BadRequest(new ErrorResponse(false, "Request body cannot be empty"));

            var result = await _doctorService.CancelAppointmentAsync(doctorId, request);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            // Validation errors (appointment not PENDING, invalid reason, etc.)
            return BadRequest(new ErrorResponse(false, ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            // Appointment not found or doctor doesn't own it
            return NotFound(new ErrorResponse(false, ex.Message));
        }
        catch
        {
            return StatusCode(500, new ErrorResponse(false, "Error cancelling appointment"));
        }
    }

    /// <summary>
    /// Get today's appointment queue
    /// Returns all appointments for today ordered by queue number
    /// Includes patient information snapshot for doctor's reference
    /// </summary>
    [HttpGet("appointments/today")]
    public async Task<ActionResult<DoctorAppointmentsResponse>> GetTodayQueue()
    {
        var doctorId = User.FindFirst("userId")?.Value;
        if (string.IsNullOrEmpty(doctorId))
            return Unauthorized(new ErrorResponse(false, "Invalid token"));

        try
        {
            var result = await _doctorService.GetTodayQueueAsync(doctorId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ErrorResponse(false, ex.Message));
        }
        catch
        {
            return StatusCode(500, new ErrorResponse(false, "Error retrieving today's queue"));
        }
    }

    /// <summary>
    /// Get future appointments (from tomorrow onwards)
    /// Returns appointments ordered by date and queue number
    /// Includes patient information snapshot for doctor's reference
    /// </summary>
    [HttpGet("appointments/future")]
    public async Task<ActionResult<DoctorAppointmentsResponse>> GetFutureAppointments()
    {
        var doctorId = User.FindFirst("userId")?.Value;
        if (string.IsNullOrEmpty(doctorId))
            return Unauthorized(new ErrorResponse(false, "Invalid token"));

        try
        {
            var result = await _doctorService.GetFutureAppointmentsAsync(doctorId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ErrorResponse(false, ex.Message));
        }
        catch
        {
            return StatusCode(500, new ErrorResponse(false, "Error retrieving future appointments"));
        }
    }

    /// <summary>
    /// Update appointment status (PENDING → COMPLETED or NO_SHOW)
    /// Validates status transitions and updates audit log
    /// Only PENDING appointments can be updated
    /// </summary>
    [HttpPut("appointments/status")]
    public async Task<ActionResult<UpdateAppointmentStatusResponse>> UpdateAppointmentStatus([FromBody] UpdateAppointmentStatusRequest request)
    {
        var doctorId = User.FindFirst("userId")?.Value;
        if (string.IsNullOrEmpty(doctorId))
            return Unauthorized(new ErrorResponse(false, "Invalid token"));

        try
        {
            if (request == null)
                return BadRequest(new ErrorResponse(false, "Request body cannot be empty"));

            var result = await _doctorService.UpdateAppointmentStatusAsync(doctorId, request);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            // Validation errors (invalid status, invalid transition, etc.)
            return BadRequest(new ErrorResponse(false, ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            // Appointment not found or doctor doesn't own it
            return NotFound(new ErrorResponse(false, ex.Message));
        }
        catch
        {
            return StatusCode(500, new ErrorResponse(false, "Error updating appointment status"));
        }
    }
}
