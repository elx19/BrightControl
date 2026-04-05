using System.Runtime.InteropServices;

namespace BrightControl.Core.Services;

/// <summary>
/// Service for global hotkey registration and handling
/// </summary>
public class HotkeyService : IDisposable
{
    #region WinAPI

    private const int MOD_CONTROL = 0x0002;
    private const int MOD_ALT = 0x0001;
    private const int MOD_WIN = 0x0008;

    private const int VK_UP = 0x26;
    private const int VK_DOWN = 0x28;

    private const int WM_HOTKEY = 0x0312;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    #endregion

    private IntPtr _hwnd;
    private bool _registered;
    private bool _disposed;

    public const int HOTKEY_INCREASE = 1;
    public const int HOTKEY_DECREASE = 2;

    public event EventHandler? BrightnessIncrease;
    public event EventHandler? BrightnessDecrease;

    public bool UseWinModifier { get; set; } = true;

    /// <summary>
    /// Registers global hotkeys
    /// </summary>
    public void Register(IntPtr hwnd)
    {
        if (_registered) return;

        _hwnd = hwnd;
        int mod = UseWinModifier ? MOD_WIN : MOD_CONTROL | MOD_ALT;

        RegisterHotKey(_hwnd, HOTKEY_INCREASE, mod, VK_UP);
        RegisterHotKey(_hwnd, HOTKEY_DECREASE, mod, VK_DOWN);

        _registered = true;
    }

    /// <summary>
    /// Unregisters global hotkeys
    /// </summary>
    public void Unregister()
    {
        if (!_registered) return;

        UnregisterHotKey(_hwnd, HOTKEY_INCREASE);
        UnregisterHotKey(_hwnd, HOTKEY_DECREASE);

        _registered = false;
    }

    /// <summary>
    /// Processes a window message for hotkey events
    /// </summary>
    public void ProcessMessage(int msg, IntPtr wParam)
    {
        if (msg != WM_HOTKEY) return;

        switch (wParam.ToInt32())
        {
            case HOTKEY_INCREASE:
                BrightnessIncrease?.Invoke(this, EventArgs.Empty);
                break;
            case HOTKEY_DECREASE:
                BrightnessDecrease?.Invoke(this, EventArgs.Empty);
                break;
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            Unregister();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
