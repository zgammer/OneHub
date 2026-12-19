using GameLauncher.Models;
using GameLauncher.Services;
using GameLauncher.Services.Scanning;

namespace GameLauncher.Tests;

public sealed class ScannerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("launcher-test-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Touch(string relative, int sizeKb = 1)
    {
        var path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[sizeKb * 1024]);
        return path;
    }

    [Fact]
    public void Steam_manifest_is_parsed()
    {
        const string text = """
            "AppState"
            {
                "appid"       "620"
                "name"        "Portal 2"
                "installdir"  "Portal 2"
            }
            """;

        var game = SteamScanner.ParseManifest(text, @"C:\Steam\steamapps");

        Assert.NotNull(game);
        Assert.Equal("steam:620", game.Id);
        Assert.Equal("Portal 2", game.Name);
        Assert.Equal(@"C:\Steam\steamapps\common\Portal 2", game.InstallDir);
        Assert.Equal("steam://rungameid/620", game.LaunchUri);
    }

    [Theory]
    [InlineData("1905180", "OBS Studio")]
    [InlineData("431960", "Wallpaper Engine")]
    [InlineData("1493710", "Proton Experimental")]
    [InlineData("1628350", "Steam Linux Runtime 3.0 (sniper)")]
    public void Steam_tools_are_not_games(string id, string name)
    {
        var text = $"\"AppState\" {{ \"appid\" \"{id}\" \"name\" \"{name}\" \"installdir\" \"x\" }}";

        Assert.Null(SteamScanner.ParseManifest(text, @"C:\Steam\steamapps"));
    }

    [Fact]
    public void Steam_library_folders_are_parsed_with_escaped_slashes()
    {
        const string text = """
            "libraryfolders"
            {
                "0" { "path" "C:\\Steam" }
                "1" { "path" "D:\\Games\\SteamLibrary" }
            }
            """;

        Assert.Equal(new[] { @"C:\Steam", @"D:\Games\SteamLibrary" }, SteamScanner.ParseLibraryFolders(text));
    }

    [Fact]
    public void Epic_manifest_is_parsed()
    {
        const string json = """
            {"AppName":"abc","DisplayName":"Hades","InstallLocation":"D:\\Epic\\Hades",
             "LaunchExecutable":"Hades.exe","MainGameAppName":"abc"}
            """;

        var game = EpicScanner.Parse(json);

        Assert.NotNull(game);
        Assert.Equal("Hades", game.Name);
        Assert.Equal(@"D:\Epic\Hades\Hades.exe", game.ExePath);
    }

    [Fact]
    public void Epic_addon_and_broken_file_are_skipped()
    {
        Assert.Null(EpicScanner.Parse(
            """{"AppName":"dlc","DisplayName":"DLC","InstallLocation":"D:\\x","MainGameAppName":"abc"}"""));
        Assert.Null(EpicScanner.Parse("{ not json"));
    }

    [Fact]
    public void Picker_prefers_game_exe_over_installers_and_helpers()
    {
        var expected = Touch(@"Witcher\bin\witcher.exe", 50);
        Touch(@"Witcher\unins000.exe", 900);
        Touch(@"Witcher\UnityCrashHandler64.exe", 900);
        Touch(@"Witcher\_CommonRedist\vc_redist.x64.exe", 900);
        Touch(@"Witcher\tool.exe", 5);

        Assert.Equal(expected, ExePicker.Pick(Path.Combine(_root, "Witcher"), "Witcher"));
    }

    [Fact]
    public void Each_subfolder_is_one_game()
    {
        Touch(@"Alpha\Alpha.exe");
        Touch(@"Beta\bin\Beta.exe");
        Touch(@"Empty\readme.txt");

        var names = FolderScanner.Scan(_root).Select(g => g.Name).Order().ToArray();

        Assert.Equal(new[] { "Alpha", "Beta" }, names);
    }

    [Fact]
    public void Folder_with_its_own_exe_is_a_single_game()
    {
        Touch(@"Solo\Solo.exe");
        Touch(@"Solo\tools\editor.exe");

        var game = Assert.Single(FolderScanner.Scan(Path.Combine(_root, "Solo")));
        Assert.Equal("Solo", game.Name);
    }

    [Theory]
    [InlineData(@"E:\SteamLibrary\steamapps\common\Hades")]
    [InlineData(@"c:\program files (x86)\steam\steamapps\common\Mewgenics")]
    public void Steam_folders_get_steam_badge(string dir) =>
        Assert.Equal(StoreKind.Steam, StoreBadge.Detect(dir));

    [Fact]
    public void Egstore_folder_gets_epic_badge_and_others_get_none()
    {
        Directory.CreateDirectory(Path.Combine(_root, "EpicGame", ".egstore"));
        Directory.CreateDirectory(Path.Combine(_root, "Other"));

        Assert.Equal(StoreKind.Epic, StoreBadge.Detect(Path.Combine(_root, "EpicGame")));
        Assert.Equal(StoreKind.None, StoreBadge.Detect(Path.Combine(_root, "Other")));
    }

    [Fact]
    public void Merge_keeps_games_on_a_disconnected_drive()
    {
        var letter = "ZYXWVUTSRQ".First(c => !Directory.Exists($@"{c}:\"));
        var library = new List<Game> { new() { Id = "x", Name = "X", InstallDir = $@"{letter}:\Games\X" } };

        LibraryScanner.Merge(library, Array.Empty<Game>(), DateTime.Now);

        Assert.Single(library);
    }

    [Fact]
    public void Merge_keeps_user_edits_and_removes_only_deleted_games()
    {
        var kept = new Game { Id = "a", Name = "Old", CustomName = "Мое", Favorite = true, InstallDir = _root };
        var gone = new Game { Id = "b", Name = "Gone", InstallDir = Path.Combine(_root, "missing") };
        var library = new List<Game> { kept, gone };

        var added = LibraryScanner.Merge(library,
            new[] { new Game { Id = "a", Name = "New", InstallDir = _root }, new Game { Id = "c", Name = "C" } },
            new DateTime(2026, 1, 1));

        Assert.Equal(1, added);
        Assert.Equal(new[] { "a", "c" }, library.Select(g => g.Id));
        Assert.Equal("New", kept.Name);
        Assert.Equal("Мое", kept.DisplayName);
        Assert.True(kept.Favorite);
    }
}
