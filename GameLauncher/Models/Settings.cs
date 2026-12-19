namespace GameLauncher.Models;

public enum GridSize { Large, Medium, Small }

public enum SortMode { Name, RecentlyPlayed, RecentlyAdded }

public sealed class Settings
{
    public List<string> Folders { get; set; } = new();
    public string SteamGridDbKey { get; set; } = "";
    public bool FirstRunDone { get; set; }
    public GridSize Grid { get; set; } = GridSize.Medium;
    public SortMode Sort { get; set; } = SortMode.Name;
    /// <summary>Пустой набор означает «все источники».</summary>
    public HashSet<GameSource> Sources { get; set; } = new();
    public bool FavoritesOnly { get; set; }
    public bool ShowHidden { get; set; }
    /// <summary>Игры, удалённые из библиотеки вручную: автопоиск их не возвращает.</summary>
    public HashSet<string> RemovedIds { get; set; } = new();
}
