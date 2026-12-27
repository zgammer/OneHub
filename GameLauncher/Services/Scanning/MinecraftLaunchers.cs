using System.Diagnostics;
using GameLauncher.Models;

namespace GameLauncher.Services.Scanning;

/// <summary>
/// Ищет установленные лаунчеры Minecraft: по ярлыкам меню «Пуск» и рабочего стола,
/// а официальный из Microsoft Store — по папке его данных.
/// </summary>
public static class MinecraftLaunchers
{
    private const string StorePackage = "Microsoft.4297127D64EC6_8wekyb3d8bbwe";

    // Без пробелов и в нижнем регистре.
    private static readonly string[] Known =
    {
        "minecraftlauncher", "prismlauncher", "polymc", "multimc", "tlauncher", "legacylauncher",
        "curseforge", "modrinth", "lunarclient", "badlion", "atlauncher", "gdlauncher", "hmcl",
        "sklauncher", "xmcl", "technic", "pineconemc", "freesm",
    };

    /// <summary>Подходит ли ярлык: по его названию или по имени программы, на которую он ведёт.</summary>
    public static bool IsLauncher(string shortcutName, string target)
    {
        var names = new[] { shortcutName, Path.GetFileNameWithoutExtension(target) }
            .Select(n => n.Replace(" ", "").ToLowerInvariant()).ToList();
        if (names.Any(n => n.Contains("unins"))) return false;
        return names.Any(n => n == "minecraft" || Known.Any(n.Contains));
    }

    /// <summary>
    /// Если у ярлыка есть параметры (например, java с путём к .jar), запускать нужно сам ярлык.
    /// </summary>
    public static Game FromShortcut(string shortcut, string target, string arguments)
    {
        var game = FolderScanner.FromFile(arguments.Length == 0 ? target : shortcut);
        game.Name = Path.GetFileNameWithoutExtension(shortcut);
        return game;
    }

    public static List<Game> Find()
    {
        var found = new List<Game>();

        var data = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages", StorePackage);
        if (Directory.Exists(data))
            found.Add(new Game
            {
                Id = "file:" + StorePackage.ToLowerInvariant(),
                Name = "Minecraft Launcher",
                Source = GameSource.File,
                InstallDir = data,
                LaunchUri = $@"shell:AppsFolder\{StorePackage}!Minecraft",
            });

        try
        {
            found.AddRange(FromShortcuts());
        }
        catch (Exception e)
        {
            // Без службы ярлыков останется хотя бы лаунчер из Store.
            Trace.WriteLine($"Ярлыки не прочитаны: {e.Message}");
        }

        return found.DistinctBy(g => g.Id).ToList();
    }

    private static IEnumerable<Game> FromShortcuts()
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", throwOnError: true)!)!;
        var options = new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = true };
        var roots = new[]
        {
            Environment.SpecialFolder.StartMenu, Environment.SpecialFolder.CommonStartMenu,
            Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory,
        };

        foreach (var root in roots.Select(Environment.GetFolderPath).Where(Directory.Exists))
        foreach (var file in Directory.EnumerateFiles(root, "*.lnk", options))
        {
            var link = shell.CreateShortcut(file);
            string target = link.TargetPath;
            string arguments = link.Arguments;
            if (File.Exists(target) && IsLauncher(Path.GetFileNameWithoutExtension(file), target))
                yield return FromShortcut(file, target, arguments);
        }
    }
}
