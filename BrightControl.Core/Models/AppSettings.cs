namespace BrightControl.Core.Models;

/// <summary>
/// Application settings
/// </summary>
public class AppSettings
{
    public bool StartWithWindows { get; set; } = false;
    public bool MinimizeToTray { get; set; } = true;
    public bool AutoBrightness { get; set; } = false;
    public string ActiveProfileName { get; set; } = "Default";
    public int StartDelaySeconds { get; set; } = 5;
    public bool ShowNotifications { get; set; } = true;
    public bool StartMinimized { get; set; } = false;
    public HotkeySettings Hotkeys { get; set; } = new();
}

/// <summary>
/// Global hotkey settings
/// </summary>
public class HotkeySettings
{
    public bool Enabled { get; set; } = true;
    public bool IncreaseWithWin { get; set; } = true;
    public bool DecreaseWithWin { get; set; } = true;
    public int IncrementPercent { get; set; } = 10;
}
