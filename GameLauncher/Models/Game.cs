using System.Text.Json.Serialization;

namespace GameLauncher.Models;

public enum GameSource { Steam, Epic, Gog, Folder, File }

public sealed class Game
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public GameSource Source { get; set; }
    public string InstallDir { get; set; } = "";
    public string? ExePath { get; set; }
    /// <summary>Ссылка запуска через лаунчер (steam://, com.epicgames.launcher://).</summary>
    public string? LaunchUri { get; set; }
    public string? SteamAppId { get; set; }

    // Ручные правки пользователя: повторный поиск их не затирает.
    public string? CustomName { get; set; }
    public string? ExeOverride { get; set; }
    public string? CoverPath { get; set; }
    public bool Hidden { get; set; }
    public bool Favorite { get; set; }

    public DateTime AddedAt { get; set; }
    public DateTime? LastPlayed { get; set; }

    [JsonIgnore]
    public string DisplayName => string.IsNullOrWhiteSpace(CustomName) ? Name : CustomName;
}
