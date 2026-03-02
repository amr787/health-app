using Domain.Entities;
using Application.DTOs;

namespace Application.Utilities;

/// <summary>
/// Calculates available appointment slots based on doctor schedule and existing bookings.
/// Used during the patient booking process to show available time slots.
/// </summary>
public static class ScheduleSlotCalculator
{
    /// <summary>
    /// Get available appointment slots for a doctor on a specific date.
    /// </summary>
    /// <param name="schedule">Doctor's schedule object</param>
    /// <param name="appointmentDate">Desired appointment date</param>
    /// <param name="bookedAppointmentsCount">Number of appointments already booked for this doctor on this date</param>
    /// <returns>List of available slots for the day, or empty list if day is closed</returns>
    /// <exception cref="ArgumentException">If schedule is invalid</exception>
    public static List<AvailableSlot> CalculateAvailableSlots(
        ScheduleData schedule,
        DateTime appointmentDate,
        int bookedAppointmentsCount = 0)
    {
        if (schedule == null)
            throw new ArgumentException("Schedule cannot be null");

        try
        {
            // Get day of week name
            string dayName = appointmentDate.ToString("dddd"); // "Monday", "Tuesday", etc.

            // Get day schedule
            if (!schedule.TryGetValue(dayName, out var dayInfo))
                throw new ArgumentException($"Schedule missing day: {dayName}");

            // Check if day is open
            if (dayInfo == null)
                throw new ArgumentException($"{dayName}: day information is null");

            if (!dayInfo.Open)
                return new List<AvailableSlot>(); // Day is closed, no slots available

            // Validate times and capacity
            if (string.IsNullOrWhiteSpace(dayInfo.StartTime))
                throw new ArgumentException($"{dayName}: missing or empty startTime");

            if (string.IsNullOrWhiteSpace(dayInfo.EndTime))
                throw new ArgumentException($"{dayName}: missing or empty endTime");

            if (dayInfo.Capacity <= 0)
                throw new ArgumentException($"{dayName}: invalid capacity");

            // Parse start and end times
            var (startHour, startMinute) = ParseTime(dayInfo.StartTime);
            var (endHour, endMinute) = ParseTime(dayInfo.EndTime);

            // Calculate remaining capacity
            int remainingCapacity = dayInfo.Capacity - bookedAppointmentsCount;
            if (remainingCapacity < 0)
                remainingCapacity = 0;

            // Generate hourly slots from start time to end time
            var slots = new List<AvailableSlot>();
            int currentHour = startHour;
            int currentMinute = startMinute;

            while (currentHour < endHour || (currentHour == endHour && currentMinute < endMinute))
            {
                string slotTime = $"{currentHour:D2}:{currentMinute:D2}";
                bool isAvailable = remainingCapacity > 0;

                slots.Add(new AvailableSlot(
                    SlotTime: slotTime,
                    IsAvailable: isAvailable,
                    RemainingCapacityForDay: remainingCapacity
                ));

                // Increment by 1 hour
                currentHour++;
                if (currentHour >= 24)
                {
                    break; // Should not happen if schedule is valid
                }
            }

            return slots;
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ArgumentException($"Failed to calculate available slots: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Parse time string in HH:MM format
    /// </summary>
    /// <returns>Tuple of (hours, minutes)</returns>
    private static (int hours, int minutes) ParseTime(string timeStr)
    {
        if (!timeStr.Contains(":") || timeStr.Split(':').Length != 2)
            throw new ArgumentException($"Time must be in HH:MM format, got: {timeStr}");

        var parts = timeStr.Split(':');
        if (!int.TryParse(parts[0], out var hours) || !int.TryParse(parts[1], out var minutes))
            throw new ArgumentException($"Time must have numeric hours and minutes: {timeStr}");

        if (hours < 0 || hours > 23)
            throw new ArgumentException($"Hours must be 00-23, got: {hours}");

        if (minutes < 0 || minutes > 59)
            throw new ArgumentException($"Minutes must be 00-59, got: {minutes}");

        return (hours, minutes);
    }
}
