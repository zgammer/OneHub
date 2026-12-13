using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GameLauncher.Services;

/// <summary>
/// Настройка Steam «Guide button focuses Steam». Вызывается установщиком:
/// при установке выключает переход в Steam по кнопке Xbox, при удалении по желанию включает.
/// </summary>
public static class SteamGuideButton
{
    public const int Done = 0;
    public const int Failed = 1;
    public const int SteamIsRunning = 2;

    private const string Key = "Controller_CheckGuideButton";

    // Параметр верхнего уровня: ровно один отступ.
    private static readonly Regex Line = new($"^\t\"{Key}\"\t\t\"(?<value>[^\"]*)\"\r?\n", RegexOptions.Multiline);
    private static readonly Regex Root = new("\\A\"UserLocalConfigStore\"\r?\n\\{(?<end>\r?\n)");

    /// <summary>Меняет одну строку, остальное не трогает.</summary>
    public static string Write(string vdf, string value)
    {
        var line = Line.Match(vdf);
        if (line.Success)
        {
            var old = line.Groups["value"];
            return vdf.Remove(old.Index, old.Length).Insert(old.Index, value);
        }

        var root = Root.Match(vdf);
        if (!root.Success) return vdf;
        return vdf.Insert(root.Index + root.Length, $"\t\"{Key}\"\t\t\"{value}\"{root.Groups["end"].Value}");
    }

    /// <summary>Включает или выключает переход в Steam у всех его пользователей.</summary>
    public static void Set(string steamDir, bool enabled)
    {
        var userData = Path.Combine(steamDir, "userdata");
        if (!Directory.Exists(userData)) return;

        foreach (var user in Directory.GetDirectories(userData))
        {
            var file = Path.Combine(user, "config", "localconfig.vdf");
            if (!File.Exists(file)) continue;

            var text = File.ReadAllText(file);
            var changed = Write(text, enabled ? "1" : "0");
            if (changed != text) Replace(file, changed);
        }
    }

    /// <summary>Выполняет команду установщика и возвращает код выхода.</summary>
    public static int Run(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            if (key?.GetValue("SteamPath") is not string path) return Done;
            var steam = Path.GetFullPath(path);
            var exe = Path.Combine(steam, "steam.exe");

            // Steam при выходе переписывает свои настройки и стёр бы изменение,
            // поэтому сначала полностью закрываем его. Обратно не запускаем.
            if (IsRunning())
            {
                // Пока идёт игра из Steam, закрывать его нельзя.
                var playing = key.GetValue("RunningAppID") is int app && app != 0;
                if (playing || !File.Exists(exe) || !Close(exe)) return SteamIsRunning;
            }

            Set(steam, enabled);
            return Done;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException
                                      or System.ComponentModel.Win32Exception)
        {
            Trace.WriteLine("Настройка Steam не изменена: " + e.Message);
            return Failed;
        }
    }

    private static bool IsRunning() => Process.GetProcessesByName("steam").Length > 0;

    /// <summary>Просит Steam выйти штатно и ждёт до минуты.</summary>
    private static bool Close(string exe)
    {
        Process.Start(new ProcessStartInfo(exe, "-shutdown") { UseShellExecute = true })?.Dispose();
        for (var waited = 0; waited < 60_000; waited += 500)
        {
            Thread.Sleep(500);
            if (!IsRunning()) return true;
        }
        return false;
    }

    private static void Replace(string file, string text)
    {
        var temp = file + ".onehub";
        File.WriteAllText(temp, text, new UTF8Encoding(false));
        File.Move(temp, file, overwrite: true);
    }
}
