using System.Globalization;
using GameLauncher;

namespace GameLauncher.Tests;

public class StringsTests
{
    [Theory]
    [InlineData("ru", "en-US", true)]   // выбор установщика важнее языка Windows
    [InlineData("en", "ru-RU", false)]
    [InlineData(null, "ru-RU", true)]   // без установщика: русская Windows — русский
    [InlineData(null, "de-DE", false)]  // остальные — английский
    [InlineData("xx", "en-US", false)]  // непонятное значение игнорируется
    public void Language_comes_from_installer_then_windows(string? saved, string windows, bool russian)
        => Assert.Equal(russian, Strings.Resolve(saved, new CultureInfo(windows)));
}
