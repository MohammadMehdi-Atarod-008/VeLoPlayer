using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Shell;

namespace VeLoPlayer.Services;

public enum PlayerWindowMode { Normal, Maximized, MiniPlayer, Fullscreen }

/// <summary>Transitions the existing MainWindow only. It never creates or reparents a player window.</summary>
public sealed class WindowStateManager
{
    private readonly Window _window;
    private readonly WindowChrome? _normalChrome;
    private PlayerWindowMode _mode = PlayerWindowMode.Normal;
    private PlayerWindowMode _modeBeforeFullscreen = PlayerWindowMode.Normal;
    private WindowState _savedWindowState;
    private WindowStyle _savedWindowStyle;
    private ResizeMode _savedResizeMode;
    private bool _savedTopmost;
    private NativeRect _savedBounds;
    private double _savedMiniWidth;
    private double _savedMiniHeight;
    private double _savedMiniLeft;
    private double _savedMiniTop;
    private double _savedMinWidth;
    private double _savedMinHeight;
    private WindowState _stateBeforeMini;
    private PlayerWindowMode _modeBeforeMini;

    private const uint SwpNoZOrder = 0x0004;
    private const uint MonitorDefaultToNearest = 0x00000002;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MonitorInfo { public int Size; public NativeRect Monitor; public NativeRect Work; public uint Flags; }
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromRect(ref NativeRect rect, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);
    private const uint SwpNoOwnerZOrder = 0x0200;
    private const uint SwpFrameChanged = 0x0020;
    private const uint SwpShowWindow = 0x0040;
    private static readonly IntPtr HwndTop = IntPtr.Zero;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    public PlayerWindowMode Mode => _mode;
    public bool IsFullscreen => _mode == PlayerWindowMode.Fullscreen;
    public bool IsMiniPlayer => _mode == PlayerWindowMode.MiniPlayer;

    public WindowStateManager(Window window)
    {
        _window = window;
        _normalChrome = WindowChrome.GetWindowChrome(window);
    }

    public void ToggleFullscreen()
    {
        if (IsFullscreen) ExitFullscreen();
        else EnterFullscreen();
    }

