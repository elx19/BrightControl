using System.Runtime.InteropServices;

namespace BrightControl.Hardware;

/// <summary>
/// P/Invoke declarations for DDC/CI monitor control via dxva2.dll and user32.dll
/// </summary>
public static class NativeMethods
{
    /// <summary>
    /// Represents a physical monitor handle with description
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct PHYSICAL_MONITOR
    {
        public IntPtr hPhysicalMonitor;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szPhysicalMonitorDescription;
    }

    /// <summary>
    /// Callback delegate for monitor enumeration
    /// </summary>
    /// <param name="hMonitor">Handle to the display monitor</param>
    /// <param name="hdcMonitor">Handle to a device context for the monitor</param>
    /// <param name="lprcMonitor">Pointer to a RECT structure specifying the display monitor rectangle</param>
    /// <param name="dwData">Application-defined data passed to EnumDisplayMonitors</param>
    /// <returns>True to continue enumeration, False to stop</returns>
    public delegate bool MonitorEnumProc(
        IntPtr hMonitor, IntPtr hdcMonitor,
        ref RECT lprcMonitor, IntPtr dwData);

    /// <summary>
    /// Rectangle structure for monitor bounds
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }

    #region user32.dll

    /// <summary>
    /// Enumerates display monitors using the provided callback function
    /// </summary>
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool EnumDisplayMonitors(
        IntPtr hdc,
        IntPtr lprcClip,
        MonitorEnumProc lpfnEnum,
        IntPtr dwData);

    #endregion

    #region dxva2.dll

    /// <summary>
    /// Gets the number of physical monitors associated with an HMONITOR
    /// </summary>
    [DllImport("dxva2.dll", SetLastError = true)]
    public static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(
        IntPtr hMonitor,
        out uint pdwNumberOfPhysicalMonitors);

    /// <summary>
    /// Gets the physical monitor handles from an HMONITOR
    /// </summary>
    [DllImport("dxva2.dll", SetLastError = true)]
    public static extern bool GetPhysicalMonitorsFromHMONITOR(
        IntPtr hMonitor,
        uint dwPhysicalMonitorArraySize,
        [Out] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

    /// <summary>
    /// Gets the current brightness level and range for a physical monitor
    /// </summary>
    /// <param name="hPhysicalMonitor">Handle to a physical monitor</param>
    /// <param name="pdwMinimumBrightness">Receives the minimum brightness value</param>
    /// <param name="pdwCurrentBrightness">Receives the current brightness value</param>
    /// <param name="pdwMaximumBrightness">Receives the maximum brightness value</param>
    [DllImport("dxva2.dll", SetLastError = true)]
    public static extern bool GetMonitorBrightness(
        IntPtr hPhysicalMonitor,
        out uint pdwMinimumBrightness,
        out uint pdwCurrentBrightness,
        out uint pdwMaximumBrightness);

    /// <summary>
    /// Gets the current contrast level and range for a physical monitor
    /// </summary>
    [DllImport("dxva2.dll", SetLastError = true)]
    public static extern bool GetMonitorContrast(
        IntPtr hPhysicalMonitor,
        out uint pdwMinimumContrast,
        out uint pdwCurrentContrast,
        out uint pdwMaximumContrast);

    /// <summary>
    /// Sets the brightness level for a physical monitor
    /// </summary>
    /// <param name="hPhysicalMonitor">Handle to a physical monitor</param>
    /// <param name="dwNewBrightness">New brightness value (within the monitor's range)</param>
    [DllImport("dxva2.dll", SetLastError = true)]
    public static extern bool SetMonitorBrightness(
        IntPtr hPhysicalMonitor,
        uint dwNewBrightness);

    /// <summary>
    /// Sets the contrast level for a physical monitor
    /// </summary>
    [DllImport("dxva2.dll", SetLastError = true)]
    public static extern bool SetMonitorContrast(
        IntPtr hPhysicalMonitor,
        uint dwNewContrast);

    /// <summary>
    /// Destroys physical monitor handles obtained from GetPhysicalMonitorsFromHMONITOR
    /// IMPORTANT: Must be called to release handles
    /// </summary>
    [DllImport("dxva2.dll", SetLastError = true)]
    public static extern bool DestroyPhysicalMonitors(
        uint dwPhysicalMonitorArraySize,
        [In] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

    /// <summary>
    /// Gets the high brightness range for a physical monitor
    /// </summary>
    [DllImport("dxva2.dll", SetLastError = true)]
    public static extern bool GetMonitorBrightnessRange(
        IntPtr hPhysicalMonitor,
        out uint pdwMinBrightness,
        out uint pdwMaxBrightness);

    #endregion
}
