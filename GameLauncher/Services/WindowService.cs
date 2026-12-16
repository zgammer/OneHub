using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace GameLauncher.Services;

/// <summary>Показ окна поверх игры и возврат обратно.</summary>
public static class WindowService
{
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint from, uint to, bool attach);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int command);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hWnd, int attribute, ref int value, int size);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int index, IntPtr value);

    private const int SwRestore = 9;
    private const int GwlExStyle = -20;
    private const long WsExToolWindow = 0x80;
    private const long WsExAppWindow = 0x40000;
    private static IntPtr _previous;

    public static void BringToFront(Window window)
    {
        var handle = new WindowInteropHelper(window).EnsureHandle();
        var foreground = GetForegroundWindow();
        if (foreground != handle) _previous = foreground;

        window.Show();
        if (window.WindowState == WindowState.Minimized) ShowWindow(handle, SwRestore);

        // Windows не даёт фоновым программам забирать фокус, поэтому
        // на время подключаемся к потоку активного окна.
        var foregroundThread = GetWindowThreadProcessId(foreground, out _);
        var ownThread = GetCurrentThreadId();
        var attached = foregroundThread != ownThread && AttachThreadInput(ownThread, foregroundThread, true);
        window.Topmost = true;
        SetForegroundWindow(handle);
        window.Activate();
        window.Topmost = false;
        if (attached) AttachThreadInput(ownThread, foregroundThread, false);
    }

    public static void ReturnToPrevious()
    {
        if (_previous == IntPtr.Zero || !IsWindow(_previous)) return;
        if (IsIconic(_previous)) ShowWindow(_previous, SwRestore);
        SetForegroundWindow(_previous);
        _previous = IntPtr.Zero;
    }

    /// <summary>Убирает окно из Alt+Tab, Win+Tab и с панели задач.</summary>
    public static void HideFromAltTab(Window window)
    {
        var handle = new WindowInteropHelper(window).EnsureHandle();
        var style = GetWindowLongPtr(handle, GwlExStyle).ToInt64();
        SetWindowLongPtr(handle, GwlExStyle, new IntPtr((style | WsExToolWindow) & ~WsExAppWindow));
    }

    /// <summary>Скруглённые углы Windows 11.</summary>
    public static void RoundCorners(Window window)
    {
        var handle = new WindowInteropHelper(window).EnsureHandle();
        var round = 2;
        DwmSetWindowAttribute(handle, 33, ref round, sizeof(int));
    }
}
