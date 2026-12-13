using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace GameLauncher.Services.Input;

/// <summary>Какое устройство ввода сейчас в руках у пользователя.</summary>
public enum InputKind { Keyboard, Xbox, PlayStation }

public enum PadButton { Up, Down, Left, Right, A, B, X, Y, LB, RB, Menu, View }

/// <summary>Опрашивает XInput-геймпады.</summary>
public sealed class GamepadService
{
    [StructLayout(LayoutKind.Sequential)]
    private struct XInputState
    {
        public uint PacketNumber;
        public ushort Buttons;
        public byte LeftTrigger, RightTrigger;
        public short LeftX, LeftY, RightX, RightY;
    }

    // Недокументированная функция №100 — единственная, что сообщает о кнопке Xbox (Guide).
    [DllImport("xinput1_4.dll", EntryPoint = "#100")]
    private static extern int XInputGetStateEx(int index, out XInputState state);

    private const ushort Guide = 0x0400;
    private const short StickThreshold = 16000;

    private static readonly (PadButton Button, ushort Mask)[] Mapping =
    {
        (PadButton.Up, 0x0001), (PadButton.Down, 0x0002), (PadButton.Left, 0x0004), (PadButton.Right, 0x0008),
        (PadButton.Menu, 0x0010), (PadButton.View, 0x0020), (PadButton.LB, 0x0100), (PadButton.RB, 0x0200),
        (PadButton.A, 0x1000), (PadButton.B, 0x2000), (PadButton.X, 0x4000), (PadButton.Y, 0x8000),
    };

    private static readonly TimeSpan RepeatDelay = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan RepeatRate = TimeSpan.FromMilliseconds(120);

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(30) };
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly PressDetector _guide = new(TimeSpan.FromSeconds(1));
    private readonly DualShockReader _sony = new();
    private readonly bool[] _connected = new bool[4];
    private readonly Dictionary<PadButton, TimeSpan> _held = new();
    private TimeSpan _nextConnectionCheck;

    /// <summary>Нужно ли удерживать кнопку Xbox (идёт игра).</summary>
    public Func<bool> RequireHold { get; set; } = () => false;

    /// <summary>Тип геймпада, от которого пришло последнее нажатие.</summary>
    public InputKind LastDevice { get; private set; } = InputKind.Xbox;

    public event Action? GuidePressed;
    public event Action<PadButton>? ButtonPressed;

    public GamepadService() => _timer.Tick += (_, _) => Poll();

    public void Start() => _timer.Start();
    public void Stop() => _timer.Stop();

    private void Poll()
    {
        var now = _clock.Elapsed;
        // Опрос пустых слотов дорогой, поэтому новые геймпады ищем раз в 2 секунды.
        var checkEmpty = now >= _nextConnectionCheck;
        if (checkEmpty)
        {
            _nextConnectionCheck = now + TimeSpan.FromSeconds(2);
            _sony.Scan();
        }

        ushort buttons = 0;
        short x = 0, y = 0;
        for (var i = 0; i < 4; i++)
        {
            if (!_connected[i] && !checkEmpty) continue;
            _connected[i] = XInputGetStateEx(i, out var state) == 0;
            if (!_connected[i]) continue;
            buttons |= state.Buttons;
            if (Math.Abs((int)state.LeftX) > Math.Abs((int)x)) x = state.LeftX;
            if (Math.Abs((int)state.LeftY) > Math.Abs((int)y)) y = state.LeftY;
        }

        var sony = _sony.Current;
        // Тип геймпада определяют и кнопки, и стик.
        if (IsActive(buttons, x, y)) LastDevice = InputKind.Xbox;
        else if (IsActive(sony.Buttons, sony.X, sony.Y)) LastDevice = InputKind.PlayStation;

        buttons |= sony.Buttons;
        if (Math.Abs((int)sony.X) > Math.Abs((int)x)) x = sony.X;
        if (Math.Abs((int)sony.Y) > Math.Abs((int)y)) y = sony.Y;

        if (_guide.Update((buttons & Guide) != 0, now, RequireHold))
            GuidePressed?.Invoke();

        foreach (var (button, mask) in Mapping)
        {
            var down = (buttons & mask) != 0 || button switch
            {
                PadButton.Up => y > StickThreshold,
                PadButton.Down => y < -StickThreshold,
                PadButton.Left => x < -StickThreshold,
                PadButton.Right => x > StickThreshold,
                _ => false,
            };
            Handle(button, down, now);
        }

        while (_sony.TryTakeSwipe(out var direction))
        {
            LastDevice = InputKind.PlayStation;
            ButtonPressed?.Invoke(direction);
        }
    }

    // Порог тот же, что для перемещения: дрожание отпущенного стика не считается.
    private static bool IsActive(ushort buttons, short x, short y) =>
        buttons != 0 || Math.Abs((int)x) > StickThreshold || Math.Abs((int)y) > StickThreshold;

    private void Handle(PadButton button, bool down, TimeSpan now)
    {
        if (!down)
        {
            _held.Remove(button);
        }
        else if (!_held.TryGetValue(button, out var next))
        {
            _held[button] = now + RepeatDelay;
            ButtonPressed?.Invoke(button);
        }
        else if (button <= PadButton.Right && now >= next)
        {
            // Повторяются только направления.
            _held[button] = now + RepeatRate;
            ButtonPressed?.Invoke(button);
        }
    }
}
