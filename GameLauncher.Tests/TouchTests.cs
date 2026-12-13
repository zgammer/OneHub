using GameLauncher.Services.Input;

namespace GameLauncher.Tests;

public class TouchTests
{
    [Fact]
    public void Swipe_steps_once_per_distance_and_restarts_after_lifting()
    {
        var swipe = new TouchSwipe();

        Assert.Null(swipe.Update(new TouchPoint(1, 100, 500)));
        Assert.Null(swipe.Update(new TouchPoint(1, 300, 520)));
        Assert.Equal(PadButton.Right, swipe.Update(new TouchPoint(1, 520, 520)));
        Assert.Equal(PadButton.Down, swipe.Update(new TouchPoint(1, 540, 860)));

        Assert.Null(swipe.Update(null));
        Assert.Null(swipe.Update(new TouchPoint(2, 1500, 100))); // новое касание — не прыжок
        Assert.Equal(PadButton.Left, swipe.Update(new TouchPoint(2, 1000, 100)));
    }

    [Theory]
    [InlineData(false, 35)] // DualShock 4, USB
    [InlineData(true, 33)]  // DualSense, USB
    public void Touch_position_is_read_from_the_report(bool dualSense, int offset)
    {
        var report = new byte[64];
        report[0] = 0x01;
        // Палец №3, x = 0x456, y = 0x123.
        new byte[] { 0x03, 0x56, 0x34, 0x12 }.CopyTo(report, offset);

        Assert.Equal(new TouchPoint(3, 0x456, 0x123), DualShockReader.ParseTouch(report, 64, dualSense));

        report[offset] = 0x83; // палец убран
        Assert.Null(DualShockReader.ParseTouch(report, 64, dualSense));
    }
}
