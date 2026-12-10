namespace GameLauncher.Services.Scanning;

/// <summary>Выбирает главный .exe в папке игры.</summary>
public static class ExePicker
{
    private static readonly string[] ExcludedNames =
    {
        "unins", "setup", "install", "redist", "dxsetup", "dxwebsetup", "crashhandler", "crashreport",
        "crashpad", "dotnetfx", "oalinst", "easyanticheat", "battleye", "beservice", "touchup",
        "cleanup", "updater", "prereq", "vconsole",
    };

    private static readonly HashSet<string> ExcludedDirs = new(StringComparer.OrdinalIgnoreCase)
    {
        "_CommonRedist", "Redist", "Redistributables", "DirectX", "DotNet", "VCRedist",
        "__Installer", "Installers", "EasyAntiCheat", "BattlEye",
    };

    private const int MaxDepth = 4;

    public static bool IsExcluded(string exePath)
    {
        var name = Path.GetFileNameWithoutExtension(exePath).ToLowerInvariant();
        return ExcludedNames.Any(name.Contains);
    }

    public static string? Pick(string directory, string gameName) =>
        Candidates(directory, 0)
            .OrderByDescending(c => Score(c.File, c.Depth, gameName))
            .ThenBy(c => c.File.FullName, StringComparer.OrdinalIgnoreCase)
            .Select(c => c.File.FullName)
            .FirstOrDefault();

    private static IEnumerable<(FileInfo File, int Depth)> Candidates(string directory, int depth)
    {
        FileInfo[] files;
        DirectoryInfo[] dirs;
        try
        {
            var info = new DirectoryInfo(directory);
            files = info.GetFiles("*.exe");
            dirs = info.GetDirectories();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            yield break;
        }

        foreach (var file in files)
            if (!IsExcluded(file.FullName))
                yield return (file, depth);

        if (depth >= MaxDepth) yield break;

        foreach (var dir in dirs)
        {
            if (ExcludedDirs.Contains(dir.Name) || dir.Attributes.HasFlag(FileAttributes.ReparsePoint))
                continue;
            foreach (var found in Candidates(dir.FullName, depth + 1))
                yield return found;
        }
    }

    private static double Score(FileInfo file, int depth, string gameName)
    {
        var name = Normalize(Path.GetFileNameWithoutExtension(file.Name));
        var game = Normalize(gameName);
        double score = 0;

        if (name.Length > 0 && name == game) score += 100;
        else if (name.Length >= 3 && game.Length >= 3 && (name.Contains(game) || game.Contains(name))) score += 60;

        if (name.Contains("shipping")) score += 30;
        if (name.Contains("launcher")) score -= 20;
        score -= depth * 8;
        score += Math.Min(file.Length / (1024.0 * 1024.0), 200) / 5;
        return score;
    }

    private static string Normalize(string value) =>
        new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
}
