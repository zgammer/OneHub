using System.Text.Json;
using GameLauncher.Models;

namespace GameLauncher.Services.Scanning;

public static class EpicScanner
{
    public static IEnumerable<Game> Scan() => ScanNewLauncher().Concat(ScanOldLauncher());

    private static IEnumerable<Game> ScanNewLauncher()
    {
        foreach (var install in EpicLibrary.Installed())
        {
            var dir = Path.GetFullPath(install.Dir);
            if (!Directory.Exists(dir)) continue;
            var title = EpicLibrary.Catalog(install.ItemId)?.Title
                        ?? Path.GetFileName(Path.TrimEndingDirectorySeparator(dir));
            yield return new Game
            {
                Id = "epic:" + install.ArtifactId,
                Name = title,
                Source = GameSource.Epic,
                InstallDir = dir,
                ExePath = install.LaunchExecutable.Length == 0
                    ? ExePicker.Pick(dir, title)
                    : Path.GetFullPath(Path.Combine(dir, install.LaunchExecutable)),
                LaunchUri = install.LaunchUri,
            };
        }
    }

    private static IEnumerable<Game> ScanOldLauncher()
    {
        var manifests = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Epic", "EpicGamesLauncher", "Data", "Manifests");
        if (!Directory.Exists(manifests)) yield break;

        foreach (var file in Directory.GetFiles(manifests, "*.item"))
        {
            var game = Parse(File.ReadAllText(file));
            if (game is not null && Directory.Exists(game.InstallDir))
                yield return game;
        }
    }

    public static Game? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            string? Text(string key) =>
                root.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

            var appName = Text("AppName");
            var name = Text("DisplayName");
            var location = Text("InstallLocation");
            if (string.IsNullOrEmpty(appName) || string.IsNullOrEmpty(name) || string.IsNullOrEmpty(location))
                return null;

            // Дополнения (DLC) имеют другой AppName у основной игры.
            var mainApp = Text("MainGameAppName");
            if (!string.IsNullOrEmpty(mainApp) && mainApp != appName) return null;

            var exe = Text("LaunchExecutable");
            return new Game
            {
                Id = "epic:" + appName,
                Name = name,
                Source = GameSource.Epic,
                InstallDir = location,
                ExePath = string.IsNullOrEmpty(exe) ? null : Path.Combine(location, exe),
                LaunchUri = $"com.epicgames.launcher://apps/{Uri.EscapeDataString(appName)}?action=launch&silent=true",
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
