using System.Collections.Concurrent;

namespace BrightControl.Hardware;

/// <summary>
/// Detects all connected monitors using Windows API
/// </summary>
public class MonitorDetector : IDisposable
{
    private readonly ConcurrentDictionary<IntPtr, MonitorInfo> _monitors = new();
    private readonly BrightnessController _controller = new();
    private bool _disposed;

    /// <summary>
    /// Gets all detected monitors
    /// </summary>
    public IReadOnlyList<MonitorInfo> Monitors => _monitors.Values.ToList();

    /// <summary>
    /// Detects all connected monitors and their properties
    /// </summary>
    public List<MonitorInfo> Detect()
    {
        _monitors.Clear();

        NativeMethods.EnumDisplayMonitors(
            IntPtr.Zero,
            IntPtr.Zero,
            Callback,
            IntPtr.Zero);

        return _monitors.Values.ToList();
    }

    private bool Callback(IntPtr hMonitor, IntPtr hdcMonitor, ref NativeMethods.RECT lprc, IntPtr dwData)
    {
        var info = new MonitorInfo
        {
            Handle = hMonitor,
            PositionX = lprc.Left,
            PositionY = lprc.Top,
            Width = lprc.Width,
            Height = lprc.Height
        };

        // Get monitor name and DDC/CI support
        bool supportsDdcCi = _controller.TryGetDdcCiSupport(hMonitor, out string name);
        info.Name = name;
        info.SupportsDdcCi = supportsDdcCi;

        if (supportsDdcCi)
        {
            // Get current brightness
            if (_controller.TryGetBrightness(hMonitor, out uint min, out int current, out uint max))
            {
                info.MinBrightness = min;
                info.NativeBrightness = (uint)current;
                info.MaxBrightness = max;
                info.CurrentBrightness = current;
            }
        }

        // Check if it's a laptop internal display (heuristic)
        info.IsLaptopInternal = IsLaptopInternalDisplay(info);

        _monitors[hMonitor] = info;
        return true;
    }

    /// <summary>
    /// Simple heuristic to detect laptop internal displays
    /// </summary>
    private static bool IsLaptopInternalDisplay(MonitorInfo info)
    {
        // Internal displays often have "Generic" or "Microsoft" as name
        // External monitors typically have manufacturer names
        var internalIndicators = new[] { "generic", "microsoft", "built-in", "internal" };
        var lowerName = info.Name.ToLowerInvariant();
        
        return internalIndicators.Any(i => lowerName.Contains(i));
    }

    /// <summary>
    /// Gets a monitor by its handle
    /// </summary>
    public MonitorInfo? GetMonitor(IntPtr hMonitor)
    {
        return _monitors.TryGetValue(hMonitor, out var info) ? info : null;
    }

    /// <summary>
    /// Refreshes the detection and updates brightness values
    /// </summary>
    public void Refresh()
    {
        Detect();
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _controller.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
