namespace BrightControl.Hardware;

/// <summary>
/// Information about a detected monitor
/// </summary>
public class MonitorInfo
{
    /// <summary>
    /// Handle to the logical monitor (HMONITOR)
    /// </summary>
    public IntPtr Handle { get; set; }

    /// <summary>
    /// Display name/description of the monitor
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Whether this monitor supports DDC/CI commands
    /// </summary>
    public bool SupportsDdcCi { get; set; }

    /// <summary>
    /// Whether this is a laptop internal display
    /// </summary>
    public bool IsLaptopInternal { get; set; }

    /// <summary>
    /// Current brightness percentage (0-100)
    /// </summary>
    public int CurrentBrightness { get; set; }

    /// <summary>
    /// Minimum brightness value from DDC/CI
    /// </summary>
    public uint MinBrightness { get; set; }

    /// <summary>
    /// Maximum brightness value from DDC/CI
    /// </summary>
    public uint MaxBrightness { get; set; }

    /// <summary>
    /// Native brightness value (manufacturer specific range)
    /// </summary>
    public uint NativeBrightness { get; set; }

    /// <summary>
    /// Width of the monitor in pixels
    /// </summary>
    public int Width { get; set; }

    /// <summary>
    /// Height of the monitor in pixels
    /// </summary>
    public int Height { get; set; }

    /// <summary>
    /// Position X on virtual desktop
    /// </summary>
    public int PositionX { get; set; }

    /// <summary>
    /// Position Y on virtual desktop
    /// </summary>
    public int PositionY { get; set; }

    public override string ToString() => $"{Name} ({CurrentBrightness}%)";
}
