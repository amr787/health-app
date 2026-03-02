namespace Domain.Entities;

/// <summary>
/// Doctor's complete weekly schedule.
/// Contains schedule info for all 7 days (Monday through Sunday).
/// Inherits from Dictionary for simple access: schedule["Monday"], schedule["Tuesday"], etc.
/// </summary>
public class ScheduleData : Dictionary<string, ScheduleDayInfo>
{
    /// <summary>
    /// Standard day names used as keys
    /// </summary>
    public static readonly string[] DayNames =
    {
        "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"
    };

    /// <summary>
    /// Create empty schedule
    /// </summary>
    public ScheduleData()
    {
    }

    /// <summary>
    /// Create schedule from existing dictionary
    /// </summary>
    public ScheduleData(Dictionary<string, ScheduleDayInfo> source) : base(source)
    {
    }

    /// <summary>
    /// Check if all 7 days are defined
    /// </summary>
    public bool IsComplete()
    {
        return DayNames.All(day => this.ContainsKey(day));
    }
}
