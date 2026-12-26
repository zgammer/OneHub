using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace GameLauncher.Services.Input;

/// <summary>
/// Читает DualShock 4 и DualSense напрямую по HID (USB и Bluetooth), без драйверов и DS4Windows.
/// Состояние переводится в те же маски, что у XInput, чтобы остальной код не различал геймпады.
/// </summary>
public sealed class DualShockReader
{
    public readonly record struct Snapshot(ushort Buttons, short X, short Y);

    private const ushort SonyVendor = 0x054C;
    private static readonly HashSet<ushort> Products = new() { 0x05C4, 0x09CC, 0x0BA0, 0x0CE6, 0x0DF2 };
    private static readonly HashSet<ushort> DualSense = new() { 0x0CE6, 0x0DF2 };

    private readonly object _lock = new();
    private readonly Dictionary<string, Snapshot> _devices = new();
    private readonly ConcurrentQueue<PadButton> _swipes = new();
    // Устройства, про которые уже известно, что это не геймпад Sony: повторно их не открываем,
    // иначе опрос раз в две секунды копит мусор в памяти.
    private readonly HashSet<string> _others = new();

    /// <summary>Забирает очередное движение по сенсорной панели.</summary>
    public bool TryTakeSwipe(out PadButton direction) => _swipes.TryDequeue(out direction);

    /// <summary>Объединённое состояние всех подключённых геймпадов Sony.</summary>
    public Snapshot Current
    {
        get
        {
            lock (_lock)
            {
                ushort buttons = 0;
                short x = 0, y = 0;
                foreach (var s in _devices.Values)
                {
                    buttons |= s.Buttons;
                    if (Math.Abs((int)s.X) > Math.Abs((int)x)) x = s.X;
                    if (Math.Abs((int)s.Y) > Math.Abs((int)y)) y = s.Y;
                }
                return new Snapshot(buttons, x, y);
            }
        }
    }

    /// <summary>Находит новые геймпады и запускает чтение. Дёшево вызывать раз в пару секунд.</summary>
    public void Scan()
    {
        foreach (var (path, product) in EnumerateDevices())
        {
            lock (_lock)
            {
                if (_devices.ContainsKey(path)) continue;
                _devices[path] = default;
            }
            var thread = new Thread(() => ReadLoop(path, product)) { IsBackground = true, Name = "DualShock" };
            thread.Start();
        }
    }

