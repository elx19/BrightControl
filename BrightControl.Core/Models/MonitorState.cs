namespace BrightControl.Core.Models;

/// <summary>
/// Represents a monitor with its current state
/// </summary>
public class MonitorState
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Brightness { get; set; }
    public int MinBrightness { get; set; }
    public int MaxBrightness { get; set; }
    public bool SupportsDdcCi { get; set; }
    public bool IsLaptopInternal { get; set; }
}
