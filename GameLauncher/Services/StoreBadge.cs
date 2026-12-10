namespace GameLauncher.Services;

public enum StoreKind { None, Steam, Epic }

/// <summary>Решает по папке игры, какой значок показать на обложке.</summary>
public static class StoreBadge
{
    public static StoreKind Detect(string installDir)
    {
        if (string.IsNullOrEmpty(installDir)) return StoreKind.None;

        // SteamLibrary — библиотека на другом диске, steamapps — папка внутри самого Steam.
        var folders = installDir.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (folders.Any(f => f.Equals("SteamLibrary", StringComparison.OrdinalIgnoreCase) ||
                             f.Equals("steamapps", StringComparison.OrdinalIgnoreCase)))
            return StoreKind.Steam;

        // Epic Games кладёт служебную папку .egstore в каждую свою игру.
        return Directory.Exists(Path.Combine(installDir, ".egstore")) ? StoreKind.Epic : StoreKind.None;
    }
}
