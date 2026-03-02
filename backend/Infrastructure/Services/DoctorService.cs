using Application.DTOs;
using Application.Interfaces;
using Application.Utilities;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Firebase;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// Service for managing doctor profile operations.
/// Handles retrieval, updates, and accepting appointments toggle with structured logging.
/// </summary>
public class DoctorService : IDoctorService
{
    private readonly IUserRepository _userRepository;
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly FirebaseClaimsManager _claimsManager;
    private readonly ILogger<DoctorService> _logger;

    public DoctorService(IUserRepository userRepository, IAppointmentRepository appointmentRepository, FirebaseClaimsManager claimsManager, ILogger<DoctorService> logger)
    {
        _userRepository = userRepository;
        _appointmentRepository = appointmentRepository;
        _claimsManager = claimsManager;
        _logger = logger;
    }

    /// <summary>
    /// Get doctor profile by ID
    /// </summary>
    public async Task<DoctorProfileResponse?> GetDoctorProfileAsync(string doctorId)
    {
        try
        {
            var doctor = await _userRepository.GetDoctorAsync(doctorId);
            if (doctor == null)
            {
                _logger.LogInformation("Doctor not found: {DoctorId}", doctorId);
                return null;
            }

            _logger.LogInformation("Retrieved doctor profile: {DoctorId}", doctorId);
            return MapToDoctorProfileResponse(doctor);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving doctor profile: {DoctorId}", doctorId);
            throw;
        }
    }