    public void EnterFullscreen()
    {
        if (IsFullscreen) return;
        _modeBeforeFullscreen = _mode;
        _savedWindowState = _window.WindowState;
        _savedWindowStyle = _window.WindowStyle;
        _savedResizeMode = _window.ResizeMode;
        _savedTopmost = _window.Topmost;
        var originalHandle = new WindowInteropHelper(_window).Handle;
        if (!GetWindowRect(originalHandle, out _savedBounds) || _savedBounds.Right - _savedBounds.Left < 200 || _savedBounds.Bottom - _savedBounds.Top < 100)
            _savedBounds = new NativeRect { Left = 100, Top = 100, Right = 1360, Bottom = 840 };

        try
        {
            _window.WindowState = WindowState.Normal;
            _window.WindowStyle = WindowStyle.None;
            _window.ResizeMode = ResizeMode.NoResize;
            WindowChrome.SetWindowChrome(_window, null);
            _window.Topmost = true;
            _window.Activate();

            var handle = new WindowInteropHelper(_window).Handle;
            var monitor = MonitorFromWindow(handle, MonitorDefaultToNearest);
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info))
                throw new InvalidOperationException("Unable to detect the active monitor for fullscreen.");
            var bounds = info.Monitor;
            if (!SetWindowPos(handle, HwndTop, bounds.Left, bounds.Top, bounds.Right - bounds.Left, bounds.Bottom - bounds.Top,
                    SwpNoOwnerZOrder | SwpFrameChanged | SwpShowWindow))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "Could not resize the main window for fullscreen.");
            _mode = PlayerWindowMode.Fullscreen;
        }
        catch
        {
            // Roll back the native window properties if any part of the transition failed.
            _window.Topmost = _savedTopmost;
            _window.WindowStyle = _savedWindowStyle;
            _window.ResizeMode = _savedResizeMode;
            WindowChrome.SetWindowChrome(_window, _normalChrome);
            _window.WindowState = _savedWindowState;
            if (_savedWindowState == WindowState.Normal)
            {
                var handle = new WindowInteropHelper(_window).Handle;
                SetWindowPos(handle, HwndTop, _savedBounds.Left, _savedBounds.Top,
                    _savedBounds.Right - _savedBounds.Left, _savedBounds.Bottom - _savedBounds.Top,
                    SwpNoOwnerZOrder | SwpFrameChanged | SwpShowWindow);
            }
            throw;
        }
    }

    public void ExitFullscreen()
    {
        if (!IsFullscreen) return;
        var handle = new WindowInteropHelper(_window).Handle;
        _window.Topmost = _savedTopmost;
        _window.WindowStyle = _savedWindowStyle;
        _window.ResizeMode = _savedResizeMode;
        WindowChrome.SetWindowChrome(_window, _normalChrome);
        _window.WindowState = WindowState.Normal;
        if (_savedWindowState == WindowState.Maximized)
        {
            _window.WindowState = WindowState.Maximized;
        }
        else
        {
            var restoreBounds = _savedBounds;
            var monitor = MonitorFromRect(ref restoreBounds, MonitorDefaultToNearest);
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
            {
                var workWidth = Math.Max(200, info.Work.Right - info.Work.Left);
                var workHeight = Math.Max(120, info.Work.Bottom - info.Work.Top);
                var width = Math.Clamp(restoreBounds.Right - restoreBounds.Left, 200, workWidth);
                var height = Math.Clamp(restoreBounds.Bottom - restoreBounds.Top, 120, workHeight);
                // Clamp the restored window into the nearest surviving monitor after display removal.
                restoreBounds.Left = Math.Clamp(restoreBounds.Left, info.Work.Left, info.Work.Right - width);
                restoreBounds.Top = Math.Clamp(restoreBounds.Top, info.Work.Top, info.Work.Bottom - height);
                restoreBounds.Right = restoreBounds.Left + width;
                restoreBounds.Bottom = restoreBounds.Top + height;
            }
            SetWindowPos(handle, HwndTop, restoreBounds.Left, restoreBounds.Top,
                restoreBounds.Right - restoreBounds.Left, restoreBounds.Bottom - restoreBounds.Top,
                SwpNoZOrder | SwpNoOwnerZOrder | SwpFrameChanged | SwpShowWindow);
        }
        _mode = _modeBeforeFullscreen == PlayerWindowMode.Fullscreen ? PlayerWindowMode.Normal : _modeBeforeFullscreen;
    }

    public void ToggleMiniPlayer()
    {
        if (IsFullscreen) ExitFullscreen();
        if (IsMiniPlayer)
        {
            _window.MinWidth = _savedMinWidth;
            _window.MinHeight = _savedMinHeight;
            _window.WindowState = WindowState.Normal;
            _window.Left = _savedMiniLeft;
            _window.Top = _savedMiniTop;
            _window.Width = Math.Max(_savedMiniWidth, _savedMinWidth);
            _window.Height = Math.Max(_savedMiniHeight, _savedMinHeight);
            if (_stateBeforeMini == WindowState.Maximized) _window.WindowState = WindowState.Maximized;
            _mode = _modeBeforeMini;
        }
        else
        {
            _modeBeforeMini = _mode;
            _stateBeforeMini = _window.WindowState;
            var restore = _window.RestoreBounds;
            _savedMiniLeft = restore.Left;
            _savedMiniTop = restore.Top;
            _savedMiniWidth = restore.Width;
            _savedMiniHeight = restore.Height;
            _savedMinWidth = _window.MinWidth;
            _savedMinHeight = _window.MinHeight;
            _window.WindowState = WindowState.Normal;
            _window.MinWidth = 320;
            _window.MinHeight = 120;
            _window.Width = 430;
            _window.Height = 172;
            _mode = PlayerWindowMode.MiniPlayer;
        }
        _window.Activate();
    }

    public void SetMaximized(bool maximized)
    {
        if (IsFullscreen || IsMiniPlayer) return;
        _window.WindowState = maximized ? WindowState.Maximized : WindowState.Normal;
        _mode = maximized ? PlayerWindowMode.Maximized : PlayerWindowMode.Normal;
    }
}
