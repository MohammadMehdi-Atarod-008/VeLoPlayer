using System.Diagnostics;
using System.Runtime.InteropServices;

namespace VeLoPlayer.Services;

public static class WindowDiagnostics
{
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    public static int CountVisibleTopLevelWindows(int processId)
    {
        var count = 0;
        EnumWindows((hWnd, _) =>
        {
            GetWindowThreadProcessId(hWnd, out var ownerProcessId);
            if (ownerProcessId == (uint)processId && IsWindowVisible(hWnd)) count++;
            return true;
        }, IntPtr.Zero);
        return count;
    }

    public static IntPtr GetCurrentProcessMainWindow() => Process.GetCurrentProcess().MainWindowHandle;
}
