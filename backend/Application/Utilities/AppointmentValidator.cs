using Application.DTOs;
using Domain.Entities;

namespace Application.Utilities;

/// <summary>
/// Validates appointment booking constraints before creation.
/// Checks date range, doctor schedule, capacity, and other business rules.
/// </summary>
public static class AppointmentValidator
{
    /// <summary>
    /// Validate all appointment booking constraints (date-only, no time required)
    /// </summary>
    /// <param name="doctor">Doctor entity (must have valid schedule)</param>
    /// <param name="patientId">Patient's Firebase UID booking the appointment</param>
    /// <param name="appointmentDate">Requested appointment date</param>
    /// <param name="bookedAppointmentsForDay">Existing bookings for this doctor on this date</param>
    /// <exception cref="ArgumentException">If any validation fails</exception>
    public static void ValidateAppointmentBooking(
        Doctor doctor,
        string patientId,
        DateTime appointmentDate,
        List<Appointment> bookedAppointmentsForDay)
    {
        ValidateDateConstraints(appointmentDate);
        ValidateDoctorAcceptingAppointments(doctor);
        ValidateDayIsOpen(doctor.Schedule, appointmentDate);
        ValidateCapacityAvailable(doctor.Schedule, appointmentDate, bookedAppointmentsForDay);
        ValidateNoDoubleBooking(patientId, doctor.Id, appointmentDate, bookedAppointmentsForDay);
    }

    /// <summary>
    /// Validate appointment date is within allowed range (today to 30 days future)
    /// </summary>
    private static void ValidateDateConstraints(DateTime appointmentDate)
    {
        var today = DateTime.UtcNow.Date;
        var maxDate = today.AddDays(30);

        if (appointmentDate.Date < today)
            throw new ArgumentException("Appointment cannot be in the past");

        if (appointmentDate.Date > maxDate)
            throw new ArgumentException("Appointment cannot be more than 30 days in the future");
    }

    /// <summary>
    /// Validate doctor is currently accepting appointments
    /// </summary>
    private static void ValidateDoctorAcceptingAppointments(Doctor doctor)
    {
        if (!doctor.AcceptingAppointments)
            throw new ArgumentException("Doctor is not accepting new appointments");
    }

