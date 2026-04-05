using BrightControl.Core.Models;

namespace BrightControl.Core.Services;

/// <summary>
/// Service for automatic brightness adjustment based on time rules
/// </summary>
public class AutoBrightnessService : IDisposable
{
    private readonly MonitorManager _monitorManager;
    private CancellationTokenSource? _cts;
    private Task? _runningTask;
    private bool _disposed;

    public event EventHandler<BrightnessRule>? RuleApplied;
    public event EventHandler? ServiceStarted;
    public event EventHandler? ServiceStopped;

    public bool IsRunning => _runningTask != null && !_runningTask.IsCompleted;
    public List<BrightnessRule> Rules { get; } = new();

    public AutoBrightnessService(MonitorManager monitorManager)
    {
        _monitorManager = monitorManager;
        InitializeDefaultRules();
    }

    private void InitializeDefaultRules()
    {
        Rules.AddRange(new[]
        {
            new BrightnessRule
            {
                Id = 1,
                Name = "Morning",
                Days = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, 
                               DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, 
                               DayOfWeek.Sunday },
                StartTime = new TimeSpan(7, 0, 0),
                EndTime = new TimeSpan(12, 0, 0),
                Brightness = 90,
                Priority = 1
            },
            new BrightnessRule
            {
                Id = 2,
                Name = "Afternoon",
                Days = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, 
                               DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, 
                               DayOfWeek.Sunday },
                StartTime = new TimeSpan(12, 0, 0),
                EndTime = new TimeSpan(17, 0, 0),
                Brightness = 80,
                Priority = 2
            },
            new BrightnessRule
            {
                Id = 3,
                Name = "Evening",
                Days = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, 
                               DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, 
                               DayOfWeek.Sunday },
                StartTime = new TimeSpan(17, 0, 0),
                EndTime = new TimeSpan(20, 0, 0),
                Brightness = 60,
                Priority = 3
            },
            new BrightnessRule
            {
                Id = 4,
                Name = "Night",
                Days = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, 
                               DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, 
                               DayOfWeek.Sunday },
                StartTime = new TimeSpan(20, 0, 0),
                EndTime = new TimeSpan(7, 0, 0),
                Brightness = 30,
                Priority = 4
            }
        });
    }

    /// <summary>
    /// Starts the auto-brightness service
    /// </summary>
    public void Start()
    {
        if (IsRunning) return;

        _cts = new CancellationTokenSource();
        _runningTask = RunAsync(_cts.Token);
        ServiceStarted?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Stops the auto-brightness service
    /// </summary>
    public void Stop()
    {
        if (!IsRunning) return;

        _cts?.Cancel();
        ServiceStopped?.Invoke(this, EventArgs.Empty);
    }

    private async Task RunAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                ApplyCurrentRule();
                await Task.Delay(TimeSpan.FromMinutes(1), ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>
    /// Applies the rule that matches the current time
    /// </summary>
    public void ApplyCurrentRule()
    {
        var now = DateTime.Now;
        var currentDay = now.DayOfWeek;
        var currentTime = now.TimeOfDay;

        var matchingRule = Rules
            .Where(r => r.IsEnabled && r.Days.Contains(currentDay))
            .Where(r => IsTimeInRange(currentTime, r.StartTime, r.EndTime))
            .OrderBy(r => r.Priority)
            .FirstOrDefault();

        if (matchingRule != null)
        {
            _monitorManager.SetAll(matchingRule.Brightness);
            RuleApplied?.Invoke(this, matchingRule);
        }
    }

    private static bool IsTimeInRange(TimeSpan current, TimeSpan start, TimeSpan end)
    {
        if (start <= end)
        {
            return current >= start && current < end;
        }
        else
        {
            return current >= start || current < end;
        }
    }

    /// <summary>
    /// Adds a new brightness rule
    /// </summary>
    public void AddRule(BrightnessRule rule)
    {
        rule.Id = Rules.Count > 0 ? Rules.Max(r => r.Id) + 1 : 1;
        Rules.Add(rule);
    }

    /// <summary>
    /// Removes a brightness rule
    /// </summary>
    public void RemoveRule(int ruleId)
    {
        var rule = Rules.FirstOrDefault(r => r.Id == ruleId);
        if (rule != null)
            Rules.Remove(rule);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            Stop();
            _cts?.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
