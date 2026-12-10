using System.Text.Json;
using System.Text.RegularExpressions;

namespace GameLauncher.Services;

/// <summary>Подбор игры по названию в результатах поиска.</summary>
public static class CoverSearch
{
    /// <summary>«DeathStranding» → «Death Stranding».</summary>
    public static string SpaceWords(string name) =>
        Regex.Replace(name, @"(?<=\p{Ll})(?=\p{Lu}|\d)", " ");

    /// <summary>
    /// Только игры с тем же названием или с его продолжением («… Director's Cut»), точные — первыми.
    /// Лучше без обложки, чем с чужой.
    /// </summary>
    public static IEnumerable<long> MatchingApps(JsonElement searchResult, string name)
    {
        var wanted = Normalize(name);
        if (wanted.Length < 3 || !searchResult.TryGetProperty("items", out var items)) return Array.Empty<long>();

        return items.EnumerateArray()
            .Select(i => (Id: i.GetProperty("id").GetInt64(), Name: Normalize(i.GetProperty("name").GetString() ?? "")))
            .Where(i => i.Name == wanted || (wanted.Length >= 6 && i.Name.StartsWith(wanted)))
            .OrderBy(i => i.Name == wanted ? 0 : 1)
            .Select(i => i.Id)
            .ToList();
    }

    private static string Normalize(string value) =>
        new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
}
