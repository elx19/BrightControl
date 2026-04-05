using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BrightControl.Core.Models;
using BrightControl.Core.Services;

namespace BrightControl.UI.ViewModels;

public partial class MonitorViewModel : ObservableObject
{
    private readonly MonitorManager _manager;
    private readonly MonitorState _monitor;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BrightnessLabel))]
    private int brightness;

    [ObservableProperty]
    private bool supportsDdcCi;

    [ObservableProperty]
    private bool isLaptopInternal;

    public string BrightnessLabel => $"{Brightness}%";

    public MonitorViewModel(MonitorManager manager, MonitorState monitor)
    {
        _manager = manager;
        _monitor = monitor;
        Name = monitor.Name;
        Brightness = monitor.Brightness;
        SupportsDdcCi = monitor.SupportsDdcCi;
        IsLaptopInternal = monitor.IsLaptopInternal;
    }

    partial void OnBrightnessChanged(int value)
    {
        if (SupportsDdcCi)
        {
            _manager.SetBrightness(_monitor, value);
        }
    }

    [RelayCommand]
    private void Reset()
    {
        Brightness = 80;
    }

    [RelayCommand]
    private void Increase()
    {
        Brightness = Math.Min(100, Brightness + 10);
    }

    [RelayCommand]
    private void Decrease()
    {
        Brightness = Math.Max(0, Brightness - 10);
    }

    public void Refresh()
    {
        var current = _manager.GetCurrentBrightness(_monitor);
        Brightness = current;
    }
}
