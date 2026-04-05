namespace BrightControl.Core.Models;

/// <summary>
/// Represents a brightness profile
/// </summary>
public class Profile
{
    public string Name { get; set; } = string.Empty;
    public int GlobalBrightness { get; set; } = 80;
    public Dictionary<string, int> PerMonitor { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime ModifiedAt { get; set; } = DateTime.Now;
}
