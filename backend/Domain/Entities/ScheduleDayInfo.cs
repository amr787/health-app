namespace Domain.Entities;

/// <summary>
/// Single day's schedule information.
/// Represents one day (Monday, Tuesday, etc.) in a doctor's weekly schedule.
/// </summary>
public class ScheduleDayInfo
{
    /// <summary>
    /// Whether the clinic is open on this day
    /// </summary>
    public bool Open { get; set; }

    /// <summary>
    /// Opening time in HH:MM format (24-hour)
    /// Example: "09:00"
    /// Empty string if day is closed
    /// </summary>
    public string StartTime { get; set; } = "";

    /// <summary>
    /// Closing time in HH:MM format (24-hour)
    /// Example: "17:00"
    /// Empty string if day is closed
    /// </summary>
    public string EndTime { get; set; } = "";

    /// <summary>
    /// Maximum patient capacity for this day
    /// Example: 20
    /// Should be 0 if day is closed
    /// </summary>
    public int Capacity { get; set; }
}
