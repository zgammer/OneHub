using System.Text;

namespace GameLauncher.Services.Scanning;

/// <summary>
/// Читает тип приложений («game», «application», «tool»…) из Steam\appcache\appinfo.vdf.
/// Файл бинарный и закрытый, поэтому при любой неожиданности возвращается null,
/// а вызывающий код опирается на запасной список.
/// </summary>
public static class SteamAppInfo
{
    public static Dictionary<string, string>? ReadTypes(string path, ISet<string> wanted)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            return Parse(memory.ToArray(), wanted);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Типы нужных приложений: appid → тип. null, если формат не распознан.</summary>
    public static Dictionary<string, string>? Parse(byte[] data, ISet<string> wanted)
    {
        try
        {
            var r = new Reader(data);
            var magic = r.U32();
            var version = magic & 0xFF;
            if (magic >> 8 != 0x075644 || version < 0x27 || version > 0x29) return null;
            r.U32(); // вселенная

            string[]? table = null;
            if (version >= 0x29)
            {
                var tableOffset = (int)r.I64();
                var back = r.Pos;
                r.Pos = tableOffset;
                table = new string[r.U32()];
                for (var i = 0; i < table.Length; i++) table[i] = r.CString();
                r.Pos = back;
            }

            var result = new Dictionary<string, string>();
            while (true)
            {
                var appId = r.U32();
                if (appId == 0) break;
                var size = (int)r.U32();
                var end = r.Pos + size;
                var id = appId.ToString();
                if (wanted.Contains(id))
                {
                    r.Pos += 4 + 4 + 8 + 20 + 4 + (version >= 0x28 ? 20 : 0);
                    var type = FindType(ReadObject(r, table));
                    if (type is not null) result[id] = type;
                }
                r.Pos = end;
            }
            return result;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string? FindType(Dictionary<string, object> root)
    {
        if (root.TryGetValue("appinfo", out var inner) && inner is Dictionary<string, object> nested)
            root = nested;
        return root.TryGetValue("common", out var common) && common is Dictionary<string, object> c &&
               c.TryGetValue("type", out var type) ? type as string : null;
    }

    private static Dictionary<string, object> ReadObject(Reader r, string[]? table)
    {
        var obj = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        while (true)
        {
            var kind = r.Byte();
            if (kind == 8) return obj;
            var key = table is null ? r.CString() : table[r.U32()];
            switch (kind)
            {
                case 0: obj[key] = ReadObject(r, table); break;
                case 1: obj[key] = r.CString(); break;
                case 2 or 3 or 4 or 6: r.Pos += 4; break;
                case 7 or 10: r.Pos += 8; break;
                case 5:
                    while (r.U16() != 0) { }
                    break;
                default: throw new InvalidDataException("Неизвестный тип значения " + kind);
            }
        }
    }

    private sealed class Reader(byte[] data)
    {
        public int Pos;

        public byte Byte() => data[Pos++];
        public ushort U16() { var v = BitConverter.ToUInt16(data, Pos); Pos += 2; return v; }
        public uint U32() { var v = BitConverter.ToUInt32(data, Pos); Pos += 4; return v; }
        public long I64() { var v = BitConverter.ToInt64(data, Pos); Pos += 8; return v; }

        public string CString()
        {
            var start = Pos;
            while (data[Pos] != 0) Pos++;
            var text = Encoding.UTF8.GetString(data, start, Pos - start);
            Pos++;
            return text;
        }
    }
}

/// <summary>
/// Новые версии Steam хранят описание приложений россыпью в appcache\appinfo\appinfo_XX.vdf.
/// Точный формат не опубликован, поэтому берём только нужное: таблицу имён полей из начала файла
/// и значение поля «type» после «appid» нужного приложения.
/// </summary>
public static class SteamAppInfoShards
{
    public static Dictionary<string, string>? ReadTypes(string dir, ISet<string> wanted)
    {
        try
        {
            if (!Directory.Exists(dir)) return null;
            var result = new Dictionary<string, string>();
            foreach (var file in Directory.GetFiles(dir, "appinfo_*.vdf"))
            {
                byte[] data;
                using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read,
                           FileShare.ReadWrite | FileShare.Delete))
                using (var memory = new MemoryStream())
                {
                    stream.CopyTo(memory);
                    data = memory.ToArray();
                }
                ParseShard(data, wanted, result);
            }
            return result.Count > 0 ? result : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static void ParseShard(byte[] data, ISet<string> wanted, Dictionary<string, string> result)
    {
        var start = IndexOf(data, Encoding.ASCII.GetBytes("appinfo\0appid\0"), 0);
        if (start < 0) return;

        var names = new List<string>();
        var pos = start;
        for (var i = 0; i < 12 && pos < data.Length; i++)
        {
            var end = Array.IndexOf(data, (byte)0, pos);
            if (end < 0) return;
            names.Add(Encoding.UTF8.GetString(data, pos, end - pos));
            pos = end + 1;
        }
        var appIdKey = names.IndexOf("appid");
        var typeKey = names.IndexOf("type");
        if (appIdKey < 0 || typeKey < 0) return;

        var appIdPattern = new byte[] { 2 }.Concat(BitConverter.GetBytes((uint)appIdKey)).ToArray();
        var typePattern = new byte[] { 1 }.Concat(BitConverter.GetBytes((uint)typeKey)).ToArray();

        for (var i = IndexOf(data, appIdPattern, start); i >= 0; i = IndexOf(data, appIdPattern, i + 1))
        {
            if (i + 9 > data.Length) break;
            var id = BitConverter.ToUInt32(data, i + 5).ToString();
            if (!wanted.Contains(id) || result.ContainsKey(id)) continue;

            var at = IndexOf(data, typePattern, i + 9, 8000);
            if (at < 0) continue;
            var valueStart = at + 5;
            var valueEnd = Array.IndexOf(data, (byte)0, valueStart);
            if (valueEnd < 0 || valueEnd - valueStart is < 1 or > 32) continue;
            result[id] = Encoding.UTF8.GetString(data, valueStart, valueEnd - valueStart);
        }
    }

    private static int IndexOf(byte[] data, byte[] pattern, int from, int limit = int.MaxValue)
    {
        var last = (int)Math.Min((long)data.Length - pattern.Length, (long)from + limit);
        for (var i = from; i <= last; i++)
        {
            var j = 0;
            while (j < pattern.Length && data[i + j] == pattern[j]) j++;
            if (j == pattern.Length) return i;
        }
        return -1;
    }
}

