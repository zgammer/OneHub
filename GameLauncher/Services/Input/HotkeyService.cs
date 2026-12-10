using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace GameLauncher.Services.Input;

/// <summary>Глобальная комбинация Win+Ctrl+G.</summary>
public sealed class HotkeyService : IDisposable
{
    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint key);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private const int Id = 1;
    private const int WmHotkey = 0x0312;
    private const uint ModControl = 0x2, ModWin = 0x8, ModNoRepeat = 0x4000;

    private readonly IntPtr _handle;
    private readonly HwndSource _source;

    public event Action? Pressed;

    public HotkeyService(Window window)
    {
        _handle = new WindowInteropHelper(window).EnsureHandle();
        _source = HwndSource.FromHwnd(_handle)!;
        _source.AddHook(Hook);
        // Если комбинацию занял кто-то другой, остаются кнопка Xbox и значок в трее.
        RegisterHotKey(_handle, Id, ModWin | ModControl | ModNoRepeat, 'G');
    }

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == Id)
        {
            handled = true;
            Pressed?.Invoke();
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        UnregisterHotKey(_handle, Id);
        _source.RemoveHook(Hook);
    }
}
