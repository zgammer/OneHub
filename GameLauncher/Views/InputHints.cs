using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GameLauncher.Services.Input;

namespace GameLauncher.Views;

/// <summary>Подсказки внизу окна: свой набор значков и надписей для каждого устройства ввода.</summary>
public static class InputHints
{
    // Ключ значка: ресурс DrawingImage из Themes/ButtonIcons.xaml; для клавиатуры — текст на клавише.
    private static readonly Dictionary<InputKind, (string Icon, string Text)[]> Sets = new()
    {
        [InputKind.Xbox] = new[]
        {
            ("ButtonA", Strings.HintLaunch), ("ButtonB", Strings.HintBack), ("ButtonMenu", Strings.HintGameMenu),
            ("ButtonY", Strings.HintSearch), ("ButtonX", Strings.HintFilter), ("ButtonView", Strings.HintFindGames),
        },
        [InputKind.PlayStation] = new[]
        {
            ("PsCross", Strings.HintLaunch), ("PsCircle", Strings.HintBack), ("PsOptions", Strings.HintGameMenu),
            ("PsTriangle", Strings.HintSearch), ("PsSquare", Strings.HintFilter), ("PsShare", Strings.HintFindGames),
        },
        [InputKind.Keyboard] = new[]
        {
            ("Enter", Strings.HintLaunch), ("Esc", Strings.HintBack), (Strings.KeyRightClick, Strings.HintGameMenu),
            ("Ctrl+F", Strings.HintSearch), ("F5", Strings.HintFindGames),
        },
    };

    public static void Fill(Panel panel, InputKind device)
    {
        panel.Children.Clear();
        foreach (var (icon, text) in Sets[device])
        {
            panel.Children.Add(Icon(panel, icon));
            panel.Children.Add(new TextBlock
            {
                Text = text,
                Foreground = (Brush)panel.FindResource("MutedBrush"),
                VerticalAlignment = VerticalAlignment.Center,
            });
        }
    }

    private static UIElement Icon(FrameworkElement owner, string key)
    {
        var margin = new Thickness(16, 0, 6, 0);
        if (owner.TryFindResource(key) is ImageSource source)
        {
            // Круглые кнопки — 24×24. OPTIONS и SHARE с подписью над кнопкой показываем в размере
            // рисунка, иначе надпись не прочитать.
            var round = Math.Abs(source.Width - source.Height) < 0.5;
            return new Image
            {
                Source = source,
                Width = round ? 24 : source.Width,
                Height = round ? 24 : source.Height,
                Margin = margin,
            };
        }

        return Badge(key, margin, new CornerRadius(5), Brushes.Transparent, owner);
    }

    private static Border Badge(string text, Thickness margin, CornerRadius radius, Brush fill, FrameworkElement owner)
    {
        var brush = (Brush)owner.FindResource("MutedBrush");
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
