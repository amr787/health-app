using Application.DTOs;
using Application.Interfaces;
using Application.Utilities;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// Service for managing patient profile operations.
/// Handles retrieval and updates with structured logging.
/// </summary>
public class PatientService : IPatientService
{
    private readonly IUserRepository _repository;
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IRatingRepository _ratingRepository;
    private readonly ILogger<PatientService> _logger;

    public PatientService(
        IUserRepository repository,
        IAppointmentRepository appointmentRepository,
        IRatingRepository ratingRepository,
        ILogger<PatientService> logger)
    {
        _repository = repository;
        _appointmentRepository = appointmentRepository;
        _ratingRepository = ratingRepository;
        _logger = logger;
    }

    /// <summary>
    /// Get patient profile by ID with logging
    /// </summary>
    public async Task<PatientProfileResponse> GetPatientProfileAsync(string patientId)
    {
        try
        {
            _logger.LogInformation("Retrieving patient profile. PatientId: {PatientId}", patientId);

            var patient = await _repository.GetPatientAsync(patientId);

            if (patient == null)
            {
                _logger.LogWarning("Patient not found. PatientId: {PatientId}", patientId);
                throw new InvalidOperationException("Patient not found");
            }

            _logger.LogInformation("Patient profile retrieved successfully. PatientId: {PatientId}", patientId);

            return MapToResponse(patient);
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve patient profile. PatientId: {PatientId}, Error: {ErrorMessage}",
                patientId, ex.Message);
            throw new InvalidOperationException($"Failed to retrieve patient profile: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Update patient profile (name, phone, blood type, date of birth)
    /// </summary>
    public async Task<PatientProfileResponse> UpdatePatientProfileAsync(string patientId, UpdatePatientRequest request)
    {
        try
        {
            _logger.LogInformation("Updating patient profile. PatientId: {PatientId}, Action: UpdateProfile", patientId);

            // Validate input
            ValidateUpdateInput(request);

            // Get current patient to preserve email and creation timestamp
            var currentPatient = await _repository.GetPatientAsync(patientId);
            if (currentPatient == null)
            {
                _logger.LogWarning("Patient not found for update. PatientId: {PatientId}", patientId);
                throw new InvalidOperationException("Patient not found");
            }

            // Create updated patient entity (email is immutable)
            var updatedPatient = new Patient
            {
                Id = patientId,
                Email = currentPatient.Email, // Immutable
                Name = request.Name,
                Phone = request.Phone,
                BloodType = request.BloodType,
                DateOfBirth = request.DateOfBirth,
                MedicalHistory = currentPatient.MedicalHistory, // Preserve existing
                CreatedAt = currentPatient.CreatedAt, // Immutable
                UpdatedAt = DateTime.UtcNow
            };

            await _repository.UpdatePatientAsync(updatedPatient);

            _logger.LogInformation("Patient profile updated successfully. PatientId: {PatientId}, Action: UpdateProfile", patientId);

            return MapToResponse(updatedPatient);
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update patient profile. PatientId: {PatientId}, Error: {ErrorMessage}",
                patientId, ex.Message);
            throw new InvalidOperationException($"Failed to update patient profile: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Update patient medical history only
    /// </summary>
    public async Task<PatientProfileResponse> UpdateMedicalHistoryAsync(string patientId, UpdateMedicalHistoryRequest request)
    {
        try
        {
            _logger.LogInformation("Updating medical history. PatientId: {PatientId}, Action: UpdateMedicalHistory", patientId);

            // Get current patient
            var currentPatient = await _repository.GetPatientAsync(patientId);
            if (currentPatient == null)
            {
                _logger.LogWarning("Patient not found for medical history update. PatientId: {PatientId}", patientId);
                throw new InvalidOperationException("Patient not found");
            }

            // Update only medical history
            var updatedPatient = new Patient
            {
                Id = patientId,
                Email = currentPatient.Email, // Immutable
                Name = currentPatient.Name,
                Phone = currentPatient.Phone,
                BloodType = currentPatient.BloodType,
                DateOfBirth = currentPatient.DateOfBirth,
                MedicalHistory = request.MedicalHistory ?? "",
                CreatedAt = currentPatient.CreatedAt, // Immutable
                UpdatedAt = DateTime.UtcNow
            };

            await _repository.UpdatePatientAsync(updatedPatient);

            _logger.LogInformation("Medical history updated successfully. PatientId: {PatientId}, Action: UpdateMedicalHistory", patientId);

            return MapToResponse(updatedPatient);
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update medical history. PatientId: {PatientId}, Error: {ErrorMessage}",
                patientId, ex.Message);
            throw new InvalidOperationException($"Failed to update medical history: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Validate update request input
    /// </summary>
    private static void ValidateUpdateInput(UpdatePatientRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Name is required");

        if (string.IsNullOrWhiteSpace(request.Phone))
            throw new ArgumentException("Phone is required");

        if (string.IsNullOrWhiteSpace(request.BloodType))
            throw new ArgumentException("Blood type is required");

        if (request.DateOfBirth >= DateTime.UtcNow)
            throw new ArgumentException("Date of birth must be in the past");
    }

    /// <summary>
    /// Map Patient entity to PatientProfileResponse
    /// </summary>
    private static PatientProfileResponse MapToResponse(Patient patient)
    {
        return new PatientProfileResponse(
            Id: patient.Id,
            Email: patient.Email,
            Name: patient.Name,
            Phone: patient.Phone,
            BloodType: patient.BloodType,
            DateOfBirth: patient.DateOfBirth,
            MedicalHistory: patient.MedicalHistory,
            CreatedAt: patient.CreatedAt,
            UpdatedAt: patient.UpdatedAt
        );
    }

    /// <summary>
    /// Book an appointment with a doctor (date-only, queue order determines position)
    /// </summary>
    public async Task<BookAppointmentResponse> BookAppointmentAsync(string patientId, BookAppointmentRequest request)
    {
        try
        {
            _logger.LogInformation("Booking appointment. PatientId: {PatientId}, DoctorId: {DoctorId}, Date: {Date}",
                patientId, request.DoctorId, request.AppointmentDate.Date);

            // Validate inputs
            if (string.IsNullOrWhiteSpace(request.DoctorId))
                throw new ArgumentException("Doctor ID is required");

            // Get doctor
            var doctor = await _repository.GetDoctorAsync(request.DoctorId);
            if (doctor == null)
                throw new InvalidOperationException($"Doctor not found: {request.DoctorId}");

            // Get existing appointments for this doctor on this date
            var existingAppointments = await _appointmentRepository.GetDoctorAppointmentsByDateAsync(
                request.DoctorId,
                request.AppointmentDate);

            // Validate appointment booking constraints (date-only, no time required)
            AppointmentValidator.ValidateAppointmentBooking(
                doctor,
                patientId,
                request.AppointmentDate,
                existingAppointments);

            // Calculate queue number
            int queueNumber = QueueManager.CalculateNextQueueNumber(
                request.DoctorId,
                request.AppointmentDate,
                existingAppointments);

            // Get patient data for snapshot
            var patient = await _repository.GetPatientAsync(patientId);
            if (patient == null)
                throw new InvalidOperationException($"Patient not found: {patientId}");

            // Create appointment with date-only (time set to 00:00) and snapshot/audit fields
            var appointment = new Appointment
            {
                Id = Guid.NewGuid().ToString(),
                DoctorId = request.DoctorId,
                PatientId = patientId,
                AppointmentDateTime = request.AppointmentDate.Date, // Date only, no time
                QueueNumber = queueNumber,
                Status = AppointmentStatus.PENDING,
                ConsultationFee = doctor.ConsultationFee,
                // Snapshot data
                PatientData = new PatientDataSnapshot
                {
                    Id = patient.Id,
                    Name = patient.Name,
                    Phone = patient.Phone,
                    BloodType = patient.BloodType,
                    DateOfBirth = patient.DateOfBirth
                },
                DoctorName = doctor.Name,
                DoctorSpecialty = doctor.Specialty,
                DoctorAddress = doctor.ClinicAddress,
                FeeSnapshot = doctor.ConsultationFee,
                // Audit trail
                LastActionLog = new List<AppointmentAction>
                {
                    new AppointmentAction
                    {
                        Timestamp = DateTime.UtcNow,
                        Action = "Booked",
                        PerformedBy = patientId
                    }
                },
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _appointmentRepository.CreateAppointmentAsync(appointment);

            _logger.LogInformation("Appointment booked successfully. AppointmentId: {AppointmentId}, QueueNumber: {QueueNumber}",
                appointment.Id, queueNumber);

            return new BookAppointmentResponse(
                AppointmentId: appointment.Id,
                DoctorId: doctor.Id,
                DoctorName: doctor.Name,
                DoctorSpecialty: doctor.Specialty,
                ClinicAddress: doctor.ClinicAddress,
                PatientId: patientId,
                AppointmentDateTime: appointment.AppointmentDateTime,
                QueueNumber: queueNumber,
                ConsultationFee: doctor.ConsultationFee,
                Status: appointment.Status.ToString(),
                CreatedAt: appointment.CreatedAt
            );
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Validation error booking appointment. PatientId: {PatientId} - {Error}",
                patientId, ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error booking appointment. PatientId: {PatientId}", patientId);
            throw new InvalidOperationException($"Failed to book appointment: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get patient's upcoming appointments (PENDING status, future dates)
    /// </summary>
    public async Task<PatientAppointmentsResponse> GetUpcomingAppointmentsAsync(string patientId)
    {
        try
        {
            _logger.LogInformation("Retrieving upcoming appointments. PatientId: {PatientId}", patientId);

            var appointments = await _appointmentRepository.GetPatientAppointmentsAsync(patientId);

            // Filter: only PENDING status and date >= today
            var today = DateTime.UtcNow.Date;
            var upcomingAppointments = appointments
                .Where(a => a.Status == AppointmentStatus.PENDING &&
                           a.AppointmentDateTime.Date >= today)
                .OrderBy(a => a.AppointmentDateTime)  // Soonest first
                .ToList();

            _logger.LogInformation("Retrieved {Count} upcoming appointments. PatientId: {PatientId}",
                upcomingAppointments.Count, patientId);

            var appointmentItems = new List<AppointmentListItemResponse>();
            foreach (var apt in upcomingAppointments)
            {
                var doctor = await _repository.GetDoctorAsync(apt.DoctorId);
                if (doctor != null)
                {
                    appointmentItems.Add(new AppointmentListItemResponse(
                        AppointmentId: apt.Id,
                        DoctorId: apt.DoctorId,
                        DoctorName: doctor.Name,
                        DoctorSpecialty: doctor.Specialty,
                        ClinicAddress: doctor.ClinicAddress,
                        AppointmentDateTime: apt.AppointmentDateTime,
                        QueueNumber: apt.QueueNumber,
                        ConsultationFee: apt.ConsultationFee,
                        Status: apt.Status.ToString(),
                        CreatedAt: apt.CreatedAt
                    ));
                }
            }

            return new PatientAppointmentsResponse(
                Appointments: appointmentItems,
                TotalCount: appointmentItems.Count
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving upcoming appointments. PatientId: {PatientId}", patientId);
            throw new InvalidOperationException($"Failed to retrieve upcoming appointments: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get patient's appointment history (past dates, all statuses)
    /// </summary>
    public async Task<PatientAppointmentsResponse> GetAppointmentHistoryAsync(string patientId)
    {
        try
        {
            _logger.LogInformation("Retrieving appointment history. PatientId: {PatientId}", patientId);

            var appointments = await _appointmentRepository.GetPatientAppointmentsAsync(patientId);

            // Filter: only dates < today
            var today = DateTime.UtcNow.Date;
            var historyAppointments = appointments
                .Where(a => a.AppointmentDateTime.Date < today)
                .OrderByDescending(a => a.AppointmentDateTime)  // Most recent first
                .ToList();

            _logger.LogInformation("Retrieved {Count} history appointments. PatientId: {PatientId}",
                historyAppointments.Count, patientId);

            var appointmentItems = new List<AppointmentListItemResponse>();
            foreach (var apt in historyAppointments)
            {
                var doctor = await _repository.GetDoctorAsync(apt.DoctorId);
                if (doctor != null)
                {
                    appointmentItems.Add(new AppointmentListItemResponse(
                        AppointmentId: apt.Id,
                        DoctorId: apt.DoctorId,
                        DoctorName: doctor.Name,
                        DoctorSpecialty: doctor.Specialty,
                        ClinicAddress: doctor.ClinicAddress,
                        AppointmentDateTime: apt.AppointmentDateTime,
                        QueueNumber: apt.QueueNumber,
                        ConsultationFee: apt.ConsultationFee,
                        Status: apt.Status.ToString(),
                        CreatedAt: apt.CreatedAt
                    ));
                }
            }

            return new PatientAppointmentsResponse(
                Appointments: appointmentItems,
                TotalCount: appointmentItems.Count
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving appointment history. PatientId: {PatientId}", patientId);
            throw new InvalidOperationException($"Failed to retrieve appointment history: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Cancel an appointment as a patient
    /// DESIGN DECISION: Patient can cancel any PENDING appointment anytime (no time window restrictions).
    /// No 2-hour advance notice required. This is intentional for system simplicity.
    /// Adds an entry to the appointment's audit log
    /// </summary>
    public async Task<BookAppointmentResponse> CancelAppointmentAsync(string patientId, CancelAppointmentRequest request)
    {
        try
        {
            _logger.LogInformation("Cancelling appointment. PatientId: {PatientId}, AppointmentId: {AppointmentId}, Reason: {Reason}",
                patientId, request.AppointmentId, request.CancellationReason);

            if (string.IsNullOrWhiteSpace(request.AppointmentId))
                throw new ArgumentException("Appointment ID cannot be empty");

            // Fetch appointment
            var appointment = await _appointmentRepository.GetAppointmentAsync(request.AppointmentId);
            if (appointment == null)
                throw new InvalidOperationException($"Appointment not found: {request.AppointmentId}");

            // Verify patient owns this appointment
            if (appointment.PatientId != patientId)
                throw new InvalidOperationException("You can only cancel your own appointments");

            // Validate cancellation constraints
            AppointmentValidator.ValidateCancellationRequest(appointment, request.CancellationReason);

            // Update appointment status and add audit log entry
            appointment.Status = AppointmentStatus.CANCELLED;
            appointment.CancellationReason = request.CancellationReason;
            appointment.CancelledBy = $"patient:{patientId}";

            // Add audit log entry
            appointment.LastActionLog.Add(new AppointmentAction
            {
                Timestamp = DateTime.UtcNow,
                Action = "Cancelled",
                PerformedBy = $"patient:{patientId}"
            });

            await _appointmentRepository.UpdateAppointmentAsync(appointment);

            _logger.LogInformation("Appointment cancelled successfully. PatientId: {PatientId}, AppointmentId: {AppointmentId}",
                patientId, request.AppointmentId);

            // Get doctor info for response
            var doctor = await _repository.GetDoctorAsync(appointment.DoctorId);

            return new BookAppointmentResponse(
                AppointmentId: appointment.Id,
                DoctorId: appointment.DoctorId,
                DoctorName: doctor?.Name ?? "Unknown",
                DoctorSpecialty: doctor?.Specialty ?? "Unknown",
                ClinicAddress: doctor?.ClinicAddress ?? "Unknown",
                PatientId: patientId,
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
            _logger.LogWarning("Validation error cancelling appointment. PatientId: {PatientId}, AppointmentId: {AppointmentId} - {Error}",
                patientId, request.AppointmentId, ex.Message);
            throw;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Error cancelling appointment. PatientId: {PatientId}, AppointmentId: {AppointmentId} - {Error}",
                patientId, request.AppointmentId, ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling appointment. PatientId: {PatientId}, AppointmentId: {AppointmentId}",
                patientId, request.AppointmentId);
            throw new InvalidOperationException($"Failed to cancel appointment: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Rate a completed appointment
    /// </summary>
    public async Task<RateAppointmentResponse> RateAppointmentAsync(string patientId, string appointmentId, RateAppointmentRequest request)
    {
        try
        {
            _logger.LogInformation("Rating appointment. PatientId: {PatientId}, AppointmentId: {AppointmentId}, Score: {Score}",
                patientId, appointmentId, request.Score);

            // Validate score
            if (request.Score < 1 || request.Score > 5)
                throw new ArgumentException("Rating score must be between 1 and 5");

            // Get appointment
            var appointment = await _appointmentRepository.GetAppointmentAsync(appointmentId);
            if (appointment == null)
                throw new InvalidOperationException("Appointment not found");

            // Verify patient owns appointment
            if (appointment.PatientId != patientId)
                throw new InvalidOperationException("You can only rate your own appointments");

            // Verify appointment is completed
            if (appointment.Status != AppointmentStatus.COMPLETED)
                throw new ArgumentException("Only completed appointments can be rated");

            // Check if already rated
            var existingRating = await _ratingRepository.GetRatingByAppointmentIdAsync(appointmentId);
            if (existingRating != null)
            {
                // Update existing rating
                existingRating.Score = request.Score;
                existingRating.Comment = request.Comment;
                existingRating.UpdatedAt = DateTime.UtcNow;
                await _ratingRepository.UpdateRatingAsync(existingRating);

                _logger.LogInformation("Rating updated. RatingId: {RatingId}", existingRating.Id);

                // Recalculate doctor rating
                await RecalculateDoctorRatingAsync(appointment.DoctorId);

                return new RateAppointmentResponse(
                    existingRating.Id,
                    appointmentId,
                    request.Score,
                    request.Comment,
                    existingRating.CreatedAt
                );
            }

            // Create new rating
            var rating = new Rating
            {
                Id = Guid.NewGuid().ToString(),
                DoctorId = appointment.DoctorId,
                PatientId = patientId,
                AppointmentId = appointmentId,
                Score = request.Score,
                Comment = request.Comment,
                CreatedAt = DateTime.UtcNow
            };

            await _ratingRepository.CreateRatingAsync(rating);

            _logger.LogInformation("Rating created. RatingId: {RatingId}", rating.Id);

            // Recalculate doctor rating
            await RecalculateDoctorRatingAsync(appointment.DoctorId);

            return new RateAppointmentResponse(
                rating.Id,
                appointmentId,
                request.Score,
                request.Comment,
                rating.CreatedAt
            );
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Validation error rating appointment. PatientId: {PatientId} - {Error}",
                patientId, ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rating appointment. PatientId: {PatientId}", patientId);
            throw new InvalidOperationException($"Failed to rate appointment: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get ratings for a doctor
    /// </summary>
    public async Task<DoctorRatingsResponse> GetDoctorRatingsAsync(string doctorId)
    {
        try
        {
            _logger.LogInformation("Retrieving doctor ratings. DoctorId: {DoctorId}", doctorId);

            var ratings = await _ratingRepository.GetDoctorRatingsAsync(doctorId);

            var ratingResponses = new List<RatingResponse>();
            foreach (var rating in ratings)
            {
                var patient = await _repository.GetPatientAsync(rating.PatientId);
                ratingResponses.Add(new RatingResponse(
                    rating.Id,
                    patient?.Name ?? "Anonymous",
                    rating.Score,
                    rating.Comment,
                    rating.CreatedAt
                ));
            }

            var averageScore = ratings.Any() ? (decimal)ratings.Average(r => r.Score) : 0;

            return new DoctorRatingsResponse(
                ratingResponses,
                ratings.Count,
                averageScore
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving doctor ratings. DoctorId: {DoctorId}", doctorId);
            throw new InvalidOperationException($"Failed to retrieve ratings: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Recalculate doctor's average rating and total count
    /// </summary>
    private async Task RecalculateDoctorRatingAsync(string doctorId)
    {
        var ratings = await _ratingRepository.GetDoctorRatingsAsync(doctorId);
        var doctor = await _repository.GetDoctorAsync(doctorId);

        if (doctor != null)
        {
            doctor.TotalRatings = ratings.Count;
            doctor.RatingScore = ratings.Any() ? (decimal)ratings.Average(r => r.Score) : 0;
            doctor.UpdatedAt = DateTime.UtcNow;
            await _repository.UpdateDoctorAsync(doctor);

            _logger.LogInformation("Doctor rating recalculated. DoctorId: {DoctorId}, Score: {Score}, Total: {Total}",
                doctorId, doctor.RatingScore, doctor.TotalRatings);
        }
    }
}

