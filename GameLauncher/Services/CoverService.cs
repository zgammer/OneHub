using System.Diagnostics;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GameLauncher.Models;
using GameLauncher.Services.Scanning;
using Microsoft.Win32;

namespace GameLauncher.Services;

/// <summary>Скачивает постеры и хранит их на диске.</summary>
public sealed class CoverService(string dataDir)
{
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private readonly string _dir = Path.Combine(dataDir, "covers");

    /// <returns>true, если обложка появилась.</returns>
    public async Task<bool> FetchAsync(Game game, string steamGridDbKey)
    {
        if (File.Exists(game.CoverPath)) return false;
        try
        {
            byte[]? image = null;
            if (game.SteamAppId is { } appId)
                // Steam уже хранит обложки у себя на диске; интернет нужен, только если там пусто.
                image = LocalSteamCover(appId) is { } local
                    ? await File.ReadAllBytesAsync(local)
                    : await DownloadAsync(
                        $"https://cdn.cloudflare.steamstatic.com/steam/apps/{appId}/library_600x900.jpg");

            if (image is null && EpicLibrary.Find(game.InstallDir) is { } epic &&
                EpicLibrary.Catalog(epic.ItemId)?.CoverUrl is { } epicCover)
                image = await DownloadAsync(epicCover);

            if (image is null && game.Source == GameSource.Epic &&
                EpicLibrary.OldLauncherCoverUrl(game.InstallDir) is { } oldEpicCover)
                image = await DownloadAsync(oldEpicCover);

            if (image is null && !string.IsNullOrWhiteSpace(steamGridDbKey))
                image = await FromSteamGridDbAsync(game.DisplayName, steamGridDbKey.Trim());

            if (image is null && game.SteamAppId is null)
                image = await FromSteamStoreAsync(game);

            if (image is null) return false;
            game.CoverPath = await SaveAsync(game.Id, image, ".jpg");
            return true;
        }
        catch (Exception e)
        {
            // Обложка не обязательна: пишем причину в журнал и идём дальше.
            Log($"Обложка не загружена ({game.DisplayName}): {e.Message}");
            return false;
        }
    }

    private void Log(string message)
    {
        try
        {
            Directory.CreateDirectory(dataDir);
            File.AppendAllText(Path.Combine(dataDir, "errors.log"), $"{DateTime.Now:s} {message}\n");
        }
        catch (IOException e)
        {
            Trace.WriteLine(e.Message);
        }
    }

    private static string? LocalSteamCover(string appId)
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
        if (key?.GetValue("SteamPath") is not string steam) return null;
        var dir = Path.Combine(steam, "appcache", "librarycache", appId);
        if (!Directory.Exists(dir)) return null;
        // У новых игр вертикальный постер называется library_capsule.jpg.
        return new[] { "library_600x900.jpg", "library_capsule.jpg" }
            .SelectMany(name => Directory.EnumerateFiles(dir, name, SearchOption.AllDirectories))
            .FirstOrDefault();
    }

    public async Task SetCustomAsync(Game game, string imagePath) =>
        game.CoverPath = await SaveAsync(game.Id, await File.ReadAllBytesAsync(imagePath),
            Path.GetExtension(imagePath));

    private async Task<string> SaveAsync(string gameId, byte[] image, string extension)
    {
        Directory.CreateDirectory(_dir);
        // Имя зависит и от содержимого, чтобы WPF не показывал старую картинку из кэша.
        var id = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(gameId)))[..16];
        var content = Convert.ToHexString(SHA1.HashData(image))[..8];
        var path = Path.Combine(_dir, $"{id}-{content}{extension}");
        await File.WriteAllBytesAsync(path, image);
        return path;
    }

    private async Task<byte[]?> DownloadAsync(string url)
    {
        using var response = await _http.GetAsync(url);
        return response.IsSuccessStatusCode ? await response.Content.ReadAsByteArrayAsync() : null;
    }

    /// <summary>Поиск постера в магазине Steam по названию игры; ключ не нужен.</summary>
    private async Task<byte[]?> FromSteamStoreAsync(Game game)
    {
        // Название папки не всегда настоящее, поэтому пробуем и имя, записанное в самом .exe.
        var product = File.Exists(game.ExePath)
            ? FileVersionInfo.GetVersionInfo(game.ExePath).ProductName
            : null;

        foreach (var name in new[] { CoverSearch.SpaceWords(game.DisplayName), product })
        {
            if (string.IsNullOrWhiteSpace(name)) continue;
            var url = "https://store.steampowered.com/api/storesearch/?l=english&cc=US&term=" +
                      Uri.EscapeDataString(name);
            using var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode) continue;
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

            foreach (var appId in CoverSearch.MatchingApps(doc.RootElement, name))
                if (await DownloadAsync(
                        $"https://cdn.cloudflare.steamstatic.com/steam/apps/{appId}/library_600x900.jpg") is { } image)
                    return image;
        }
        return null;
    }

    private async Task<byte[]?> FromSteamGridDbAsync(string name, string key)
    {
        const string api = "https://www.steamgriddb.com/api/v2";
        using var search = await GetJsonAsync($"{api}/search/autocomplete/{Uri.EscapeDataString(name)}", key);
        var gameId = FirstItem(search)?.GetProperty("id").GetInt64();
        if (gameId is null) return null;

        using var grids = await GetJsonAsync($"{api}/grids/game/{gameId}?dimensions=600x900", key);
        var url = FirstItem(grids)?.GetProperty("url").GetString();
        return url is null ? null : await DownloadAsync(url);
    }

    private async Task<JsonDocument?> GetJsonAsync(string url, string key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        using var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return null;
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private static JsonElement? FirstItem(JsonDocument? doc) =>
        doc is not null && doc.RootElement.TryGetProperty("data", out var data) && data.GetArrayLength() > 0
            ? data[0]
            : null;
}
