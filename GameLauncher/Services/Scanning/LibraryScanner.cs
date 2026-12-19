using System.Diagnostics;
using GameLauncher.Models;

namespace GameLauncher.Services.Scanning;

public static class LibraryScanner
{
    /// <summary>Долгая операция: вызывать из фонового потока.</summary>
    public static List<Game> ScanAll(IEnumerable<string> folders)
    {
        var found = new List<Game>();
        Collect(found, SteamScanner.Scan);
        Collect(found, EpicScanner.Scan);
        Collect(found, GogScanner.Scan);

        var known = new HashSet<string>(
            found.Select(g => Path.TrimEndingDirectorySeparator(g.InstallDir)), StringComparer.OrdinalIgnoreCase);
        foreach (var folder in folders)
            Collect(found, () => FolderScanner.Scan(folder).Where(g => !known.Contains(g.InstallDir)));

        return found.DistinctBy(g => g.Id).ToList();
    }

    private static void Collect(List<Game> target, Func<IEnumerable<Game>> scan)
    {
        try
        {
            target.AddRange(scan());
        }
        catch (Exception e)
        {
            // Сбой одного источника не должен отменять поиск по остальным.
            Trace.WriteLine($"Ошибка поиска: {e.Message}");
        }
    }

    /// <summary>Добавляет найденное в библиотеку, сохраняя ручные правки. Возвращает число новых игр.</summary>
    public static int Merge(List<Game> library, IEnumerable<Game> found, DateTime now)
    {
        var byId = library.ToDictionary(g => g.Id);
        var foundIds = new HashSet<string>();
        var added = 0;

        foreach (var game in found)
        {
            foundIds.Add(game.Id);
            if (!byId.TryGetValue(game.Id, out var old))
            {
                // Та же папка могла раньше считаться «своей игрой», а теперь опознана как игра магазина:
                // обновляем запись, а не создаём вторую.
                old = library.FirstOrDefault(g => g.Source != GameSource.File && game.Source != GameSource.File &&
                    !foundIds.Contains(g.Id) && SameDir(g.InstallDir, game.InstallDir));
                if (old is not null)
                {
                    byId.Remove(old.Id);
                    old.Id = game.Id;
                    old.Source = game.Source;
                    byId[old.Id] = old;
                }
            }

            if (old is not null)
            {
                old.Name = game.Name;
                old.InstallDir = game.InstallDir;
                old.ExePath = game.ExePath;
                old.LaunchUri = game.LaunchUri;
                old.SteamAppId = game.SteamAppId;
            }
            else
            {
                game.AddedAt = now;
                library.Add(game);
                byId[game.Id] = game;
                added++;
            }
        }

        // Убираем только то, что действительно исчезло с диска.
        library.RemoveAll(g => !foundIds.Contains(g.Id) && (!Exists(g) || IsSteamTool(g)));
        return added;
    }

    /// <summary>Программа Steam (OBS и т.п.), попавшая в библиотеку до появления фильтра.</summary>
    private static bool IsSteamTool(Game g) =>
        g.Source == GameSource.Steam &&
        (SteamScanner.LastRejected.Contains(g.Id) ||
         (g.SteamAppId is { } id && !SteamScanner.IsGame(id, g.Name)));

    private static bool SameDir(string a, string b) => a.Length > 0 &&
        Path.TrimEndingDirectorySeparator(a).Equals(Path.TrimEndingDirectorySeparator(b),
            StringComparison.OrdinalIgnoreCase);

    private static bool Exists(Game g)
    {
        // У лаунчера из Microsoft Store нет .exe: проверяем папку его данных.
        var file = g.Source == GameSource.File ? g.ExeOverride ?? g.ExePath : null;
        var path = file ?? g.InstallDir;
        // Диск не подключён (внешний или ещё не готов после включения ПК) — игру не удаляем.
        var drive = Path.GetPathRoot(path);
        if (!string.IsNullOrEmpty(drive) && !Directory.Exists(drive)) return true;
        return file is not null ? File.Exists(path) : Directory.Exists(path);
    }
}
