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

[Collection("Language")]
public class StringsCompletenessTests
{
    // Все тексты интерфейса: свойства-строки и методы с подстановкой.
    private static IEnumerable<string> AllTexts()
    {
        foreach (var p in typeof(Strings).GetProperties().Where(p => p.PropertyType == typeof(string)))
            yield return (string)p.GetValue(null)!;
        foreach (var m in typeof(Strings).GetMethods().Where(m => m.DeclaringType == typeof(Strings)
                     && m.ReturnType == typeof(string) && !m.IsSpecialName))
        {
            var args = m.GetParameters().Select(a => a.ParameterType == typeof(int) ? (object)7 : "X").ToArray();
            yield return (string)m.Invoke(null, args)!;
        }
    }

    [Fact]
    public void English_has_no_cyrillic_and_nothing_is_empty()
    {
        Strings.Use(false);
        try
        {
            var texts = AllTexts().ToList();
            Assert.True(texts.Count > 50);
            Assert.All(texts, t => Assert.False(string.IsNullOrWhiteSpace(t)));
            Assert.All(texts, t => Assert.DoesNotMatch("[А-Яа-яЁё]", t));
        }
        finally { Strings.Use(true); }
    }

    [Fact]
    public void Russian_is_filled_and_differs_from_english()
    {
        Strings.Use(true);
        var ru = AllTexts().ToList();
        Strings.Use(false);
        var en = AllTexts().ToList();
        Strings.Use(true);
        Assert.Equal(en.Count, ru.Count);
        Assert.All(ru, t => Assert.False(string.IsNullOrWhiteSpace(t)));
        // Названия магазинов и «Steam» могут совпадать, но почти всё должно отличаться.
        Assert.True(ru.Zip(en).Count(p => p.First == p.Second) < 3);
    }
}
