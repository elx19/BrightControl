using BrightControl.Hardware;
using BrightControl.Core.Models;

namespace BrightControl.Core.Services;

/// <summary>
/// Manages monitor detection and brightness control
/// </summary>
public class MonitorManager : IDisposable
{
    private readonly MonitorDetector _detector;
    private readonly BrightnessController _controller;
    private bool _disposed;

    public event EventHandler<MonitorState>? MonitorBrightnessChanged;
    public event EventHandler? MonitorsChanged;

    public IReadOnlyList<MonitorState> Monitors { get; private set; } = new List<MonitorState>();

    public MonitorManager()
    {
        _detector = new MonitorDetector();
        _controller = new BrightnessController();
    }

    /// <summary>
    /// Detects all connected monitors
    /// </summary>
    public void Refresh()
    {
        LoggerService.Info("Iniciando detección de monitores...");
        var detected = _detector.Detect();
        Monitors = detected.Select(m => new MonitorState
        {
            Id = m.Handle.ToInt64().ToString(),
            Name = m.Name,
            Brightness = m.CurrentBrightness,
            MinBrightness = (int)m.MinBrightness,
            MaxBrightness = (int)m.MaxBrightness,
            SupportsDdcCi = m.SupportsDdcCi,
            IsLaptopInternal = m.IsLaptopInternal
        }).ToList();

        LoggerService.Success($"Detectados {Monitors.Count} monitores ({Monitors.Count(m => m.SupportsDdcCi)} con soporte DDC/CI).");
        MonitorsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Sets brightness for all monitors that support DDC/CI
    /// </summary>
    public void SetAll(int brightness)
    {
        foreach (var monitor in Monitors.Where(m => m.SupportsDdcCi))
        {
            SetBrightness(monitor, brightness);
        }
    }

    /// <summary>
    /// Sets brightness for a specific monitor
    /// </summary>
    public void SetBrightness(MonitorState monitor, int brightness)
    {
        if (!monitor.SupportsDdcCi)
        {
            LoggerService.Warning($"El monitor {monitor.Name} no soporta DDC/CI.");
            return;
        }

        var hMonitor = new IntPtr(long.Parse(monitor.Id));
        if (_controller.TrySetBrightness(hMonitor, brightness))
        {
            LoggerService.Info($"Brillo ajustado: {monitor.Name} -> {brightness}%");
            monitor.Brightness = brightness;
            MonitorBrightnessChanged?.Invoke(this, monitor);
        }
        else
        {
            LoggerService.Error($"Error al ajustar brillo en {monitor.Name}");
        }
    }

    /// <summary>
    /// Gets current brightness for a monitor
    /// </summary>
    public int GetCurrentBrightness(MonitorState monitor)
    {
        if (!monitor.SupportsDdcCi)
            return monitor.Brightness;

        var hMonitor = new IntPtr(long.Parse(monitor.Id));
        if (_controller.TryGetBrightness(hMonitor, out uint min, out int current, out uint max))
        {
            monitor.Brightness = current;
            return current;
        }
        return monitor.Brightness;
    }

    /// <summary>
    /// Increases brightness by a percentage
    /// </summary>
    public void IncreaseBrightness(int percent = 10)
    {
        var newValue = Math.Min(100, Monitors.FirstOrDefault()?.Brightness + percent ?? 100);
        SetAll(newValue);
    }

    /// <summary>
    /// Decreases brightness by a percentage
    /// </summary>
    public void DecreaseBrightness(int percent = 10)
    {
        var newValue = Math.Max(0, Monitors.FirstOrDefault()?.Brightness - percent ?? 0);
        SetAll(newValue);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _detector.Dispose();
            _controller.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
