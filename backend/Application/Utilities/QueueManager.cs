using Domain.Entities;
using Application.Interfaces;

namespace Application.Utilities;

/// <summary>
/// Manages appointment queue numbers for doctors.
/// Queue numbers represent the position in line for a given doctor on a specific date.
/// Queue numbers start at 1 for the first appointment and increment by 1.
/// </summary>
public static class QueueManager
{
    /// <summary>
    /// Calculate the next queue number for a doctor on a specific date.
    /// Queue number is based on the count of existing appointments with statuses:
    /// PENDING, COMPLETED, and NO_SHOW (excluding CANCELLED).
    /// This prevents double-booking by accounting for all slots that have been used or reserved.
    /// </summary>
    /// <param name="doctorId">Doctor's Firebase UID</param>
    /// <param name="appointmentDate">Date of appointment</param>
    /// <param name="existingAppointments">List of existing appointments for this doctor on this date</param>
    /// <returns>Next queue number (count of active slots + 1)</returns>
    public static int CalculateNextQueueNumber(
        string doctorId,
        DateTime appointmentDate,
        List<Appointment> existingAppointments)
    {
        if (string.IsNullOrWhiteSpace(doctorId))
            throw new ArgumentException("Doctor ID cannot be empty");

        if (existingAppointments == null)
            throw new ArgumentException("Existing appointments list cannot be null");

        // Count PENDING, COMPLETED, and NO_SHOW appointments (exclude CANCELLED)
        var activeCount = existingAppointments.Count(a =>
            (a.Status == Domain.Enums.AppointmentStatus.PENDING ||
             a.Status == Domain.Enums.AppointmentStatus.COMPLETED ||
             a.Status == Domain.Enums.AppointmentStatus.NO_SHOW) &&
            a.AppointmentDateTime.Date == appointmentDate.Date);

        // Next queue number is current count + 1
        return activeCount + 1;
    }

    /// <summary>
    /// Get the queue number for a specific appointment.
    /// Used for queue reordering or verification.
    /// </summary>
    public static int GetQueuePosition(
        DateTime appointmentDateTime,
        List<Appointment> allAppointmentsForDay)
    {
        var appointmentsInQueue = allAppointmentsForDay
            .Where(a => a.Status == Domain.Enums.AppointmentStatus.PENDING)
            .OrderBy(a => a.AppointmentDateTime)
            .ToList();

        for (int i = 0; i < appointmentsInQueue.Count; i++)
        {
            if (appointmentsInQueue[i].AppointmentDateTime == appointmentDateTime)
                return i + 1; // Queue numbers are 1-indexed
        }

        return 0; // Not found
    }

    /// <summary>
    /// Validate that queue numbers are sequential for a doctor on a date.
    /// Used for data integrity checks.
    /// </summary>
    public static bool AreQueueNumbersSequential(List<Appointment> appointmentsForDay)
    {
        if (appointmentsForDay == null || appointmentsForDay.Count == 0)
            return true;

        var pendingAppointments = appointmentsForDay
            .Where(a => a.Status == Domain.Enums.AppointmentStatus.PENDING)
            .OrderBy(a => a.QueueNumber)
            .ToList();

        for (int i = 0; i < pendingAppointments.Count; i++)
        {
            if (pendingAppointments[i].QueueNumber != i + 1)
                return false; // Gap or duplicate found
        }

        return true;
    }
}
