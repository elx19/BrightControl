using System.Runtime.InteropServices;

namespace BrightControl.Hardware;

/// <summary>
/// Helper class for working with physical monitors
/// </summary>
public class PhysicalMonitorHelper : IDisposable
{
    private readonly IntPtr _hMonitor;
    private IntPtr _hPhysicalMonitor;
    private bool _acquired;
    private bool _disposed;

    public PhysicalMonitorHelper(IntPtr hMonitor)
    {
        _hMonitor = hMonitor;
    }

    public bool TryAcquire()
    {
        if (_acquired) return true;

        if (!NativeMethods.GetNumberOfPhysicalMonitorsFromHMONITOR(_hMonitor, out uint count) || count == 0)
            return false;

        var physMonitors = new NativeMethods.PHYSICAL_MONITOR[count];
        if (!NativeMethods.GetPhysicalMonitorsFromHMONITOR(_hMonitor, count, physMonitors))
            return false;

        _hPhysicalMonitor = physMonitors[0].hPhysicalMonitor;
        _acquired = true;
        return true;
    }

    public IntPtr Handle => _hPhysicalMonitor;

    public (uint Min, uint Current, uint Max)? GetBrightness()
    {
        if (!_acquired) return null;
        if (!NativeMethods.GetMonitorBrightness(_hPhysicalMonitor, out uint min, out uint current, out uint max))
            return null;
        return (min, current, max);
    }

    public bool SetBrightness(uint value)
    {
        if (!_acquired) return false;
        return NativeMethods.SetMonitorBrightness(_hPhysicalMonitor, value);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            if (_acquired && _hPhysicalMonitor != IntPtr.Zero)
            {
                var physMonitors = new[] { new NativeMethods.PHYSICAL_MONITOR { hPhysicalMonitor = _hPhysicalMonitor } };
                NativeMethods.DestroyPhysicalMonitors(1, physMonitors);
            }
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
