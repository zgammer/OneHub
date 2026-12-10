using GameLauncher.Models;

namespace GameLauncher.Services;

public static class LibraryQuery
{
    public static IEnumerable<Game> Apply(IEnumerable<Game> games, Settings settings, string search)
    {
        var result = games.Where(g =>
            (settings.ShowHidden || !g.Hidden) &&
            (!settings.FavoritesOnly || g.Favorite) &&
            (settings.Sources.Count == 0 || FromAny(g, settings.Sources)) &&
            (string.IsNullOrWhiteSpace(search) ||
             g.DisplayName.Contains(search.Trim(), StringComparison.CurrentCultureIgnoreCase)));

        return settings.Sort switch
        {
            SortMode.RecentlyPlayed => result.OrderByDescending(g => g.LastPlayed ?? DateTime.MinValue)
                                             .ThenBy(g => g.DisplayName),
            SortMode.RecentlyAdded => result.OrderByDescending(g => g.AddedAt).ThenBy(g => g.DisplayName),
            _ => result.OrderBy(g => g.DisplayName, StringComparer.CurrentCultureIgnoreCase),
        };
    }

    /// <summary>
    /// Игра из своей папки тоже относится к магазину, если на обложке есть его значок.
    /// </summary>
    private static bool FromAny(Game game, ICollection<GameSource> sources)
    {
        if (sources.Contains(game.Source)) return true;
        return StoreBadge.Detect(game.InstallDir) switch
        {
            StoreKind.Steam => sources.Contains(GameSource.Steam),
            StoreKind.Epic => sources.Contains(GameSource.Epic),
            _ => false,
        };
    }

    public static int ActiveFilterCount(Settings s) =>
        s.Sources.Count + (s.FavoritesOnly ? 1 : 0) + (s.ShowHidden ? 1 : 0);
}
