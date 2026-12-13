using System.IO;
using GameLauncher.Services;
using Xunit;

namespace GameLauncher.Tests;

public class SteamGuideTests
{
    private const string Head = "\"UserLocalConfigStore\"\n{\n";
    private const string Tail = "\t\"Название\"\t\t\"Игры\"\n}\n";
    private const string Off = "\t\"Controller_CheckGuideButton\"\t\t\"0\"\n";
    private const string On = "\t\"Controller_CheckGuideButton\"\t\t\"1\"\n";

    [Fact]
    public void Changes_only_the_guide_line()
    {
        Assert.Equal(Head + Tail + Off, SteamGuideButton.Write(Head + Tail + On, "0"));
        Assert.Equal(Head + Off + Tail, SteamGuideButton.Write(Head + Tail, "0"));
        Assert.Equal("чужой файл", SteamGuideButton.Write("чужой файл", "0"));
    }

    [Fact]
    public void Turns_the_button_off_and_on_in_steam_files()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var file = Path.Combine(dir, "userdata", "1", "config", "localconfig.vdf");
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, Head + Tail);

            SteamGuideButton.Set(dir, enabled: false);
            Assert.Equal(Head + Off + Tail, File.ReadAllText(file));

            SteamGuideButton.Set(dir, enabled: true);
            Assert.Equal(Head + On + Tail, File.ReadAllText(file));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}
