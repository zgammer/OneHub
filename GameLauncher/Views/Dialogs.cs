using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GameLauncher.Views;

public static class Dialogs
{
    public static Button MenuButton(string text, Action click, bool accent = false)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis },
            Style = (Style)Application.Current.FindResource(accent ? "AccentButton" : "MenuButton"),
            Margin = new Thickness(0, 0, 0, 6),
        };
        button.Click += (_, _) => click();
        button.GotKeyboardFocus += (_, _) => button.BringIntoView();
        return button;
    }

    public static TextBlock Note(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        Foreground = (System.Windows.Media.Brush)Application.Current.FindResource("MutedBrush"),
        Margin = new Thickness(0, 4, 0, 10),
    };

    /// <returns>Номер пункта или -1, если меню закрыли.</returns>
    public static Task<int> MenuAsync(this OverlayHost overlay, string title, params string[] items)
    {
        var result = new TaskCompletionSource<int>();
        var panel = new StackPanel();
        for (var i = 0; i < items.Length; i++)
        {
            var index = i;
            panel.Children.Add(MenuButton(items[i], () =>
            {
                overlay.Close();
                result.TrySetResult(index);
            }));
        }
        overlay.Open(title, panel, () => result.TrySetResult(-1));
        return result.Task;
    }

    public static Task MessageAsync(this OverlayHost overlay, string title, string text)
    {
        var result = new TaskCompletionSource();
        var panel = new StackPanel();
        panel.Children.Add(Note(text));
        panel.Children.Add(MenuButton("Понятно", () =>
        {
            overlay.Close();
            result.TrySetResult();
        }, accent: true));
        overlay.Open(title, panel, () => result.TrySetResult());
        return result.Task;
    }

    public static Task<string?> PromptAsync(this OverlayHost overlay, string title, string initial)
    {
        var result = new TaskCompletionSource<string?>();
        var box = new TextBox { Text = initial, Margin = new Thickness(0, 0, 0, 10) };

        void Accept()
        {
            overlay.Close();
            result.TrySetResult(box.Text.Trim());
        }

        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) Accept(); };
        var panel = new StackPanel();
        panel.Children.Add(box);
        panel.Children.Add(MenuButton("Сохранить", Accept, accent: true));
        overlay.Open(title, panel, () => result.TrySetResult(null));
        return result.Task;
    }
}