    /// <summary>
    /// Validate the requested date is an open day in doctor's schedule
    /// </summary>
    private static void ValidateDayIsOpen(ScheduleData schedule, DateTime appointmentDate)
    {
        try
        {
            string dayName = appointmentDate.ToString("dddd");

            if (!schedule.TryGetValue(dayName, out var dayInfo))
                throw new ArgumentException($"Schedule missing day: {dayName}");

            if (dayInfo == null || !dayInfo.Open)
                throw new ArgumentException($"Doctor is not available on {dayName}");
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ArgumentException($"Failed to validate day schedule: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Validate there is remaining capacity for the requested day
    /// </summary>
    private static void ValidateCapacityAvailable(
        ScheduleData schedule,
        DateTime appointmentDate,
        List<Appointment> bookedAppointmentsForDay)
    {
        try
        {
            string dayName = appointmentDate.ToString("dddd");

            if (!schedule.TryGetValue(dayName, out var dayInfo))
                throw new ArgumentException($"Schedule missing day: {dayName}");

            if (dayInfo == null || dayInfo.Capacity <= 0)
                throw new ArgumentException($"{dayName}: missing or invalid capacity");

            // Count active appointments (PENDING, COMPLETED, NO_SHOW) for accurate capacity check
            var activeCount = bookedAppointmentsForDay.Count(a =>
                a.Status == Domain.Enums.AppointmentStatus.PENDING ||
                a.Status == Domain.Enums.AppointmentStatus.COMPLETED ||
                a.Status == Domain.Enums.AppointmentStatus.NO_SHOW);

            if (activeCount >= dayInfo.Capacity)
                throw new ArgumentException($"No available capacity for {dayName}. All {dayInfo.Capacity} slots are booked.");
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ArgumentException($"Failed to validate capacity: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Validate patient doesn't already have an appointment with this doctor on this date
    /// Prevents double-booking: one patient = one appointment per doctor per day
    /// </summary>
    private static void ValidateNoDoubleBooking(
        string patientId,
        string doctorId,
        DateTime appointmentDate,
        List<Appointment> bookedAppointmentsForDay)
    {
        // Check if patient already has a PENDING appointment with this doctor on this date
        var patientAppointmentExists = bookedAppointmentsForDay.Any(a =>
            a.PatientId == patientId &&
            a.Status == Domain.Enums.AppointmentStatus.PENDING);

        if (patientAppointmentExists)
            throw new ArgumentException(
                $"You already have a pending appointment with this doctor on {appointmentDate:yyyy-MM-dd}. " +
                $"Please cancel the existing appointment before booking a new one.");
    }

    /// <summary>
    /// Validate cancellation eligibility (must be at least 2 hours before appointment)
    /// </summary>
    public static void ValidateCancellationEligibility(DateTime appointmentDateTime)
    {
        var now = DateTime.UtcNow;
        var timeUntilAppointment = appointmentDateTime - now;

        if (timeUntilAppointment.TotalHours < 2)
            throw new ArgumentException("Appointments can only be cancelled at least 2 hours before the scheduled time");
    }

    /// <summary>
    /// Validate capacity update request (day exists, capacity is valid, and not same-day)
    /// </summary>
    public static void ValidateCapacityUpdate(string dayName, int newCapacity, ScheduleData schedule, int existingAppointmentCount, DateTime targetDate)
    {
        try
        {
            // Prevent same-day capacity modifications
            var today = DateTime.UtcNow.Date;
            if (targetDate.Date == today)
                throw new ArgumentException($"Cannot modify capacity for today ({dayName}). Only future days can be adjusted.");

            // Validate day name exists in schedule
            if (!schedule.TryGetValue(dayName, out var dayInfo))
                throw new ArgumentException($"Schedule missing day: {dayName}");

            if (dayInfo == null)
                throw new ArgumentException($"Invalid schedule data for day: {dayName}");

            // Validate capacity is positive
            if (newCapacity < 1)
                throw new ArgumentException("Capacity must be at least 1");

            if (newCapacity > 100)
                throw new ArgumentException("Capacity cannot exceed 100");

            // Validate new capacity is not less than existing appointments
            if (newCapacity < existingAppointmentCount)
                throw new ArgumentException(
                    $"Cannot reduce capacity to {newCapacity}; you have {existingAppointmentCount} " +
                    $"existing appointments for {dayName}. New capacity must be at least {existingAppointmentCount}.");
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ArgumentException($"Failed to validate capacity update: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Validate cancellation request (reason provided, appointment is PENDING, no time window restrictions).
    /// DESIGN DECISION: Cancellations allowed anytime (even minutes before appointment).
    /// This is intentional for system simplicity. No 2-hour advance notice required.
    /// </summary>
    public static void ValidateCancellationRequest(Appointment appointment, string cancellationReason)
    {
        try
        {
            if (appointment == null)
                throw new ArgumentException("Appointment not found");

            // Can only cancel PENDING appointments (no time window restriction)
            if (appointment.Status != Domain.Enums.AppointmentStatus.PENDING)
                throw new ArgumentException(
                    $"Cannot cancel appointment with status {appointment.Status}. " +
                    $"Only PENDING appointments can be cancelled.");

            if (string.IsNullOrWhiteSpace(cancellationReason))
                throw new ArgumentException("Cancellation reason cannot be empty");

            if (cancellationReason.Length < 3)
                throw new ArgumentException("Cancellation reason must be at least 3 characters");

            if (cancellationReason.Length > 500)
                throw new ArgumentException("Cancellation reason cannot exceed 500 characters");
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ArgumentException($"Failed to validate cancellation: {ex.Message}", ex);
        }
    }
}
