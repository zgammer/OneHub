namespace GameLauncher.Services.Input;

/// <summary>Положение пальца на сенсорной панели DualShock 4 или DualSense.</summary>
public readonly record struct TouchPoint(int Finger, int X, int Y);

/// <summary>
/// Превращает движение пальца по сенсорной панели в шаги по сетке.
/// Длинное движение даёт несколько шагов подряд.
/// </summary>
public sealed class TouchSwipe
{
    // В единицах панели: она примерно 1920 в ширину и 940–1080 в высоту.
    private const int StepX = 400;
    private const int StepY = 300;

    private TouchPoint? _anchor;

    /// <param name="touch">null — палец не касается панели.</param>
    /// <returns>Направление, если палец прошёл ещё один шаг.</returns>
    public PadButton? Update(TouchPoint? touch)
    {
        if (touch is not { } point || _anchor is not { } anchor || anchor.Finger != point.Finger)
        {
            _anchor = touch;
            return null;
        }

        var x = (point.X - anchor.X) / (double)StepX;
        var y = (point.Y - anchor.Y) / (double)StepY;
        if (Math.Abs(x) < 1 && Math.Abs(y) < 1) return null;

        _anchor = point;
        if (Math.Abs(x) >= Math.Abs(y)) return x > 0 ? PadButton.Right : PadButton.Left;
        return y > 0 ? PadButton.Down : PadButton.Up;
    }
}
