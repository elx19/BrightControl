using Microsoft.Win32;
using System.Diagnostics;

namespace BrightControl.Core.Services;

/// <summary>
/// Service for managing Windows-specific settings like auto-start
/// </summary>
public class WindowsSettingsService
{
    private const string RUN_KEY = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string APP_NAME = "BrightControl";

    /// <summary>
    /// Sets whether the application should start with Windows
    /// </summary>
    public static void SetStartWithWindows(bool enable)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RUN_KEY, true);
            if (key == null) return;

            if (enable)
            {
                var path = Process.GetCurrentProcess().MainModule?.FileName;
                if (path != null)
                {
                    key.SetValue(APP_NAME, $"\"{path}\" --minimized");
                }
            }
            else
            {
                key.DeleteValue(APP_NAME, false);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error setting StartWithWindows: {ex.Message}");
        }
    }

    /// <summary>
    /// Checks if the application is set to start with Windows
    /// </summary>
    public static bool IsStartWithWindowsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RUN_KEY, false);
            if (key == null) return false;

            return key.GetValue(APP_NAME) != null;
        }
        catch
        {
            return false;
        }
    }
}
