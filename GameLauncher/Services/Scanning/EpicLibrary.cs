using System.Diagnostics;
using System.Text.Json;

namespace GameLauncher.Services.Scanning;

/// <summary>Игра, установленная через новый Epic Games Launcher.</summary>
public sealed record EpicInstall(
    string Dir, string Namespace, string ItemId, string ArtifactId, string LaunchExecutable)
{
    /// <summary>
    /// Запуск через Epic: только так игра получает язык, учётную запись и облачные сохранения.
    /// </summary>
    public string LaunchUri =>
        "com.epicgames.launcher://apps/" +
        $"{Uri.EscapeDataString(Namespace)}%3A{Uri.EscapeDataString(ItemId)}%3A{Uri.EscapeDataString(ArtifactId)}" +
        "?action=launch&silent=true";
}

public sealed record EpicCatalogEntry(string? Title, string? CoverUrl);

/// <summary>Читает данные нового Epic Games Launcher: список установленных игр и их каталог.</summary>
public static class EpicLibrary
{
    private static string Root => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "com.epicgames.eglv2");

    public static List<EpicInstall> Installed()
    {
        var file = Path.Combine(Root, "installations.jsonl");
        try
        {
            return File.Exists(file) ? ParseInstallations(ReadShared(file).Split('\n')) : new();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Trace.WriteLine("Список игр Epic не прочитан: " + e.Message);
            return new();
        }
    }

    public static EpicInstall? Find(string installDir)
    {
        if (string.IsNullOrEmpty(installDir)) return null;
        var wanted = Normalize(installDir);
        return Installed().FirstOrDefault(i => Normalize(i.Dir).Equals(wanted, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Файл — это журнал: каждая строка дополняет предыдущие, последняя запись об установке главная.
    /// </summary>
    public static List<EpicInstall> ParseInstallations(IEnumerable<string> lines)
    {
        var byId = new Dictionary<string, EpicInstall>();
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            try
            {
                using var doc = JsonDocument.Parse(line);
                var entry = doc.RootElement;
                var id = Text(entry, "installationId");
                if (id is null) continue;

                if (entry.TryGetProperty("deleted", out var deleted) && deleted.ValueKind == JsonValueKind.True)
                {
                    byId.Remove(id);
                    continue;
                }

                var dir = Text(entry, "dir");
                var ns = Text(entry, "namespace");
                var item = Text(entry, "itemId");
                var artifact = Text(entry, "artifactId");
                if (dir is null || ns is null || item is null || artifact is null) continue;
                byId[id] = new EpicInstall(dir, ns, item, artifact, Text(entry, "launchExecutable") ?? "");
            }
            catch (JsonException)
            {
                // Недописанная строка не должна ломать весь список.
            }
        }
        return byId.Values.ToList();
    }

    public static EpicCatalogEntry? Catalog(string itemId)
    {
        var file = Path.Combine(Root, "cache", "prod", "catalog-cache.json");
        try
        {
            return File.Exists(file) ? ParseCatalog(ReadShared(file), itemId) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            Trace.WriteLine("Каталог Epic не прочитан: " + e.Message);
            return null;
        }
    }

    /// <summary>Постер игры, установленной через старый Epic Games Launcher.</summary>
    public static string? OldLauncherCoverUrl(string installDir)
    {
        if (string.IsNullOrEmpty(installDir)) return null;
        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Epic", "EpicGamesLauncher", "Data");
        var manifests = Path.Combine(data, "Manifests");
        var catalog = Path.Combine(data, "Catalog", "catcache.bin");
        var wanted = Normalize(installDir);
        try
        {
            if (!Directory.Exists(manifests) || !File.Exists(catalog)) return null;
            foreach (var file in Directory.GetFiles(manifests, "*.item"))
            {
                using var doc = JsonDocument.Parse(ReadShared(file));
                if (Text(doc.RootElement, "InstallLocation") is { } location &&
                    Normalize(location).Equals(wanted, StringComparison.OrdinalIgnoreCase) &&
                    Text(doc.RootElement, "CatalogItemId") is { } itemId)
                    return ParseOldCatalog(ReadShared(catalog), itemId)?.CoverUrl;
            }
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or FormatException)
        {
            Trace.WriteLine("Каталог Epic не прочитан: " + e.Message);
            return null;
        }
    }

    /// <summary>catcache.bin — это JSON-массив игр, закодированный в Base64.</summary>
    public static EpicCatalogEntry? ParseOldCatalog(string base64, string itemId)
    {
        using var doc = JsonDocument.Parse(Convert.FromBase64String(base64.Trim()));
        foreach (var item in doc.RootElement.EnumerateArray())
            if (Text(item, "id") == itemId)
                return Entry(item);
        return null;
    }

    public static EpicCatalogEntry? ParseCatalog(string json, string itemId)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("items", out var items) ||
            !items.TryGetProperty(itemId, out var wrapper) ||
            !wrapper.TryGetProperty("item", out var item))
            return null;

        return Entry(item);
    }

    private static EpicCatalogEntry Entry(JsonElement item)
    {
        string? cover = null;
        if (item.TryGetProperty("keyImages", out var images) && images.ValueKind == JsonValueKind.Array)
            foreach (var image in images.EnumerateArray())
                if (Text(image, "type") == "DieselGameBoxTall") // вертикальный постер
                    cover = Text(image, "url");

        return new EpicCatalogEntry(Text(item, "title"), cover);
    }

    private static string? Text(JsonElement element, string key) =>
        element.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static string Normalize(string dir) =>
        Path.TrimEndingDirectorySeparator(dir.Replace('/', '\\'));

    /// <summary>Epic может писать в файл прямо сейчас.</summary>
    private static string ReadShared(string file)
    {
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
