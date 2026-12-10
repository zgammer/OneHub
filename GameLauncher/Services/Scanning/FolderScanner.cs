using GameLauncher.Models;

namespace GameLauncher.Services.Scanning;

/// <summary>
/// Если в самой папке лежит запускаемый файл, это одна игра.
/// Иначе каждая подпапка считается отдельной игрой.
/// </summary>
public static class FolderScanner
{
    public static IEnumerable<Game> Scan(string folder)
    {
        if (!Directory.Exists(folder)) yield break;

        string[] ownExes, subDirs;
        try
        {
            ownExes = Directory.GetFiles(folder, "*.exe");
            subDirs = Directory.GetDirectories(folder);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            yield break;
        }

        var isSingleGame = ownExes.Any(f => !ExePicker.IsExcluded(f));
        foreach (var dir in isSingleGame ? new[] { folder } : subDirs)
        {
            var trimmed = Path.TrimEndingDirectorySeparator(dir);
            var name = Path.GetFileName(trimmed);
            if (string.IsNullOrEmpty(name)) name = trimmed;

            var exe = ExePicker.Pick(dir, name);
            if (exe is null) continue;
            yield return new Game
            {
                Id = "folder:" + trimmed.ToLowerInvariant(),
                Name = name,
                Source = GameSource.Folder,
                InstallDir = trimmed,
                ExePath = exe,
            };
        }
    }

    public static Game FromFile(string exePath) => new()
    {
        Id = "file:" + exePath.ToLowerInvariant(),
        Name = Path.GetFileNameWithoutExtension(exePath),
        Source = GameSource.File,
        InstallDir = Path.GetDirectoryName(exePath) ?? "",
        ExePath = exePath,
    };
}