    /// <summary>
    /// Update doctor profile (name, phone, clinicAddress, consultationFee)
    /// Excludes: email (immutable), specialty (immutable), schedule (separate endpoint), acceptingAppointments (separate endpoint)
    /// </summary>
    public async Task<DoctorProfileResponse> UpdateDoctorProfileAsync(string doctorId, UpdateDoctorProfileRequest request)
    {
        try
        {
            // Get current doctor
            var doctor = await _userRepository.GetDoctorAsync(doctorId);
            if (doctor == null)
                throw new InvalidOperationException($"Doctor not found: {doctorId}");

            // Validate non-null updatable fields
            if (string.IsNullOrWhiteSpace(request.Name))
                throw new ArgumentException("Name cannot be empty");

            if (string.IsNullOrWhiteSpace(request.Phone))
                throw new ArgumentException("Phone cannot be empty");

            if (string.IsNullOrWhiteSpace(request.ClinicAddress))
                throw new ArgumentException("Clinic address cannot be empty");

            if (request.ConsultationFee < 0)
                throw new ArgumentException("Consultation fee cannot be negative");

            // Update only allowed fields
            doctor.Name = request.Name;
            doctor.Phone = request.Phone;
            doctor.ClinicAddress = request.ClinicAddress;
            doctor.ConsultationFee = request.ConsultationFee;
            doctor.UpdatedAt = DateTime.UtcNow;

            await _userRepository.UpdateDoctorAsync(doctor);

            _logger.LogInformation("Updated doctor profile: {DoctorId} by {DoctorId}", doctorId, doctorId);
            var updatedDoctor = await _userRepository.GetDoctorAsync(doctorId);
            return MapToDoctorProfileResponse(updatedDoctor!);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Validation error updating doctor profile: {DoctorId} - {Error}", doctorId, ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating doctor profile: {DoctorId}", doctorId);
            throw new InvalidOperationException($"Failed to update doctor profile: {ex.Message}", ex);
        }
    }

    public async Task<DoctorProfileResponse> UpdateDoctorScheduleAsync(string doctorId, ScheduleData newSchedule)
    {
        try
        {
            if (newSchedule == null)
                throw new ArgumentException("Schedule cannot be null");

            ScheduleValidator.ValidateSchedule(newSchedule);

            var doctor = await _userRepository.GetDoctorAsync(doctorId);
            if (doctor == null)
                throw new InvalidOperationException($"Doctor not found: {doctorId}");

            // future-only guard: don't modify any weekday that has a pending future appointment
            var upcoming = await _appointmentRepository.GetDoctorUpcomingAppointmentsAsync(doctorId, DateTime.UtcNow.Date);
            var daysWithAppointments = upcoming
                .Select(a => a.AppointmentDateTime.DayOfWeek.ToString())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var day in daysWithAppointments)
            {
                if (!doctor.Schedule.TryGetValue(day, out var oldDay) ||
                    !newSchedule.TryGetValue(day, out var newDay))
                    continue;

                bool changed = oldDay.Open != newDay.Open
                               || oldDay.StartTime != newDay.StartTime
                               || oldDay.EndTime != newDay.EndTime
                               || oldDay.Capacity != newDay.Capacity;
                if (changed)
                    throw new InvalidOperationException($"Cannot modify schedule for {day} because there are existing future appointments.");
            }

            doctor.Schedule = newSchedule;
            doctor.UpdatedAt = DateTime.UtcNow;

            await _userRepository.UpdateDoctorAsync(doctor);

            _logger.LogInformation("Updated doctor schedule: {DoctorId}", doctorId);
            var updatedDoctor = await _userRepository.GetDoctorAsync(doctorId);
            return MapToDoctorProfileResponse(updatedDoctor!);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Validation error updating doctor schedule: {DoctorId} - {Error}", doctorId, ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating doctor schedule: {DoctorId}", doctorId);
            throw new InvalidOperationException($"Failed to update doctor schedule: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Update doctor's appointment capacity for a specific day (non-destructive single-day update)
    /// Modifies only the capacity field, preserving schedule hours and open status
    /// Validates that new capacity is not less than current pending/completed/no-show appointments
    /// </summary>
    public async Task<DoctorProfileResponse> UpdateDoctorCapacityAsync(string doctorId, UpdateDoctorCapacityRequest request)
    {
        try
        {
            if (request == null)
                throw new ArgumentException("Request body cannot be null");

            if (string.IsNullOrWhiteSpace(request.DayName))
                throw new ArgumentException("Day name cannot be empty");

            var doctor = await _userRepository.GetDoctorAsync(doctorId);
            if (doctor == null)
                throw new InvalidOperationException($"Doctor not found: {doctorId}");

            // Get existing appointments for this day to count active ones
            var dayDate = GetNextOccurrenceOfDay(request.DayName);
            var appointmentsForDay = await _appointmentRepository.GetDoctorAppointmentsByDateAsync(doctorId, dayDate);

            // Count only active appointments (PENDING, COMPLETED, NO_SHOW)
            int activeCount = appointmentsForDay.Count(a =>
                a.Status == Domain.Enums.AppointmentStatus.PENDING ||
                a.Status == Domain.Enums.AppointmentStatus.COMPLETED ||
                a.Status == Domain.Enums.AppointmentStatus.NO_SHOW);

            // Validate capacity update constraints (includes same-day blocking)
            AppointmentValidator.ValidateCapacityUpdate(
                request.DayName,
                request.Capacity,
                doctor.Schedule,
                activeCount,
                dayDate);

            // Update only the capacity for the specified day
            if (doctor.Schedule.TryGetValue(request.DayName, out var dayInfo) && dayInfo != null)
            {
                dayInfo.Capacity = request.Capacity;
            }

            doctor.UpdatedAt = DateTime.UtcNow;
            await _userRepository.UpdateDoctorAsync(doctor);

            _logger.LogInformation("Updated doctor capacity: {DoctorId}, Day: {DayName}, NewCapacity: {NewCapacity}, PreviousAppointments: {ActiveCount}",
                doctorId, request.DayName, request.Capacity, activeCount);

            var updatedDoctor = await _userRepository.GetDoctorAsync(doctorId);
            return MapToDoctorProfileResponse(updatedDoctor!);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Validation error updating doctor capacity: {DoctorId} - {Error}", doctorId, ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating doctor capacity: {DoctorId}", doctorId);
            throw new InvalidOperationException($"Failed to update doctor capacity: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get the next occurrence of a specific day of week from today
    /// </summary>
    private static DateTime GetNextOccurrenceOfDay(string dayName)
    {
        try
        {
            var today = DateTime.UtcNow.Date;

            // Parse the day name
            if (!Enum.TryParse<DayOfWeek>(dayName, true, out var targetDay))
                throw new ArgumentException($"Invalid day name: {dayName}");

            // Find next occurrence of the day (if today is that day, return today; otherwise next week's occurrence)
            var daysAhead = (int)targetDay - (int)today.DayOfWeek;
            if (daysAhead < 0)
            {
                daysAhead += 7;
            }

            return today.AddDays(daysAhead);
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ArgumentException($"Failed to parse day: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Toggle doctor's accepting appointments status
    /// Updates both Firestore and Firebase custom claims for immediate JWT token consistency
    /// </summary>
    public async Task<AcceptingAppointmentsResponse> ToggleAcceptingAppointmentsAsync(string doctorId, bool acceptingAppointments)
    {
        try
        {
            var doctor = await _userRepository.GetDoctorAsync(doctorId);
            if (doctor == null)
                throw new InvalidOperationException($"Doctor not found: {doctorId}");

            doctor.AcceptingAppointments = acceptingAppointments;
            doctor.UpdatedAt = DateTime.UtcNow;

            // Update Firestore document
            await _userRepository.UpdateDoctorAsync(doctor);

            // Update Firebase custom claims to ensure JWT token is consistent
            var claims = FirebaseClaimsManager.BuildDoctorClaims(doctorId, doctor.Email, doctor.Specialty);
            claims["acceptingAppointments"] = acceptingAppointments;
            await _claimsManager.SetCustomClaimsAsync(doctorId, claims);

            _logger.LogInformation("Toggled accepting appointments for doctor: {DoctorId} - Status: {AcceptingAppointments}",
                doctorId, acceptingAppointments);

            return new AcceptingAppointmentsResponse(
                doctorId,
                acceptingAppointments,
                doctor.UpdatedAt
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling accepting appointments for doctor: {DoctorId}", doctorId);
            throw new InvalidOperationException($"Failed to toggle accepting appointments: {ex.Message}", ex);
        }
    }

    private DoctorProfileResponse MapToDoctorProfileResponse(Doctor doctor)
    {
        return new DoctorProfileResponse(
            Id: doctor.Id,
            Email: doctor.Email,
            Name: doctor.Name,
            Phone: doctor.Phone,
            Specialty: doctor.Specialty,
            ClinicAddress: doctor.ClinicAddress,
            ConsultationFee: doctor.ConsultationFee,
            Schedule: doctor.Schedule,
            AcceptingAppointments: doctor.AcceptingAppointments,
            RatingScore: doctor.RatingScore,
            TotalRatings: doctor.TotalRatings,
            CreatedAt: doctor.CreatedAt,
            UpdatedAt: doctor.UpdatedAt
        );
    }

    /// <summary>
    /// Search for doctors where acceptingAppointments = true.
    /// Optionally filters by specialty (case-insensitive, in-memory).
    /// </summary>
    public async Task<List<DoctorSearchResponse>> SearchDoctorsAsync(string? specialty = null)
    {
        try
        {
            _logger.LogInformation("Searching doctors. Specialty filter: {Specialty}", specialty ?? "none");

            // Always fetch only accepting doctors from Firestore
            var doctors = await _userRepository.SearchDoctorsAsync(
                specialty: null,               // specialty filtering done in-memory (case-insensitive)
                acceptingAppointments: true);  // always filter to accepting only

            // Apply case-insensitive specialty filter in memory
            if (!string.IsNullOrWhiteSpace(specialty))
            {
                var lowerSpecialty = specialty.Trim().ToLowerInvariant();
                doctors = doctors
                    .Where(d => d.Specialty.ToLowerInvariant().Contains(lowerSpecialty))
                    .ToList();
            }

            _logger.LogInformation("Doctor search returned {Count} results", doctors.Count);

            return doctors.Select(d => new DoctorSearchResponse(
                Id: d.Id,
                Name: d.Name,
                Specialty: d.Specialty,
                ClinicAddress: d.ClinicAddress,
                ConsultationFee: d.ConsultationFee,
                RatingScore: d.RatingScore,
                TotalRatings: d.TotalRatings
            )).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching doctors");
            throw new InvalidOperationException($"Failed to search doctors: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get a doctor's public detail profile by ID.
    /// Returns public-facing fields only. Returns profile regardless of acceptingAppointments status.
    /// </summary>
    public async Task<DoctorDetailResponse?> GetDoctorDetailAsync(string doctorId)
    {
        try
        {
            _logger.LogInformation("Retrieving doctor detail. DoctorId: {DoctorId}", doctorId);

            var doctor = await _userRepository.GetDoctorAsync(doctorId);
            if (doctor == null)
            {
                _logger.LogWarning("Doctor not found for detail view. DoctorId: {DoctorId}", doctorId);
                return null;
            }

            return new DoctorDetailResponse(
                Id: doctor.Id,
                Name: doctor.Name,
                Specialty: doctor.Specialty,
                ClinicAddress: doctor.ClinicAddress,
                ConsultationFee: doctor.ConsultationFee,
                RatingScore: doctor.RatingScore,
                TotalRatings: doctor.TotalRatings
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving doctor detail. DoctorId: {DoctorId}", doctorId);
            throw new InvalidOperationException($"Failed to get doctor detail: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get available appointment slots for a doctor on a specific date
    /// </summary>
    public async Task<AvailableSlotsResponse> GetAvailableSlotsAsync(string doctorId, DateTime appointmentDate)
    {
        try
        {
            _logger.LogInformation("Getting available slots for doctor: {DoctorId}, Date: {AppointmentDate}",
                doctorId, appointmentDate.Date);

            // Validate appointment date
            ValidateAppointmentDate(appointmentDate);

            // Get doctor profile
            var doctor = await _userRepository.GetDoctorAsync(doctorId);
            if (doctor == null)
            {
                _logger.LogWarning("Doctor not found: {DoctorId}", doctorId);
                throw new InvalidOperationException($"Doctor not found: {doctorId}");
            }

            // Parse schedule and calculate available slots
            // count existing appointments for this date (PENDING, COMPLETED, NO-SHOW)
            var dailyAppointments = await _appointmentRepository.GetDoctorAppointmentsByDateAsync(doctorId, appointmentDate.Date);
            int bookedCount = dailyAppointments.Count(a =>
                a.Status == Domain.Enums.AppointmentStatus.PENDING ||
                a.Status == Domain.Enums.AppointmentStatus.COMPLETED ||
                a.Status == Domain.Enums.AppointmentStatus.NO_SHOW);

            var availableSlots = ScheduleSlotCalculator.CalculateAvailableSlots(
                doctor.Schedule,
                appointmentDate,
                bookedCount);

            // Get day of week name for display
            string dayOfWeek = appointmentDate.ToString("dddd");

            // Extract capacity from schedule
            int dailyCapacity = ExtractCapacityFromSchedule(doctor.Schedule, dayOfWeek);

            _logger.LogInformation("Available slots calculated for doctor: {DoctorId}, Slots: {SlotCount}, Day: {DayOfWeek}",
                doctorId, availableSlots.Count, dayOfWeek);

            return new AvailableSlotsResponse(
                DoctorId: doctorId,
                DoctorName: doctor.Name,
                AppointmentDate: appointmentDate,
                DayOfWeek: dayOfWeek,
                DailyCapacity: dailyCapacity,
                BookedCount: bookedCount,
                TotalRemainingCapacity: dailyCapacity - bookedCount,
                AvailableSlots: availableSlots
            );
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Validation error getting available slots for doctor: {DoctorId} - {Error}",
                doctorId, ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting available slots for doctor: {DoctorId}", doctorId);
            throw new InvalidOperationException($"Failed to get available slots: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Validate appointment date constraints
    /// </summary>
    private static void ValidateAppointmentDate(DateTime appointmentDate)
    {
        var today = DateTime.UtcNow.Date;
        var maxDate = today.AddDays(30);

        if (appointmentDate.Date < today)
            throw new ArgumentException("Appointment date cannot be in the past");

        if (appointmentDate.Date > maxDate)
            throw new ArgumentException("Appointment date cannot be more than 30 days in the future");
    }

    /// <summary>
    /// Extract daily capacity from schedule object for a specific day
    /// </summary>
    private static int ExtractCapacityFromSchedule(ScheduleData schedule, string dayName)
    {
        if (schedule == null)
            return 0;

        if (schedule.TryGetValue(dayName, out var dayInfo) && dayInfo != null)
        {
            return dayInfo.Capacity;
        }

        return 0;
    }

    /// <summary>
    /// Cancel an appointment as a doctor
    /// DESIGN DECISION: Doctor can cancel any PENDING appointment anytime (no time window restrictions).
    /// No advance notice requirement. This is intentional for system simplicity and operational flexibility.
    /// Can cancel appointments for any patient assigned to them.
    /// Adds an entry to the appointment's audit log
    /// </summary>
    public async Task<BookAppointmentResponse> CancelAppointmentAsync(string doctorId, CancelAppointmentRequest request)
    {
        try
        {
            _logger.LogInformation("Cancelling appointment. DoctorId: {DoctorId}, AppointmentId: {AppointmentId}, Reason: {Reason}",
                doctorId, request.AppointmentId, request.CancellationReason);

            if (string.IsNullOrWhiteSpace(request.AppointmentId))
                throw new ArgumentException("Appointment ID cannot be empty");

            // Fetch appointment
            var appointment = await _appointmentRepository.GetAppointmentAsync(request.AppointmentId);
            if (appointment == null)
                throw new InvalidOperationException($"Appointment not found: {request.AppointmentId}");

            // Verify doctor owns this appointment
            if (appointment.DoctorId != doctorId)
                throw new InvalidOperationException("You can only cancel appointments assigned to you");

            // Validate cancellation constraints
            AppointmentValidator.ValidateCancellationRequest(appointment, request.CancellationReason);

            // Update appointment status and add audit log entry
            appointment.Status = AppointmentStatus.CANCELLED;
            appointment.CancellationReason = request.CancellationReason;
            appointment.CancelledBy = $"doctor:{doctorId}";

            // Add audit log entry
            appointment.LastActionLog.Add(new AppointmentAction
            {
                Timestamp = DateTime.UtcNow,
                Action = "Cancelled",
                PerformedBy = $"doctor:{doctorId}"
            });

            await _appointmentRepository.UpdateAppointmentAsync(appointment);

            _logger.LogInformation("Appointment cancelled successfully by doctor. DoctorId: {DoctorId}, AppointmentId: {AppointmentId}",
                doctorId, request.AppointmentId);

            // Get doctor info for response
            var doctor = await _userRepository.GetDoctorAsync(appointment.DoctorId);

            return new BookAppointmentResponse(
                AppointmentId: appointment.Id,
                DoctorId: appointment.DoctorId,
                DoctorName: doctor?.Name ?? "Unknown",
                DoctorSpecialty: doctor?.Specialty ?? "Unknown",
                ClinicAddress: doctor?.ClinicAddress ?? "Unknown",
                PatientId: appointment.PatientId,
                AppointmentDateTime: appointment.AppointmentDateTime,
                QueueNumber: appointment.QueueNumber,
                ConsultationFee: appointment.ConsultationFee,
                Status: appointment.Status.ToString(),
                CreatedAt: appointment.CreatedAt,
                CancellationReason: appointment.CancellationReason,
                CancelledBy: appointment.CancelledBy
            );
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Validation error cancelling appointment. DoctorId: {DoctorId}, AppointmentId: {AppointmentId} - {Error}",
                doctorId, request.AppointmentId, ex.Message);
            throw;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Error cancelling appointment. DoctorId: {DoctorId}, AppointmentId: {AppointmentId} - {Error}",
                doctorId, request.AppointmentId, ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling appointment. DoctorId: {DoctorId}, AppointmentId: {AppointmentId}",
                doctorId, request.AppointmentId);
            throw new InvalidOperationException($"Failed to cancel appointment: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get today's appointment queue for a doctor
    /// Returns all appointments for today ordered by queue number
    /// </summary>
    public async Task<DoctorAppointmentsResponse> GetTodayQueueAsync(string doctorId)
    {
        try
        {
            var today = DateTime.UtcNow.Date;
            _logger.LogInformation("Getting today's queue for doctor: {DoctorId}, Date: {Today}", doctorId, today);

            // Get all appointments for today
            var appointments = await _appointmentRepository.GetDoctorAppointmentsByDateAsync(doctorId, today);

            // Order by queue number
            var orderedAppointments = appointments.OrderBy(a => a.QueueNumber).ToList();

            _logger.LogInformation("Retrieved {Count} appointments for today's queue. DoctorId: {DoctorId}",
                orderedAppointments.Count, doctorId);

            return new DoctorAppointmentsResponse(
                Appointments: orderedAppointments.Select(MapToQueueAppointmentResponse).ToList(),
                TotalCount: orderedAppointments.Count,
                Date: today
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting today's queue for doctor: {DoctorId}", doctorId);
            throw new InvalidOperationException($"Failed to get today's queue: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get future appointments for a doctor (from tomorrow onwards)
    /// Returns appointments ordered by date and queue number
    /// </summary>
    public async Task<DoctorAppointmentsResponse> GetFutureAppointmentsAsync(string doctorId)
    {
        try
        {
            var tomorrow = DateTime.UtcNow.Date.AddDays(1);
            _logger.LogInformation("Getting future appointments for doctor: {DoctorId}, FromDate: {Tomorrow}",
                doctorId, tomorrow);

            // Get all appointments from tomorrow onwards
            var appointments = await _appointmentRepository.GetDoctorUpcomingAppointmentsAsync(doctorId, tomorrow);

            // Order by date, then queue number
            var orderedAppointments = appointments
                .OrderBy(a => a.AppointmentDateTime.Date)
                .ThenBy(a => a.QueueNumber)
                .ToList();

            _logger.LogInformation("Retrieved {Count} future appointments. DoctorId: {DoctorId}",
                orderedAppointments.Count, doctorId);

            return new DoctorAppointmentsResponse(
                Appointments: orderedAppointments.Select(MapToQueueAppointmentResponse).ToList(),
                TotalCount: orderedAppointments.Count
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting future appointments for doctor: {DoctorId}", doctorId);
            throw new InvalidOperationException($"Failed to get future appointments: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Update appointment status (PENDING → COMPLETED or NO_SHOW)
    /// Validates status transitions and updates lastActionLog
    /// </summary>
    public async Task<UpdateAppointmentStatusResponse> UpdateAppointmentStatusAsync(string doctorId, UpdateAppointmentStatusRequest request)
    {
        try
        {
            _logger.LogInformation("Updating appointment status. DoctorId: {DoctorId}, AppointmentId: {AppointmentId}, NewStatus: {NewStatus}",
                doctorId, request.AppointmentId, request.NewStatus);

            if (string.IsNullOrWhiteSpace(request.AppointmentId))
                throw new ArgumentException("Appointment ID cannot be empty");

            if (string.IsNullOrWhiteSpace(request.NewStatus))
                throw new ArgumentException("New status cannot be empty");

            // Parse and validate new status
            if (!Enum.TryParse<AppointmentStatus>(request.NewStatus, true, out var newStatus))
                throw new ArgumentException($"Invalid status: {request.NewStatus}");

            // Only allow COMPLETED or NO_SHOW
            if (newStatus != AppointmentStatus.COMPLETED && newStatus != AppointmentStatus.NO_SHOW)
                throw new ArgumentException("Can only update status to COMPLETED or NO_SHOW");

            // Fetch appointment
            var appointment = await _appointmentRepository.GetAppointmentAsync(request.AppointmentId);
            if (appointment == null)
                throw new InvalidOperationException($"Appointment not found: {request.AppointmentId}");

            // Verify doctor owns this appointment
            if (appointment.DoctorId != doctorId)
                throw new InvalidOperationException("You can only update appointments assigned to you");

            // Validate status transition (only PENDING can be updated)
            if (appointment.Status != AppointmentStatus.PENDING)
                throw new ArgumentException($"Cannot update appointment with status {appointment.Status}. Only PENDING appointments can be updated.");

            // Update status
            appointment.Status = newStatus;
            appointment.UpdatedAt = DateTime.UtcNow;

            // Add audit log entry
            string actionText = newStatus == AppointmentStatus.COMPLETED ? "Completed" : "Marked as No-Show";
            appointment.LastActionLog.Add(new AppointmentAction
            {
                Timestamp = DateTime.UtcNow,
                Action = actionText,
                PerformedBy = $"doctor:{doctorId}"
            });

            await _appointmentRepository.UpdateAppointmentAsync(appointment);

            _logger.LogInformation("Appointment status updated successfully. DoctorId: {DoctorId}, AppointmentId: {AppointmentId}, NewStatus: {NewStatus}",
                doctorId, request.AppointmentId, newStatus);

            return new UpdateAppointmentStatusResponse(
                AppointmentId: appointment.Id,
                Status: appointment.Status.ToString(),
                UpdatedAt: appointment.UpdatedAt,
                Message: $"Appointment status updated to {appointment.Status}"
            );
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Validation error updating appointment status. DoctorId: {DoctorId}, AppointmentId: {AppointmentId} - {Error}",
                doctorId, request.AppointmentId, ex.Message);
            throw;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Error updating appointment status. DoctorId: {DoctorId}, AppointmentId: {AppointmentId} - {Error}",
                doctorId, request.AppointmentId, ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating appointment status. DoctorId: {DoctorId}, AppointmentId: {AppointmentId}",
                doctorId, request.AppointmentId);
            throw new InvalidOperationException($"Failed to update appointment status: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Map appointment to queue appointment response with patient information
    /// </summary>
    private QueueAppointmentResponse MapToQueueAppointmentResponse(Appointment appointment)
    {
        return new QueueAppointmentResponse(
            AppointmentId: appointment.Id,
            PatientId: appointment.PatientId,
            PatientName: appointment.PatientData?.Name ?? "Unknown",
            PatientPhone: appointment.PatientData?.Phone ?? "Unknown",
            PatientBloodType: appointment.PatientData?.BloodType ?? "Unknown",
            PatientDateOfBirth: appointment.PatientData?.DateOfBirth ?? DateTime.MinValue,
            AppointmentDateTime: appointment.AppointmentDateTime,
            QueueNumber: appointment.QueueNumber,
            ConsultationFee: appointment.ConsultationFee,
            Status: appointment.Status.ToString(),
            CreatedAt: appointment.CreatedAt
        );
    }
}
