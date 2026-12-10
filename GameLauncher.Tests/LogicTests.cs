using GameLauncher.Models;
using GameLauncher.Services;
using GameLauncher.Services.Input;
using GameLauncher.ViewModels;

namespace GameLauncher.Tests;

public class LogicTests
{
    private static TimeSpan Ms(int value) => TimeSpan.FromMilliseconds(value);

    [Fact]
    public void Outside_a_game_a_press_fires_once_immediately()
    {
        var detector = new PressDetector(Ms(1000));

        Assert.True(detector.Update(true, Ms(0), () => false));
        Assert.False(detector.Update(true, Ms(2000), () => false));
        Assert.False(detector.Update(false, Ms(2100), () => false));
        Assert.True(detector.Update(true, Ms(2200), () => false));
    }

    [Fact]
    public void In_a_game_a_short_press_is_ignored()
    {
        var detector = new PressDetector(Ms(1000));

        Assert.False(detector.Update(true, Ms(0), () => true));
        Assert.False(detector.Update(true, Ms(500), () => true));
        Assert.False(detector.Update(false, Ms(600), () => true));
        Assert.False(detector.Update(false, Ms(2000), () => true));
    }

    [Fact]
    public void In_a_game_holding_fires_once()
    {
        var detector = new PressDetector(Ms(1000));

        Assert.False(detector.Update(true, Ms(0), () => true));
        Assert.True(detector.Update(true, Ms(1000), () => true));
        Assert.False(detector.Update(true, Ms(3000), () => true));
    }

    [Fact]
    public void Query_hides_hidden_games_and_filters_by_search_and_source()
    {
        var games = new[]
        {
            new Game { Id = "1", Name = "Portal", Source = GameSource.Steam },
            new Game { Id = "2", Name = "Hades", Source = GameSource.Epic },
            new Game { Id = "3", Name = "Portal 2", Source = GameSource.Steam, Hidden = true },
        };
        var settings = new Settings();

        Assert.Equal(new[] { "2", "1" }, LibraryQuery.Apply(games, settings, "").Select(g => g.Id));
        Assert.Equal(new[] { "1" }, LibraryQuery.Apply(games, settings, "port").Select(g => g.Id));

        settings.Sources.Add(GameSource.Epic);
        Assert.Equal(new[] { "2" }, LibraryQuery.Apply(games, settings, "").Select(g => g.Id));
        Assert.Equal(1, LibraryQuery.ActiveFilterCount(settings));
    }

    [Fact]
    public void Epic_filter_includes_games_added_from_own_folder()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(dir, ".egstore"));
            var games = new[]
            {
                new Game { Id = "epic", Name = "A", Source = GameSource.Folder, InstallDir = dir },
                new Game { Id = "other", Name = "B", Source = GameSource.Folder },
            };
            var settings = new Settings();
            settings.Sources.Add(GameSource.Epic);

            Assert.Equal(new[] { "epic" }, LibraryQuery.Apply(games, settings, "").Select(g => g.Id));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Wide_screen_shows_six_large_or_eight_medium_posters_in_a_row()
    {
        Assert.Equal(6, GridLayout.Columns(1880, GridSize.Large));
        Assert.Equal(6, GridLayout.Columns(1220, GridSize.Large));
        Assert.Equal(8, GridLayout.Columns(1880, GridSize.Medium));
        Assert.Equal(8, GridLayout.Columns(1220, GridSize.Medium));
    }

    [Fact]
    public void Posters_have_three_to_four_ratio()
    {
        var (width, height) = GridLayout.CellSize(1600, GridSize.Large);
        var poster = (width - 2 * GridLayout.CellPadding) / (height - 2 * GridLayout.CellPadding);

        Assert.Equal(0.75, poster, 3);
    }
}
