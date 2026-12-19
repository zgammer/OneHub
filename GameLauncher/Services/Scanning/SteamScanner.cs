using GameLauncher.Models;
using Microsoft.Win32;

namespace GameLauncher.Services.Scanning;

public static class SteamScanner
{
    /// <summary>Служебные пакеты Steam, а не игры.</summary>
    private static readonly HashSet<string> NotGames = new()
    {
        "228980",  // Steamworks Common Redistributables
        "1905180", // OBS Studio
        "431960",  // Wallpaper Engine
        "250820",  // SteamVR
        "431730",  // Aseprite
        "629520",  // Soundpad
        "2006", "243730", // Source SDK Base
    };

    /// <summary>Части названий программ и инструментов Steam, которые не игры.</summary>
    private static readonly string[] NotGameNames =
    {
        "Proton", "Steam Linux Runtime", "Steamworks", "SteamVR", "Source SDK", "OBS Studio",
        "Wallpaper Engine", "Dedicated Server", "Soundpad", "Voicemod", "Aseprite", "Blender",
        "Krita", "GIMP", "Live2D", "VTube Studio", "Spacewar",
    };

    public static bool IsGame(string appId, string name) =>
        !NotGames.Contains(appId)
        && !NotGameNames.Any(n => name.Contains(n, StringComparison.OrdinalIgnoreCase));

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

        var candidates = new List<Game>();
        foreach (var library in libraries)
        {
            var apps = Path.Combine(library, "steamapps");
            if (!Directory.Exists(apps)) continue;
            foreach (var manifest in Directory.GetFiles(apps, "appmanifest_*.acf"))
            {
                var game = ParseManifest(File.ReadAllText(manifest), apps);
                if (game is not null && Directory.Exists(game.InstallDir)) candidates.Add(game);
            }
        }

        // Steam сам знает, что игра, а что программа. Если файл не прочитался, остаётся список названий.
        var wanted = candidates.Select(g => g.SteamAppId!).ToHashSet();
        var cache = Path.Combine(steam, "appcache");
        var types = SteamAppInfo.ReadTypes(Path.Combine(cache, "appinfo.vdf"), wanted)
            ?? SteamAppInfoShards.ReadTypes(Path.Combine(cache, "appinfo"), wanted);

        var rejected = new HashSet<string>();
        foreach (var game in candidates)
        {
            if (types is not null && types.TryGetValue(game.SteamAppId!, out var type) && !IsGameType(type))
            {
                rejected.Add(game.Id);
                continue;
            }
            game.ExePath = ExePicker.Pick(game.InstallDir, game.Name);
            yield return game;
        }
        LastRejected = rejected;
    }

    /// <summary>Id установленных приложений Steam, которые не игры (по последнему поиску).</summary>
    public static IReadOnlySet<string> LastRejected { get; private set; } = new HashSet<string>();

    public static bool IsGameType(string type) =>
        type.Equals("game", StringComparison.OrdinalIgnoreCase) ||
        type.Equals("demo", StringComparison.OrdinalIgnoreCase);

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
        if (id is null || name is null || dir is null || !IsGame(id, name)) return null;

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
