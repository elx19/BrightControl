using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BrightControl.Core.Services;
using BrightControl.Core.Models;
using BrightControl.Data.Json;

namespace BrightControl.UI.ViewModels;

public partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly MonitorManager _monitorManager;
    private readonly ProfileService _profileService;
    private readonly AutoBrightnessService _autoBrightnessService;
    private readonly HotkeyService _hotkeyService;
    private readonly JsonSettingsRepository _settingsRepository;
    private bool _disposed;

    [ObservableProperty]
    private ObservableCollection<MonitorViewModel> monitors = new();

    [ObservableProperty]
    private int globalBrightness = 80;

    [ObservableProperty]
    private bool autoBrightnessEnabled;

    [ObservableProperty]
    private string activeProfileName = "Default";

    [ObservableProperty]
    private ObservableCollection<Profile> profiles = new();

    [ObservableProperty]
    private bool isDarkMode = true;

    [RelayCommand]
    private void ToggleTheme()
    {
        IsDarkMode = !IsDarkMode;
        var theme = IsDarkMode ? "Dark" : "Light";
        var app = System.Windows.Application.Current;
        
        var themeUri = new Uri($"Themes/{theme}.xaml", UriKind.Relative);
        var resourceDict = System.Windows.Application.LoadComponent(themeUri) as ResourceDictionary;
        
        if (resourceDict != null)
        {
            app.Resources.MergedDictionaries.RemoveAt(0);
            app.Resources.MergedDictionaries.Insert(0, resourceDict);
            LoggerService.Info($"Tema cambiado a: {theme}");
        }
    }

    public MainViewModel()
    {
        // Set up logger dispatcher for the UI thread
        LoggerService.UIDispatcher = (action) => System.Windows.Application.Current?.Dispatcher.Invoke(action);

        LoggerService.Info("Inicializando aplicación...");
        _monitorManager = new MonitorManager();
        var profileRepo = new JsonProfileRepository();
        _settingsRepository = new JsonSettingsRepository();
        _profileService = new ProfileService(profileRepo);
        _autoBrightnessService = new AutoBrightnessService(_monitorManager);
        _hotkeyService = new HotkeyService();

        _monitorManager.MonitorsChanged += OnMonitorsChanged;
        _autoBrightnessService.RuleApplied += OnAutoBrightnessRuleApplied;
        _hotkeyService.BrightnessIncrease += (s, e) => {
            LoggerService.Info("Atajo detectado: Subir brillo");
            IncreaseBrightness();
        };
        _hotkeyService.BrightnessDecrease += (s, e) => {
            LoggerService.Info("Atajo detectado: Bajar brillo");
            DecreaseBrightness();
        };
        _profileService.ProfilesChanged += (s, e) => ProfilesChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task InitializeAsync()
    {
        _monitorManager.Refresh();
        await _profileService.LoadAsync();
        
        var settings = await _settingsRepository.LoadAsync();
        AutoBrightnessEnabled = settings.AutoBrightness;
        
        // Load rules into auto-brightness service
        var rules = await LoadRulesAsync();
        if (rules.Any())
        {
            _autoBrightnessService.Rules.Clear();
            foreach (var rule in rules) _autoBrightnessService.AddRule(rule);
        }

        if (AutoBrightnessEnabled)
        {
            _autoBrightnessService.Start();
        }

        RefreshMonitorList();
        LoadProfiles();

        GlobalBrightness = _monitorManager.Monitors.FirstOrDefault()?.Brightness ?? 80;
    }

    private async Task<List<BrightnessRule>> LoadRulesAsync()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var filePath = Path.Combine(appData, "BrightControl", "config.json");
        if (!File.Exists(filePath)) return new List<BrightnessRule>();

        try
        {
            var json = await File.ReadAllTextAsync(filePath);
            var options = new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase };
            var data = System.Text.Json.JsonSerializer.Deserialize<ConfigDataInternal>(json, options);
            return data?.Rules ?? new List<BrightnessRule>();
        }
        catch { return new List<BrightnessRule>(); }
    }

    private class ConfigDataInternal { public List<BrightnessRule> Rules { get; set; } = new(); }


    public void RegisterHotkeys(IntPtr hwnd)
    {
        _hotkeyService.Register(hwnd);
    }

    public void ProcessHotkey(int msg, IntPtr wParam)
    {
        _hotkeyService.ProcessMessage(msg, wParam);
    }

    private void RefreshMonitorList()
    {
        Monitors.Clear();
        foreach (var monitor in _monitorManager.Monitors)
        {
            var vm = new MonitorViewModel(_monitorManager, monitor);
            Monitors.Add(vm);
        }
    }

    private void LoadProfiles()
    {
        Profiles.Clear();
        foreach (var profile in _profileService.Profiles)
        {
            Profiles.Add(profile);
        }
    }

    partial void OnGlobalBrightnessChanged(int value)
    {
        _monitorManager.SetAll(value);
        foreach (var monitor in Monitors)
        {
            monitor.Brightness = value;
        }
    }

    private void OnMonitorsChanged(object? sender, EventArgs e)
    {
        System.Windows.Application.Current?.Dispatcher.Invoke(RefreshMonitorList);
    }

    private void OnAutoBrightnessRuleApplied(object? sender, BrightnessRule rule)
    {
        System.Windows.Application.Current?.Dispatcher.Invoke(() =>
        {
            GlobalBrightness = rule.Brightness;
        });
    }

    [RelayCommand]
    private void Refresh()
    {
        _monitorManager.Refresh();
        RefreshMonitorList();
    }

    [RelayCommand]
    private void IncreaseBrightness()
    {
        GlobalBrightness = Math.Min(100, GlobalBrightness + 10);
    }

    [RelayCommand]
    private void DecreaseBrightness()
    {
        GlobalBrightness = Math.Max(0, GlobalBrightness - 10);
    }

    [RelayCommand]
    private async Task ApplyProfile(Profile? profile)
    {
        if (profile == null) return;
        
        _profileService.ApplyProfile(profile, _monitorManager);
        ActiveProfileName = profile.Name;
        GlobalBrightness = profile.GlobalBrightness;
    }

    [RelayCommand]
    private async Task CreateProfile()
    {
        var name = $"Profile {Profiles.Count + 1}";
        var profile = await _profileService.CreateProfileAsync(name);
        profile.GlobalBrightness = GlobalBrightness;
        await _profileService.SaveProfileAsync(profile);
        LoadProfiles();
        SelectedProfile = profile;
    }

    [RelayCommand]
    private void ToggleAutoBrightness()
    {
        if (AutoBrightnessEnabled)
        {
            _autoBrightnessService.Start();
        }
        else
        {
            _autoBrightnessService.Stop();
        }
    }

    public MonitorManager MonitorManager => _monitorManager;
    public AutoBrightnessService AutoBrightnessService => _autoBrightnessService;

    public void Dispose()
    {
        if (!_disposed)
        {
            _hotkeyService.Dispose();
            _autoBrightnessService.Dispose();
            _monitorManager.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
