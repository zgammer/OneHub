using GameLauncher.Models;
using GameLauncher.Services.Scanning;

namespace GameLauncher.Tests;

public class MinecraftTests
{
    [Fact]
    public void Launchers_are_recognized_by_shortcut_or_program_name()
    {
        Assert.True(MinecraftLaunchers.IsLauncher("PineconeMC", @"C:\P\elyprismlauncher.exe"));
        Assert.True(MinecraftLaunchers.IsLauncher("Minecraft Launcher", @"C:\M\MinecraftLauncher.exe"));
        Assert.True(MinecraftLaunchers.IsLauncher("Modrinth App", @"C:\M\Modrinth App.exe"));
        Assert.True(MinecraftLaunchers.IsLauncher("Freesm Launcher", @"C:\F\freesmlauncher.exe"));
        Assert.False(MinecraftLaunchers.IsLauncher("Uninstall TLauncher", @"C:\T\unins000.exe"));
        Assert.False(MinecraftLaunchers.IsLauncher("Epic Games Launcher", @"C:\E\EpicGamesLauncher.exe"));
    }

    [Fact]
    public void Shortcut_with_arguments_is_launched_itself()
    {
        var plain = MinecraftLaunchers.FromShortcut(@"C:\S\Prism.lnk", @"C:\P\prismlauncher.exe", "");
        var java = MinecraftLaunchers.FromShortcut(@"C:\S\HMCL.lnk", @"C:\J\javaw.exe", "-jar hmcl.jar");

        Assert.Equal(("Prism", @"C:\P\prismlauncher.exe"), (plain.Name, plain.ExePath));
        Assert.Equal(("HMCL", @"C:\S\HMCL.lnk"), (java.Name, java.ExePath));
    }

    [Fact]
    public void Store_launcher_stays_in_library_while_installed()
    {
        var game = new Game { Id = "file:store", Source = GameSource.File, InstallDir = Path.GetTempPath() };
        var library = new List<Game> { game };

        LibraryScanner.Merge(library, Array.Empty<Game>(), DateTime.Now);
        Assert.Single(library);

        game.InstallDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        LibraryScanner.Merge(library, Array.Empty<Game>(), DateTime.Now);
        Assert.Empty(library);
    }
}
