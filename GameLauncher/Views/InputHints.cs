using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GameLauncher.Services.Input;

namespace GameLauncher.Views;

/// <summary>Подсказки внизу окна: свой набор значков и надписей для каждого устройства ввода.</summary>
public static class InputHints
{
    // Ключ значка: ресурс DrawingImage из Themes/ButtonIcons.xaml (если есть) или запасной рисунок.
    private static readonly Dictionary<InputKind, (string Icon, string Text)[]> Sets = new()
    {
        [InputKind.Xbox] = new[]
        {
            ("ButtonA", "запустить"), ("ButtonB", "назад"), ("ButtonMenu", "меню игры"),
            ("ButtonY", "поиск"), ("ButtonX", "фильтр"), ("ButtonView", "найти игры"),
        },
        [InputKind.PlayStation] = new[]
        {
            ("PsCross", "запустить"), ("PsCircle", "назад"), ("PsOptions", "меню игры"),
            ("PsTriangle", "поиск"), ("PsSquare", "фильтр"), ("PsShare", "найти игры"),
        },
        [InputKind.Keyboard] = new[]
        {
            ("Enter", "запустить"), ("Esc", "назад"), ("ПКМ", "меню игры"),
            ("Ctrl+F", "поиск"), ("F5", "найти игры"),
        },
    };

    // Запасные значки PlayStation, пока в ButtonIcons.xaml нет настоящих (ключи PsCross и т. д.).
    private static readonly Dictionary<string, (string Glyph, string Color)> PsFallback = new()
    {
        ["PsCross"] = ("✕", "#6C9BD2"), ["PsCircle"] = ("○", "#E0606A"),
        ["PsSquare"] = ("□", "#D58FC0"), ["PsTriangle"] = ("△", "#4FB89A"),
        ["PsOptions"] = ("≡", "#9AA4B5"), ["PsShare"] = ("↥", "#9AA4B5"),
    };

    public static void Fill(Panel panel, InputKind device)
    {
        panel.Children.Clear();
        foreach (var (icon, text) in Sets[device])
        {
            panel.Children.Add(Icon(panel, icon, device));
            panel.Children.Add(new TextBlock
            {
                Text = text,
                Foreground = (Brush)panel.FindResource("MutedBrush"),
                VerticalAlignment = VerticalAlignment.Center,
            });
        }
    }

    private static UIElement Icon(FrameworkElement owner, string key, InputKind device)
    {
        var margin = new Thickness(16, 0, 6, 0);
        if (owner.TryFindResource(key) is ImageSource source)
            return new Image { Source = source, Width = 24, Height = 24, Margin = margin };

        if (device == InputKind.Keyboard)
            return Badge(key, margin, new CornerRadius(5), Brushes.Transparent, owner);

        var (glyph, color) = PsFallback[key];
        return Badge(glyph, margin, new CornerRadius(12), Brushes.Transparent, owner, (Color)ColorConverter.ConvertFromString(color));
    }

    private static Border Badge(string text, Thickness margin, CornerRadius radius, Brush fill,
        FrameworkElement owner, Color? color = null)
    {
        var brush = color is { } c ? new SolidColorBrush(c) : (Brush)owner.FindResource("MutedBrush");
        return new Border
        {
            Margin = margin,
            MinWidth = 24,
            Height = 24,
            Padding = new Thickness(6, 0, 6, 0),
            CornerRadius = radius,
            Background = fill,
            BorderBrush = brush,
            BorderThickness = new Thickness(1.5),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = text,
                Foreground = brush,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };
    }
}
