using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BrightControl.Core.Models;
using BrightControl.Core.Services;
using BrightControl.Data.Json;

namespace BrightControl.UI.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly JsonSettingsRepository _repository;

    [ObservableProperty]
    private bool startWithWindows;

    [ObservableProperty]
    private bool minimizeToTray = true;

    [ObservableProperty]
    private bool autoBrightness;

    [ObservableProperty]
    private bool showNotifications = true;

    [ObservableProperty]
    private bool startMinimized;

    [ObservableProperty]
    private bool hotkeysEnabled = true;

    [ObservableProperty]
    private int hotkeyIncrement = 10;

    public SettingsViewModel()
    {
        _repository = new JsonSettingsRepository();
    }

    public async Task LoadAsync()
    {
        var settings = await _repository.LoadAsync();
        StartWithWindows = WindowsSettingsService.IsStartWithWindowsEnabled();
        MinimizeToTray = settings.MinimizeToTray;
        AutoBrightness = settings.AutoBrightness;
        ShowNotifications = settings.ShowNotifications;
        StartMinimized = settings.StartMinimized;
        HotkeysEnabled = settings.Hotkeys.Enabled;
        HotkeyIncrement = settings.Hotkeys.IncrementPercent;
    }

    [RelayCommand]
    private async Task Save()
    {
        WindowsSettingsService.SetStartWithWindows(StartWithWindows);

        var settings = new AppSettings
        {
            StartWithWindows = StartWithWindows,
            MinimizeToTray = MinimizeToTray,
            AutoBrightness = AutoBrightness,
            ShowNotifications = ShowNotifications,
            StartMinimized = StartMinimized,
            Hotkeys = new HotkeySettings
            {
                Enabled = HotkeysEnabled,
                IncrementPercent = HotkeyIncrement
            }
        };

        await _repository.SaveAsync(settings);
    }

    [RelayCommand]
    private async Task Reset()
    {
        var defaults = new AppSettings();
        StartWithWindows = defaults.StartWithWindows;
        MinimizeToTray = defaults.MinimizeToTray;
        AutoBrightness = defaults.AutoBrightness;
        ShowNotifications = defaults.ShowNotifications;
        StartMinimized = defaults.StartMinimized;
        HotkeysEnabled = defaults.Hotkeys.Enabled;
        HotkeyIncrement = defaults.Hotkeys.IncrementPercent;
        
        await Save();
    }
}