    private void ReadLoop(string path, ushort product)
    {
        try
        {
            using var handle = CreateFile(path, 0x80000000 /* GENERIC_READ */, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (handle.IsInvalid) return;
            using var stream = new FileStream(handle, FileAccess.Read, 1, false);
            // По Bluetooth геймпад сначала шлёт урезанный отчёт без сенсорной панели.
            // Запрос калибровки переключает его на полный; по USB запрос ни на что не влияет.
            var calibration = new byte[1024];
            calibration[0] = 0x05;
            HidD_GetFeature(handle, calibration, calibration.Length);

            var swipe = new TouchSwipe();
            var buffer = new byte[1024]; // полный Bluetooth-отчёт DualShock 4 длиннее 500 байт
            while (true)
            {
                var n = stream.Read(buffer, 0, buffer.Length);
                if (n <= 0) break;
                var dualSense = DualSense.Contains(product);
                if (Parse(buffer, n, dualSense) is not { } snapshot) continue;
                lock (_lock) _devices[path] = snapshot;

                // Пока панель нажата, палец не листает: иначе выбор уедет перед запуском.
                var clicked = (snapshot.Buttons & 0x1000) != 0;
                if (swipe.Update(clicked ? null : ParseTouch(buffer, n, dualSense)) is { } direction)
                    _swipes.Enqueue(direction);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        finally
        {
            lock (_lock) _devices.Remove(path);
        }
    }

    // Смещение первого байта данных: USB — 1, простой Bluetooth-отчёт (0x01) — 1,
    // расширенный Bluetooth DualShock 4 (0x11) — 3, DualSense Bluetooth (0x31) — 2.
    internal static Snapshot? Parse(byte[] r, int length, bool dualSense)
    {
        int o;
        switch (r[0])
        {
            case 0x01: o = 1; break;
            case 0x11 when !dualSense && length >= 10: o = 3; break;
            case 0x31 when dualSense && length >= 12: o = 2; break;
            default: return null;
        }

        var simple = r[0] == 0x01 && length < 20; // Bluetooth до включения расширенного режима
        byte lx = r[o], ly = r[o + 1];
        int hatIndex, shoulderIndex, psIndex;
        if (dualSense && !simple)
        {
            hatIndex = o + 7; shoulderIndex = o + 8; psIndex = o + 9;
        }
        else
        {
            hatIndex = o + 4; shoulderIndex = o + 5; psIndex = o + 6;
        }
        if (psIndex >= length) return null;

        var face = r[hatIndex];
        var hat = face & 0x0F;
        var sh = r[shoulderIndex];
        var ps = r[psIndex];

        ushort b = 0;
        if (hat is 7 or 0 or 1) b |= 0x0001; // вверх (0 — север, дальше по часовой)
        if (hat is 3 or 4 or 5) b |= 0x0002;
        if (hat is 5 or 6 or 7) b |= 0x0004;
        if (hat is 1 or 2 or 3) b |= 0x0008;
        if ((sh & 0x20) != 0) b |= 0x0010; // Options
        if ((sh & 0x10) != 0) b |= 0x0020; // Share / Create
        if ((sh & 0x01) != 0) b |= 0x0100; // L1
        if ((sh & 0x02) != 0) b |= 0x0200; // R1
        if ((face & 0x20) != 0) b |= 0x1000; // ✕ -> A
        if ((face & 0x40) != 0) b |= 0x2000; // ○ -> B
        if ((face & 0x10) != 0) b |= 0x4000; // □ -> X
        if ((face & 0x80) != 0) b |= 0x8000; // △ -> Y
        if ((ps & 0x01) != 0) b |= 0x0400;   // PS
        if ((ps & 0x02) != 0) b |= 0x1000;   // нажатие на сенсорную панель -> A

        return new Snapshot(b, (short)((lx - 128) * 256), (short)((128 - ly) * 256));
    }

    /// <summary>Первый палец на сенсорной панели; null, если её не касаются или в отчёте её нет.</summary>
    public static TouchPoint? ParseTouch(byte[] r, int length, bool dualSense)
    {
        int o;
        switch (r[0])
        {
            case 0x01 when length >= 64: o = 1; break; // USB
            case 0x11 when !dualSense: o = 3; break;
            case 0x31 when dualSense: o = 2; break;
            default: return null;
        }

        var i = o + (dualSense ? 32 : 34);
        if (i + 3 >= length || (r[i] & 0x80) != 0) return null;
        return new TouchPoint(r[i] & 0x7F, r[i + 1] | (r[i + 2] & 0x0F) << 8, r[i + 2] >> 4 | r[i + 3] << 4);
    }

    // ---------- HID ----------

    private IEnumerable<(string Path, ushort Product)> EnumerateDevices()
    {
        HidD_GetHidGuid(out var guid);
        var set = SetupDiGetClassDevs(ref guid, null, IntPtr.Zero, 0x12 /* PRESENT | DEVICEINTERFACE */);
        if (set == new IntPtr(-1)) yield break;
        try
        {
            var data = new InterfaceData { Size = Marshal.SizeOf<InterfaceData>() };
            for (uint i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref guid, i, ref data); i++)
            {
                var path = GetPath(set, ref data);
                if (path is null || _others.Contains(path)) continue;
                // Нужны только идентификаторы — доступ к устройству для этого не требуется.
                using var probe = CreateFile(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                if (probe.IsInvalid) continue;
                var attrs = new Attributes { Size = Marshal.SizeOf<Attributes>() };
                if (!HidD_GetAttributes(probe, ref attrs)) continue;
                if (attrs.VendorId == SonyVendor && Products.Contains(attrs.ProductId))
                    yield return (path, attrs.ProductId);
                else
                    _others.Add(path);
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(set);
        }
    }

    private static string? GetPath(IntPtr set, ref InterfaceData data)
    {
        SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out var size, IntPtr.Zero);
        if (size == 0) return null;
        var buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            Marshal.WriteInt32(buffer, IntPtr.Size == 8 ? 8 : 6); // cbSize структуры, не буфера
            return SetupDiGetDeviceInterfaceDetail(set, ref data, buffer, size, out _, IntPtr.Zero)
                ? Marshal.PtrToStringUni(buffer + 4)
                : null;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct InterfaceData
    {
        public int Size;
        public Guid Class;
        public int Flags;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Attributes
    {
        public int Size;
        public ushort VendorId, ProductId, Version;
    }

    [DllImport("hid.dll")]
    private static extern void HidD_GetHidGuid(out Guid guid);

    [DllImport("hid.dll")]
    private static extern bool HidD_GetAttributes(SafeFileHandle handle, ref Attributes attributes);

    [DllImport("hid.dll")]
    private static extern bool HidD_GetFeature(SafeFileHandle handle, byte[] report, int length);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevs(ref Guid guid, string? enumerator, IntPtr parent, uint flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr info, ref Guid guid, uint index,
        ref InterfaceData data);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref InterfaceData data, IntPtr detail,
        uint size, out uint required, IntPtr info);

    [DllImport("setupapi.dll")]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security,
        uint disposition, uint flags, IntPtr template);
}
