using GameLauncher.Models;
using Microsoft.Win32;

namespace GameLauncher.Services.Scanning;

public static class GogScanner
{
    public static IEnumerable<Game> Scan()
    {
        using var root = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\GOG.com\Games");
        if (root is null) yield break;

        foreach (var id in root.GetSubKeyNames())
        {
            using var key = root.OpenSubKey(id);
            var name = key?.GetValue("gameName") as string;
            var path = key?.GetValue("path") as string;
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(path) || !Directory.Exists(path)) continue;
            // У дополнений заполнено поле dependsOn.
            if (!string.IsNullOrEmpty(key?.GetValue("dependsOn") as string)) continue;

            var exe = key?.GetValue("exe") as string;
            yield return new Game
            {
                Id = "gog:" + id,
                Name = name,
                Source = GameSource.Gog,
                InstallDir = path,
                ExePath = File.Exists(exe) ? exe : ExePicker.Pick(path, name),
            };
        }
    }
}
