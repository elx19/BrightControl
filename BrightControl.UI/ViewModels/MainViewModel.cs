using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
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
    private Profile? selectedProfile;

    [ObservableProperty]
    private string currentTheme = "Dark";

    [ObservableProperty]
    private string currentLanguage = "es";

    public event EventHandler? ProfilesChanged;
    public ObservableCollection<LogEntry> LogEntries => LoggerService.Entries;

    public MainViewModel()
    {
        LoggerService.UIDispatcher = (action) => System.Windows.Application.Current?.Dispatcher.Invoke(action);
        LoggerService.Info("Inicializando BrightControl v1.0.5...");

        _monitorManager = new MonitorManager();
        var profileRepo = new JsonProfileRepository();
        _settingsRepository = new JsonSettingsRepository();
        _profileService = new ProfileService(profileRepo);
        _autoBrightnessService = new AutoBrightnessService(_monitorManager);
        _hotkeyService = new HotkeyService();

        _monitorManager.MonitorsChanged += OnMonitorsChanged;
        _autoBrightnessService.RuleApplied += OnAutoBrightnessRuleApplied;
        
        _hotkeyService.BrightnessIncrease += (s, e) => {
            LoggerService.Info("Hotkey: +Brillo");
            IncreaseBrightness();
        };
        _hotkeyService.BrightnessDecrease += (s, e) => {
            LoggerService.Info("Hotkey: -Brillo");
            DecreaseBrightness();
        };
        _profileService.ProfilesChanged += (s, e) => ProfilesChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task InitializeAsync()
    {
        await _profileService.LoadAsync();
        var settings = await _settingsRepository.LoadAsync();
        
        AutoBrightnessEnabled = settings.AutoBrightness;
        CurrentTheme = settings.MinimizeToTray ? "Dark" : "Dark"; // Fallback to Dark for now
        
        UpdateResources();

        var rules = await LoadRulesAsync();
        if (rules.Any())
        {
            _autoBrightnessService.Rules.Clear();
            foreach (var rule in rules) _autoBrightnessService.AddRule(rule);
        }

        if (AutoBrightnessEnabled) _autoBrightnessService.Start();

        _monitorManager.Refresh();
        RefreshMonitorList();
        LoadProfiles();

        // Cargar brillo inicial del primer monitor o usar 80 solo si no hay nada
        if (_monitorManager.Monitors.Any())
        {
            globalBrightness = _monitorManager.Monitors.First().Brightness;
            OnPropertyChanged(nameof(GlobalBrightness));
        }
    }

    [RelayCommand]
    private void SetTheme(string themeName)
    {
        CurrentTheme = themeName;
        UpdateResources();
        LoggerService.Info($"Tema: {themeName}");
    }

    [RelayCommand]
    private void SetLanguage(string langCode)
    {
        CurrentLanguage = langCode;
        UpdateResources();
        LoggerService.Info($"Idioma: {langCode}");
    }

    private void UpdateResources()
    {
        var app = System.Windows.Application.Current;
        if (app == null) return;

        app.Resources.MergedDictionaries.Clear();
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"pack://application:,,,/Themes/{CurrentTheme}.xaml", UriKind.Absolute) });
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"pack://application:,,,/Languages/{CurrentLanguage}.xaml", UriKind.Absolute) });
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Resources/Styles.xaml", UriKind.Absolute) });
    }

    public void RegisterHotkeys(IntPtr hwnd) => _hotkeyService.Register(hwnd);
    public void ProcessHotkey(int msg, IntPtr wParam) => _hotkeyService.ProcessMessage(msg, wParam);

    private void RefreshMonitorList()
    {
        Monitors.Clear();
        foreach (var m in _monitorManager.Monitors)
            Monitors.Add(new MonitorViewModel(_monitorManager, m));
    }

    private void LoadProfiles()
    {
        Profiles.Clear();
        foreach (var p in _profileService.Profiles) Profiles.Add(p);
        if (Profiles.Any()) SelectedProfile = Profiles.First();
    }

    private DateTime _lastManualChange = DateTime.MinValue;
    private readonly TimeSpan _autoBrightnessPauseDuration = TimeSpan.FromMinutes(30);
    private CancellationTokenSource? _sliderDebounceCts;

    partial void OnGlobalBrightnessChanged(int value)
    {
        _lastManualChange = DateTime.Now;
        
        // Debounce DDC/CI commands to prevent hardware saturation
        _sliderDebounceCts?.Cancel();
        _sliderDebounceCts = new CancellationTokenSource();
        var token = _sliderDebounceCts.Token;

        Task.Run(async () => {
            try {
                await Task.Delay(50, token); // 50ms smooth debounce
                if (token.IsCancellationRequested) return;

                _monitorManager.SetAll(value);
                System.Windows.Application.Current?.Dispatcher.Invoke(() => {
                    foreach (var m in Monitors) m.Brightness = value;
                });
            } catch (TaskCanceledException) {}
        }, token);
    }

    private void OnAutoBrightnessRuleApplied(object? s, BrightnessRule r)
    {
        // Only apply auto-brightness if there hasn't been a manual change recently
        if (DateTime.Now - _lastManualChange < _autoBrightnessPauseDuration)
        {
            LoggerService.Info($"Auto-brillo ignorado: Cambio manual reciente ({r.Name} -> {r.Brightness}%)");
            return;
        }

        System.Windows.Application.Current?.Dispatcher.Invoke(() => {
            // Update without triggering OnGlobalBrightnessChanged loop
            globalBrightness = r.Brightness;
            OnPropertyChanged(nameof(GlobalBrightness));
            _monitorManager.SetAll(r.Brightness);
            foreach (var m in Monitors) m.Brightness = r.Brightness;
            LoggerService.Info($"Auto-brillo aplicado: {r.Name} -> {r.Brightness}%");
        });
    }

    private void OnMonitorsChanged(object? s, EventArgs e) => System.Windows.Application.Current?.Dispatcher.Invoke(RefreshMonitorList);

    [RelayCommand] private void Refresh() { _monitorManager.Refresh(); RefreshMonitorList(); }
    [RelayCommand] private void IncreaseBrightness() => GlobalBrightness = Math.Min(100, GlobalBrightness + 10);
    [RelayCommand] private void DecreaseBrightness() => GlobalBrightness = Math.Max(0, GlobalBrightness - 10);

    [RelayCommand]
    private async Task ApplyProfile(Profile? profile)
    {
        if (profile == null) return;
        _profileService.ApplyProfile(profile, _monitorManager);
        ActiveProfileName = profile.Name;
        
        globalBrightness = profile.GlobalBrightness;
        OnPropertyChanged(nameof(GlobalBrightness));
        
        foreach (var m in Monitors) m.Refresh();
        LoggerService.Success($"Perfil '{profile.Name}' aplicado ({profile.GlobalBrightness}%)");
    }

    [RelayCommand]
    private async Task UpdateProfile(Profile? profile)
    {
        if (profile == null) return;
        profile.GlobalBrightness = GlobalBrightness;
        foreach (var m in Monitors) profile.PerMonitor[m.Name] = m.Brightness;
        await _profileService.SaveProfileAsync(profile);
        LoggerService.Success($"Guardado: {profile.Name} -> {GlobalBrightness}%");
    }

    [RelayCommand]
    private void ToggleAutoBrightness()
    {
        if (AutoBrightnessEnabled) _autoBrightnessService.Start();
        else _autoBrightnessService.Stop();
    }

    private async Task<List<BrightnessRule>> LoadRulesAsync()
    {
        var appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BrightControl");
        var filePath = Path.Combine(appData, "config.json");
        if (!File.Exists(filePath)) return new List<BrightnessRule>();
        try {
            var json = await File.ReadAllTextAsync(filePath);
            var options = new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase };
            var data = System.Text.Json.JsonSerializer.Deserialize<ConfigDataInternal>(json, options);
            return data?.Rules ?? new List<BrightnessRule>();
        } catch { return new List<BrightnessRule>(); }
    }

    private class ConfigDataInternal { public List<BrightnessRule> Rules { get; set; } = new(); }
    public MonitorManager MonitorManager => _monitorManager;
    public AutoBrightnessService AutoBrightnessService => _autoBrightnessService;

    public void Dispose()
    {
        if (!_disposed) {
            _hotkeyService.Dispose();
            _autoBrightnessService.Dispose();
            _monitorManager.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
