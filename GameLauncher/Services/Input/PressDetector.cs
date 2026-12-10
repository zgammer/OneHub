namespace GameLauncher.Services.Input;

/// <summary>
/// Логика кнопки Xbox: вне игры срабатывает сразу, во время игры — только после удержания.
/// </summary>
public sealed class PressDetector(TimeSpan holdTime)
{
    private bool _wasDown;
    private bool _waitingForHold;
    private TimeSpan _pressedAt;

    /// <param name="requireHold">Спрашивается только в момент нажатия.</param>
    /// <returns>true ровно один раз за нажатие, когда пора переключить окно.</returns>
    public bool Update(bool down, TimeSpan now, Func<bool> requireHold)
    {
        var fire = false;
        if (down && !_wasDown)
        {
            _pressedAt = now;
            _waitingForHold = requireHold();
            fire = !_waitingForHold;
        }
        else if (down && _waitingForHold && now - _pressedAt >= holdTime)
        {
            _waitingForHold = false;
            fire = true;
        }
        else if (!down)
        {
            _waitingForHold = false;
        }
        _wasDown = down;
        return fire;
    }
}
