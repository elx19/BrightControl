using System.Drawing;
using System.Windows;
using H.NotifyIcon;
using BrightControl.UI.ViewModels;

namespace BrightControl.UI;

public partial class App : Application
{
    private MainWindow? _mainWindow;
    private MainViewModel? _mainViewModel;
    private TaskbarIcon? _trayIcon;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Create and show main window
        _mainWindow = new MainWindow();
        _mainViewModel = _mainWindow.DataContext as MainViewModel;

        if (_mainViewModel != null)
        {
            _mainViewModel.ProfilesChanged += (s, ev) => Dispatcher.Invoke(RefreshTrayMenu);
        }

        // Create tray icon
        _trayIcon = CreateTrayIcon();
        
        // Minimize to tray behavior
        _mainWindow.StateChanged += MainWindow_StateChanged;
        _mainWindow.Closing += MainWindow_Closing;
        
        _mainWindow.Show();
    }

    private TaskbarIcon CreateTrayIcon()
    {
        var icon = new TaskbarIcon
        {
            ToolTipText = "BrightControl",
            ContextMenu = CreateContextMenu()
        };

        using var bitmap = new Bitmap(256, 256);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        // Circle background
        var rect = new Rectangle(20, 20, 216, 216);
        using (var brush = new System.Drawing.Drawing2D.LinearGradientBrush(rect, Color.FromArgb(245, 194, 231), Color.FromArgb(180, 190, 254), 45f))
        {
            g.FillEllipse(brush, rect);
        }

        // Sun center
        g.FillEllipse(Brushes.White, 80, 80, 96, 96);

        // Rays
        using (var pen = new Pen(Color.White, 12))
        {
            pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
            pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;

            for (int i = 0; i < 8; i++)
            {
                double angle = i * Math.PI / 4;
                float x1 = 128 + (float)(Math.Cos(angle) * 60);
                float y1 = 128 + (float)(Math.Sin(angle) * 60);
                float x2 = 128 + (float)(Math.Cos(angle) * 95);
                float y2 = 128 + (float)(Math.Sin(angle) * 95);
                g.DrawLine(pen, x1, y1, x2, y2);
            }
        }

        var iconHandle = bitmap.GetHicon();
        icon.Icon = Icon.FromHandle(iconHandle);
        return icon;
    }
    }

    private void RefreshTrayMenu()
    {
        if (_trayIcon != null)
        {
            _trayIcon.ContextMenu = CreateContextMenu();
        }
    }

    private System.Windows.Controls.ContextMenu CreateContextMenu()
    {
        var menu = new System.Windows.Controls.ContextMenu();

        var showItem = new System.Windows.Controls.MenuItem { Header = "Mostrar Ventana", FontWeight = FontWeights.Bold };
        showItem.Click += ShowWindow_Click;
        menu.Items.Add(showItem);

        menu.Items.Add(new System.Windows.Controls.Separator());

        // Perfiles
        if (_mainViewModel != null && _mainViewModel.Profiles.Any())
        {
            var profilesItem = new System.Windows.Controls.MenuItem { Header = "Perfiles" };
            foreach (var profile in _mainViewModel.Profiles)
            {
                var profileItem = new System.Windows.Controls.MenuItem 
                { 
                    Header = profile.Name,
                    IsChecked = profile.Name == _mainViewModel.ActiveProfileName
                };
                profileItem.Click += (s, e) => _mainViewModel.ApplyProfileCommand.Execute(profile);
                profilesItem.Items.Add(profileItem);
            }
            menu.Items.Add(profilesItem);
            menu.Items.Add(new System.Windows.Controls.Separator());
        }

        var increaseItem = new System.Windows.Controls.MenuItem { Header = "Brillo +10%" };
        increaseItem.Click += IncreaseBrightness_Click;
        menu.Items.Add(increaseItem);

        var decreaseItem = new System.Windows.Controls.MenuItem { Header = "Brillo -10%" };
        decreaseItem.Click += DecreaseBrightness_Click;
        menu.Items.Add(decreaseItem);

        menu.Items.Add(new System.Windows.Controls.Separator());

        var exitItem = new System.Windows.Controls.MenuItem { Header = "Salir" };
        exitItem.Click += Exit_Click;
        menu.Items.Add(exitItem);

        return menu;
    }

    private void MainWindow_StateChanged(object? sender, EventArgs e)
    {
        if (_mainWindow != null && _mainWindow.WindowState == WindowState.Minimized)
        {
            _mainWindow.Hide();
        }
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // Prevent closing, minimize to tray instead
        if (_mainWindow != null)
        {
            e.Cancel = true;
            _mainWindow.Hide();
        }
    }

    private void ShowWindow_Click(object sender, RoutedEventArgs e)
    {
        if (_mainWindow != null)
        {
            _mainWindow.Show();
            _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Activate();
        }
    }

    private void IncreaseBrightness_Click(object sender, RoutedEventArgs e)
    {
        _mainViewModel?.IncreaseBrightnessCommand.Execute(null);
    }

    private void DecreaseBrightness_Click(object sender, RoutedEventArgs e)
    {
        _mainViewModel?.DecreaseBrightnessCommand.Execute(null);
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        _mainViewModel?.Dispose();
        _trayIcon?.Dispose();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        base.OnExit(e);
    }
}
