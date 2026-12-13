using System.Text.Json;
using GameLauncher.Models;
using GameLauncher.Services;
using GameLauncher.Services.Scanning;

namespace GameLauncher.Tests;

public class EpicTests
{
    private const string Install =
        """{"installationId":"A","dir":"E:\\games\\DeathStranding","namespace":"ns1","itemId":"item1","artifactId":"Boga","launchExecutable":"DeathStranding.exe"}""";

    [Fact]
    public void Installations_log_keeps_latest_entry_and_drops_deleted()
    {
        var lines = new[]
        {
            """{"version":1,"entries":2}""",
            Install,
            """{"installationId":"B","dir":"E:\\games\\Gone","namespace":"n","itemId":"i","artifactId":"a"}""",
            Install,
            """{"installationId":"B","deleted":true}""",
            "{ broken",
        };

        var install = Assert.Single(EpicLibrary.ParseInstallations(lines));
        Assert.Equal(@"E:\games\DeathStranding", install.Dir);
        Assert.Equal("com.epicgames.launcher://apps/ns1%3Aitem1%3ABoga?action=launch&silent=true",
            install.LaunchUri);
    }

    [Fact]
    public void Catalog_gives_title_and_vertical_poster()
    {
        const string json = """
            {"items":{"item1":{"item":{"title":"Death Stranding","keyImages":[
              {"type":"DieselGameBox","url":"https://x/wide.jpg"},
              {"type":"DieselGameBoxTall","url":"https://x/tall.jpg"}]}}}}
            """;

        Assert.Equal(new EpicCatalogEntry("Death Stranding", "https://x/tall.jpg"),
            EpicLibrary.ParseCatalog(json, "item1"));
        Assert.Null(EpicLibrary.ParseCatalog(json, "unknown"));
    }

    [Fact]
    public void Old_launcher_catalog_gives_vertical_poster()
    {
        var base64 = Convert.ToBase64String("""
            [{"id":"item1","title":"Fortnite","keyImages":[
              {"type":"DieselGameBoxTall","url":"https://x/tall.jpg"}]}]
            """u8);

        Assert.Equal(new EpicCatalogEntry("Fortnite", "https://x/tall.jpg"),
            EpicLibrary.ParseOldCatalog(base64, "item1"));
        Assert.Null(EpicLibrary.ParseOldCatalog(base64, "unknown"));
    }

    [Fact]
    public void Store_search_takes_only_matching_titles_exact_first()
    {
        using var doc = JsonDocument.Parse("""
            {"items":[{"id":1,"name":"Hogwarts Legacy: Dark Arts Pack"},
                      {"id":2,"name":"Hogwarts Legacy"},
                      {"id":3,"name":"Another Game"}]}
            """);

        Assert.Equal("Hogwarts Legacy", CoverSearch.SpaceWords("HogwartsLegacy"));
        Assert.Equal(new long[] { 2, 1 }, CoverSearch.MatchingApps(doc.RootElement, "Hogwarts Legacy"));
    }

    [Fact]
    public void Folder_entry_becomes_epic_game_without_duplicate()
    {
        var folder = new Game
        {
            Id = @"folder:e:\games\deathstranding", Name = "DeathStranding", Source = GameSource.Folder,
            InstallDir = @"E:\games\DeathStranding", Favorite = true,
        };
        var library = new List<Game> { folder };

        var added = LibraryScanner.Merge(library, new[]
        {
            new Game
            {
                Id = "epic:Boga", Name = "Death Stranding", Source = GameSource.Epic,
                InstallDir = @"E:\games\DeathStranding", LaunchUri = "com.epicgames.launcher://x",
            },
        }, DateTime.Now);

        var game = Assert.Single(library);
        Assert.Equal(0, added);
        Assert.Equal("epic:Boga", game.Id);
        Assert.Equal("Death Stranding", game.Name);
        Assert.True(game.Favorite);
    }
}
