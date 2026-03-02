using Domain.Entities;

namespace Application.Utilities;

/// <summary>
/// Validates doctor schedule structure and values.
/// Used during doctor registration and schedule updates.
/// </summary>
public static class ScheduleValidator
{
    /// <summary>
    /// Validate schedule object structure and time values.
    /// </summary>
    /// <param name="schedule">Schedule object to validate</param>
    /// <exception cref="ArgumentException">If schedule format or values are invalid</exception>
    public static void ValidateSchedule(ScheduleData schedule)
    {
        if (schedule == null)
            throw new ArgumentException("Schedule cannot be null");

        if (!schedule.IsComplete())
            throw new ArgumentException("Schedule must include all 7 days (Monday-Sunday)");

        foreach (var day in ScheduleData.DayNames)
        {
            if (!schedule.TryGetValue(day, out var dayInfo))
                throw new ArgumentException($"Schedule missing required day: {day}");

            ValidateDaySchedule(day, dayInfo);
        }
    }

    /// <summary>
    /// Validate individual day schedule
    /// </summary>
    private static void ValidateDaySchedule(string day, ScheduleDayInfo dayInfo)
    {
        if (dayInfo == null)
            throw new ArgumentException($"{day}: day information cannot be null");

        if (dayInfo.Open)
        {
            // Day is open - must have valid times and capacity
            ValidateOpenDay(day, dayInfo);
        }
        else
        {
            // Day is closed - times should be empty
            ValidateClosedDay(day, dayInfo);
        }
    }

    /// <summary>
    /// Validate open day has valid times and capacity
    /// </summary>
    private static void ValidateOpenDay(string day, ScheduleDayInfo dayInfo)
    {
        if (string.IsNullOrWhiteSpace(dayInfo.StartTime))
            throw new ArgumentException($"{day}: open day must have startTime (format: HH:MM)");

        if (string.IsNullOrWhiteSpace(dayInfo.EndTime))
            throw new ArgumentException($"{day}: open day must have endTime (format: HH:MM)");

        ValidateTimeFormat(day, "startTime", dayInfo.StartTime);
        ValidateTimeFormat(day, "endTime", dayInfo.EndTime);

        if (!CompareTime(dayInfo.StartTime, dayInfo.EndTime))
            throw new ArgumentException($"{day}: startTime must be before endTime");

        if (dayInfo.Capacity <= 0)
            throw new ArgumentException($"{day}: capacity must be a positive integer");
    }

    /// <summary>
    /// Validate closed day has empty times
    /// </summary>
    private static void ValidateClosedDay(string day, ScheduleDayInfo dayInfo)
    {
        if (!string.IsNullOrWhiteSpace(dayInfo.StartTime))
            throw new ArgumentException($"{day}: closed day must have empty startTime");

        if (!string.IsNullOrWhiteSpace(dayInfo.EndTime))
            throw new ArgumentException($"{day}: closed day must have empty endTime");

        if (dayInfo.Capacity != 0)
            throw new ArgumentException($"{day}: closed day must have capacity 0");
    }

    /// <summary>
    /// Validate time format is HH:MM (24-hour)
    /// </summary>
    private static void ValidateTimeFormat(string day, string field, string time)
    {
        if (!time.Contains(":") || time.Split(':').Length != 2)
            throw new ArgumentException($"{day}: {field} must be in HH:MM format");

        var parts = time.Split(':');
        if (!int.TryParse(parts[0], out var hours) || !int.TryParse(parts[1], out var minutes))
            throw new ArgumentException($"{day}: {field} must have numeric hours and minutes");

        if (hours < 0 || hours > 23)
            throw new ArgumentException($"{day}: {field} hours must be 00-23");

        if (minutes < 0 || minutes > 59)
            throw new ArgumentException($"{day}: {field} minutes must be 00-59");
    }

    /// <summary>
    /// Compare two times in HH:MM format
    /// </summary>
    /// <returns>True if time1 < time2</returns>
    private static bool CompareTime(string time1, string time2)
    {
        var parts1 = time1.Split(':');
        var parts2 = time2.Split(':');

        int hours1 = int.Parse(parts1[0]);
        int minutes1 = int.Parse(parts1[1]);
        int hours2 = int.Parse(parts2[0]);
        int minutes2 = int.Parse(parts2[1]);

        return (hours1 * 60 + minutes1) < (hours2 * 60 + minutes2);
    }
}
