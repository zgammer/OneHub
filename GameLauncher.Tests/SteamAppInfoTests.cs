using System.Text;
using GameLauncher.Services.Scanning;

namespace GameLauncher.Tests;

public class SteamAppInfoTests
{
    private static byte[] Bytes(params object[] parts)
    {
        var ms = new MemoryStream();
        foreach (var p in parts)
        {
            switch (p)
            {
                case byte b: ms.WriteByte(b); break;
                case uint u: ms.Write(BitConverter.GetBytes(u)); break;
                case long l: ms.Write(BitConverter.GetBytes(l)); break;
                case string s: ms.Write(Encoding.UTF8.GetBytes(s)); ms.WriteByte(0); break;
                case byte[] a: ms.Write(a); break;
            }
        }
        return ms.ToArray();
    }

    // Запись приложения: служебный заголовок + бинарный KeyValues с common/type.
    private static byte[] Entry(uint appId, string type, int version, Func<string, object> key)
    {
        var kv = Bytes(
            (byte)0, key("common"),
            (byte)1, key("name"), "Что-то",
            (byte)2, key("steam_deck"), 5u,
            (byte)1, key("type"), type,
            (byte)8,
            (byte)8);
        var header = new byte[4 + 4 + 8 + 20 + 4 + (version >= 0x28 ? 20 : 0)];
        var body = Bytes(header, kv);
        return Bytes(appId, (uint)body.Length, body);
    }

    [Theory]
    [InlineData(0x27)]
    [InlineData(0x28)]
    public void Types_are_read_from_inline_keys(int version)
    {
        var data = Bytes(0x07564400u + (uint)version, 1u,
            Entry(620, "Game", version, k => k),
            Entry(1905180, "Application", version, k => k),
            Entry(5, "Game", version, k => k),
            0u);

        var types = SteamAppInfo.Parse(data, new HashSet<string> { "620", "1905180" });

        Assert.NotNull(types);
        Assert.Equal("Game", types["620"]);
        Assert.Equal("Application", types["1905180"]);
        Assert.False(types.ContainsKey("5"));
    }

    [Fact]
    public void Types_are_read_with_string_table()
    {
        var names = new[] { "common", "name", "steam_deck", "type" };
        Func<string, object> key = k => (uint)Array.IndexOf(names, k);
        var entries = Bytes(Entry(620, "Game", 0x29, key), Entry(431960, "Application", 0x29, key), 0u);
        var table = Bytes((uint)names.Length, Bytes(names.Cast<object>().ToArray()));
        var headerSize = 4 + 4 + 8;
        var data = Bytes(0x07564429u, 1u, (long)(headerSize + entries.Length), entries, table);

        var types = SteamAppInfo.Parse(data, new HashSet<string> { "620", "431960" });

        Assert.NotNull(types);
        Assert.Equal("Game", types["620"]);
        Assert.Equal("Application", types["431960"]);
    }

    [Fact]
    public void Unknown_format_gives_null()
    {
        Assert.Null(SteamAppInfo.Parse(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }, new HashSet<string>()));
    }

    [Fact]
    public void Only_games_and_demos_are_games()
    {
        Assert.True(SteamScanner.IsGameType("Game"));
        Assert.True(SteamScanner.IsGameType("demo"));
        Assert.False(SteamScanner.IsGameType("Application"));
        Assert.False(SteamScanner.IsGameType("Tool"));
    }
}

public class SteamAppInfoShardTests
{
    [Fact]
    public void Type_is_found_after_appid_in_a_shard()
    {
        var table = "appinfo\0appid\0common\0name\0section_type\0type\0";
        var data = new List<byte> { 1, 2, 3, 4 };
        data.AddRange(System.Text.Encoding.ASCII.GetBytes(table));
        data.AddRange(new byte[] { 0, 0, 0, 0, 2, 1, 0, 0, 0 });           // appid
        data.AddRange(BitConverter.GetBytes(1905180u));
        data.AddRange(new byte[] { 0, 2, 0, 0, 0, 1, 3, 0, 0, 0 });        // common, name
        data.AddRange(System.Text.Encoding.ASCII.GetBytes("OBS\0"));
        data.AddRange(new byte[] { 1, 5, 0, 0, 0 });                       // type
        data.AddRange(System.Text.Encoding.ASCII.GetBytes("Application\0"));

        var result = new Dictionary<string, string>();
        GameLauncher.Services.Scanning.SteamAppInfoShards.ParseShard(data.ToArray(), new HashSet<string> { "1905180" }, result);

        Assert.Equal("Application", result["1905180"]);
    }
}
