using Microsoft.Win32;

namespace GameLauncher.Services;

public static class AutostartService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    // Сюда Windows записывает, что запись выключена в Диспетчере задач.
    private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string AppKey = @"Software\OneHub";
    private const string ValueName = "OneHub";
    private const string OldValueName = "GameLauncher"; // прежнее название программы

    private static string Command => $"\"{Environment.ProcessPath}\" --background";

    public static bool IsEnabled => IsRegistered && !IsDisabledByWindows;

    /// <summary>Пользователь уже решил про автозагрузку в установщике.</summary>
    public static bool ChosenByInstaller
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(AppKey);
            return key?.GetValue("AutostartChosen") is not null;
        }
    }

    private static bool IsRegistered
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) is string || key?.GetValue(OldValueName) is string;
        }
    }

    private static bool IsDisabledByWindows
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(ApprovedKey);
            // Нечётный первый байт означает «выключено».
            return key?.GetValue(ValueName) is byte[] { Length: > 0 } state && (state[0] & 1) == 1;
        }
    }

    public static void Set(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        key.DeleteValue(OldValueName, throwOnMissingValue: false);
        if (enabled)
        {
            key.SetValue(ValueName, Command);
            using var approved = Registry.CurrentUser.OpenSubKey(ApprovedKey, writable: true);
            approved?.DeleteValue(ValueName, throwOnMissingValue: false);
        }
        else key.DeleteValue(ValueName, throwOnMissingValue: false);
    }

    /// <summary>Если .exe переместили, обновляет путь в автозагрузке.</summary>
    public static void RefreshPath()
    {
        // Выключенную в Диспетчере задач запись не включаем обратно.
        if (IsEnabled) Set(true);
    }
}
