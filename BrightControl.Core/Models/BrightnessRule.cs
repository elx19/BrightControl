namespace BrightControl.Core.Models;

/// <summary>
/// Represents an automatic brightness rule
/// </summary>
public class BrightnessRule
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DayOfWeek[] Days { get; set; } = Array.Empty<DayOfWeek>();
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int Brightness { get; set; }
    public bool IsEnabled { get; set; } = true;
    public int Priority { get; set; }
}
