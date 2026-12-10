using Microsoft.Win32;

namespace GameLauncher.Services;

public static class AutostartService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "OneHub";
    private const string OldValueName = "GameLauncher"; // прежнее название программы

    private static string Command => $"\"{Environment.ProcessPath}\" --background";

    public static bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) is string || key?.GetValue(OldValueName) is string;
        }
    }

    public static void Set(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        key.DeleteValue(OldValueName, throwOnMissingValue: false);
        if (enabled) key.SetValue(ValueName, Command);
        else key.DeleteValue(ValueName, throwOnMissingValue: false);
    }

    /// <summary>Если .exe переместили, обновляет путь в автозагрузке.</summary>
    public static void RefreshPath()
    {
        if (IsEnabled) Set(true);
    }
}
