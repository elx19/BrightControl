using System.Runtime.InteropServices;

namespace BrightControl.Hardware;

/// <summary>
/// Controller for setting monitor brightness via DDC/CI protocol
/// </summary>
public class BrightnessController : IDisposable
{
    private bool _disposed;

    /// <summary>
    /// Attempts to set the brightness for a monitor identified by HMONITOR
    /// </summary>
    /// <param name="hMonitor">Handle to the logical monitor</param>
    /// <param name="percent">Brightness percentage (0-100)</param>
    /// <returns>True if successful, false otherwise</returns>
    public bool TrySetBrightness(IntPtr hMonitor, int percent)
    {
        if (percent < 0) percent = 0;
        if (percent > 100) percent = 100;

        // Step 1: Get the number of physical monitors
        if (!NativeMethods.GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out uint count))
        {
            return false;
        }

        if (count == 0)
        {
            return false;
        }

        // Step 2: Get the physical monitor handles
        var physMonitors = new NativeMethods.PHYSICAL_MONITOR[count];
        if (!NativeMethods.GetPhysicalMonitorsFromHMONITOR(hMonitor, count, physMonitors))
        {
            return false;
        }

        try
        {
            // Step 3: Get the brightness range and set the value
            var hPhysicalMonitor = physMonitors[0].hPhysicalMonitor;

            if (!NativeMethods.GetMonitorBrightness(
                hPhysicalMonitor,
                out uint minBrightness,
                out _,
                out uint maxBrightness))
            {
                return false;
            }

            // Step 4: Normalize the percentage to the monitor's native range
            uint nativeValue = NormalizeToRange(percent, 0, 100, minBrightness, maxBrightness);

            // Step 5: Set the brightness
            return NativeMethods.SetMonitorBrightness(hPhysicalMonitor, nativeValue);
        }
        finally
        {
            // Step 6: IMPORTANT - Destroy the physical monitor handles
            NativeMethods.DestroyPhysicalMonitors(count, physMonitors);
        }
    }

    /// <summary>
    /// Gets the current brightness for a monitor
    /// </summary>
    /// <param name="hMonitor">Handle to the logical monitor</param>
    /// <param name="minBrightness">Minimum brightness value</param>
    /// <param name="currentBrightness">Current brightness as percentage</param>
    /// <param name="maxBrightness">Maximum brightness value</param>
    /// <returns>True if successful</returns>
    public bool TryGetBrightness(IntPtr hMonitor, out uint minBrightness, out int currentBrightness, out uint maxBrightness)
    {
        minBrightness = 0;
        currentBrightness = 0;
        maxBrightness = 100;

        if (!NativeMethods.GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out uint count))
        {
            return false;
        }

        if (count == 0)
        {
            return false;
        }

        var physMonitors = new NativeMethods.PHYSICAL_MONITOR[count];
        if (!NativeMethods.GetPhysicalMonitorsFromHMONITOR(hMonitor, count, physMonitors))
        {
            return false;
        }

        try
        {
            var hPhysicalMonitor = physMonitors[0].hPhysicalMonitor;

            if (!NativeMethods.GetMonitorBrightness(
                hPhysicalMonitor,
                out minBrightness,
                out uint nativeCurrent,
                out maxBrightness))
            {
                return false;
            }

            // Convert native value to percentage
            currentBrightness = NormalizeToRange(nativeCurrent, minBrightness, maxBrightness, 0, 100);
            return true;
        }
        finally
        {
            NativeMethods.DestroyPhysicalMonitors(count, physMonitors);
        }
    }

    /// <summary>
    /// Checks if a monitor supports DDC/CI
    /// </summary>
    public bool TryGetDdcCiSupport(IntPtr hMonitor, out string monitorName)
    {
        monitorName = "Unknown";

        if (!NativeMethods.GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out uint count))
        {
            return false;
        }

        if (count == 0)
        {
            return false;
        }

        var physMonitors = new NativeMethods.PHYSICAL_MONITOR[count];
        if (!NativeMethods.GetPhysicalMonitorsFromHMONITOR(hMonitor, count, physMonitors))
        {
            return false;
        }

        try
        {
            monitorName = physMonitors[0].szPhysicalMonitorDescription;
            
            // Try to get brightness - if it works, DDC/CI is supported
            var hPhysicalMonitor = physMonitors[0].hPhysicalMonitor;
            return NativeMethods.GetMonitorBrightness(
                hPhysicalMonitor,
                out _,
                out _,
                out _);
        }
        finally
        {
            NativeMethods.DestroyPhysicalMonitors(count, physMonitors);
        }
    }

    /// <summary>
    /// Gets the physical monitor description
    /// </summary>
    public string? TryGetMonitorName(IntPtr hMonitor)
    {
        if (!NativeMethods.GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out uint count) || count == 0)
        {
            return null;
        }

        var physMonitors = new NativeMethods.PHYSICAL_MONITOR[count];
        if (!NativeMethods.GetPhysicalMonitorsFromHMONITOR(hMonitor, count, physMonitors))
        {
            return null;
        }

        try
        {
            return physMonitors[0].szPhysicalMonitorDescription;
        }
        finally
        {
            NativeMethods.DestroyPhysicalMonitors(count, physMonitors);
        }
    }

    /// <summary>
    /// Normalizes a value from one range to another
    /// </summary>
    private static uint NormalizeToRange(int value, int fromMin, int fromMax, uint toMin, uint toMax)
    {
        if (fromMax == fromMin)
            return toMin;

        double normalized = (double)(value - fromMin) / (fromMax - fromMin);
        return (uint)(toMin + normalized * (toMax - toMin));
    }

    private static int NormalizeToRange(uint value, uint fromMin, uint fromMax, int toMin, int toMax)
    {
        if (fromMax == fromMin)
            return toMin;

        double normalized = (double)(value - fromMin) / (fromMax - fromMin);
        return (int)(toMin + normalized * (toMax - toMin));
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
