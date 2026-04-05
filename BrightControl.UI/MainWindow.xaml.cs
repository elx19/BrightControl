using System.Windows;
using System.Windows.Interop;
using BrightControl.UI.ViewModels;

namespace BrightControl.UI;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private HwndSource? _source;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel();
        DataContext = _viewModel;
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.InitializeAsync();
        
        // Register hotkeys
        var helper = new WindowInteropHelper(this);
        _viewModel.RegisterHotkeys(helper.Handle);

        // Add message hook for hotkeys
        _source = HwndSource.FromHwnd(helper.Handle);
        _source?.AddHook(HwndMessageHook);
    }

    private IntPtr HwndMessageHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        _viewModel.ProcessHotkey(msg, wParam);
        return IntPtr.Zero;
    }

    protected override void OnClosed(EventArgs e)
    {
        _source?.RemoveHook(HwndMessageHook);
        _source?.Dispose();
        base.OnClosed(e);
    }
}
