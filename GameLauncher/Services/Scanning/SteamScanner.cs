using GameLauncher.Models;
using Microsoft.Win32;

namespace GameLauncher.Services.Scanning;

public static class SteamScanner
{
    /// <summary>Служебные пакеты Steam, а не игры.</summary>
    private static readonly HashSet<string> NotGames = new() { "228980" };

    public static IEnumerable<Game> Scan()
    {
        var steam = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")?.GetValue("SteamPath") as string;
        if (string.IsNullOrEmpty(steam)) yield break;
        steam = Path.GetFullPath(steam);

        var libraries = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { steam };
        var foldersFile = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        if (File.Exists(foldersFile))
            foreach (var path in ParseLibraryFolders(File.ReadAllText(foldersFile)))
                libraries.Add(Path.GetFullPath(path));

        foreach (var library in libraries)
        {
            var apps = Path.Combine(library, "steamapps");
            if (!Directory.Exists(apps)) continue;
            foreach (var manifest in Directory.GetFiles(apps, "appmanifest_*.acf"))
            {
                var game = ParseManifest(File.ReadAllText(manifest), apps);
                if (game is null || !Directory.Exists(game.InstallDir)) continue;
                game.ExePath = ExePicker.Pick(game.InstallDir, game.Name);
                yield return game;
            }
        }
    }

    public static IEnumerable<string> ParseLibraryFolders(string text)
    {
        var root = VdfParser.Parse(text).Child("libraryfolders");
        if (root is null) yield break;
        foreach (var child in root.Children.Values)
            if (child.Value("path") is { Length: > 0 } path)
                yield return path;
    }

    public static Game? ParseManifest(string text, string steamAppsDir)
    {
        var state = VdfParser.Parse(text).Child("AppState");
        var id = state?.Value("appid");
        var name = state?.Value("name");
        var dir = state?.Value("installdir");
        if (id is null || name is null || dir is null || NotGames.Contains(id)) return null;

        return new Game
        {
            Id = "steam:" + id,
            Name = name,
            Source = GameSource.Steam,
            SteamAppId = id,
            InstallDir = Path.Combine(steamAppsDir, "common", dir),
            LaunchUri = "steam://rungameid/" + id,
        };
    }
}
