using System.Text.Json;
using System.Text.Json.Serialization;
using GameLauncher.Models;

namespace GameLauncher.Services;

public sealed class LibraryData
{
    public List<Game> Games { get; set; } = new();
    public Settings Settings { get; set; } = new();
}

/// <summary>Библиотека и настройки в одном JSON-файле.</summary>
public sealed class LibraryStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _file;

    public string DataDir { get; }
    public LibraryData Data { get; private set; } = new();
    public List<Game> Games => Data.Games;
    public Settings Settings => Data.Settings;

    public LibraryStore(string? dataDir = null)
    {
        DataDir = dataDir ?? DefaultDataDir();
        _file = Path.Combine(DataDir, "library.json");
    }

    private static string LocalAppData =>
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    /// <summary>Прежнее название программы: данные оттуда переезжают в новую папку.</summary>
    private static string OldDataDir => Path.Combine(LocalAppData, "GameLauncher");

    private static string DefaultDataDir()
    {
        var current = Path.Combine(LocalAppData, "OneHub");
        if (Directory.Exists(current) || !Directory.Exists(OldDataDir)) return current;
        try
        {
            Directory.Move(OldDataDir, current);
            return current;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return OldDataDir; // папка занята — перенесём при следующем запуске
        }
    }

    public void Load()
    {
        if (!File.Exists(_file)) return;
        try
        {
            Data = JsonSerializer.Deserialize<LibraryData>(File.ReadAllText(_file), Options) ?? new();
            MoveCoverPaths();
        }
        catch (JsonException)
        {
            // Повреждённый файл откладываем в сторону, а не перезаписываем молча.
            File.Copy(_file, _file + ".broken", overwrite: true);
            Data = new();
        }
    }

    /// <summary>Пути к обложкам записаны полностью, после переезда папки их надо поправить.</summary>
    private void MoveCoverPaths()
    {
        if (DataDir == OldDataDir) return;
        var prefix = OldDataDir + Path.DirectorySeparatorChar;
        foreach (var game in Games)
            if (game.CoverPath?.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) == true)
                game.CoverPath = Path.Combine(DataDir, game.CoverPath[prefix.Length..]);
    }

    public void Save()
    {
        Directory.CreateDirectory(DataDir);
        var temp = _file + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(Data, Options));
        File.Move(temp, _file, overwrite: true);
    }
}
