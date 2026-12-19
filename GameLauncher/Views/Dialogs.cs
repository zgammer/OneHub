using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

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
    public static Task<int> MenuAsync(this OverlayHost overlay, string title, params string[] items) =>
        overlay.ChoiceAsync(title, -1, items);

    /// <summary>Меню, в котором пункт <paramref name="current"/> отмечен галочкой и выбран сразу.</summary>
    public static Task<int> ChoiceAsync(this OverlayHost overlay, string title, int current, params string[] items)
    {
        var result = new TaskCompletionSource<int>();
        var panel = new StackPanel();
        for (var i = 0; i < items.Length; i++)
        {
            var index = i;
            var button = MenuButton(items[i], () =>
            {
                overlay.Close();
                result.TrySetResult(index);
            });
            if (i == current) MarkCurrent(button, items[i]);
            panel.Children.Add(button);
        }
        overlay.Open(title, panel, () => result.TrySetResult(-1));
        if (current >= 0 && current < items.Length)
            panel.Dispatcher.BeginInvoke(DispatcherPriority.Input, () => panel.Children[current].Focus());
        return result.Task;
    }

    private static void MarkCurrent(Button button, string text)
    {
        var accent = (System.Windows.Media.Brush)Application.Current.FindResource("AccentBrush");
        var check = new TextBlock { Text = "✓", FontWeight = FontWeights.Bold };
        DockPanel.SetDock(check, Dock.Right);
        var row = new DockPanel();
        row.Children.Add(check);
        row.Children.Add(new TextBlock { Text = text, FontWeight = FontWeights.SemiBold });
        button.Content = row;
        button.Foreground = accent;
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
    }

    public static Task MessageAsync(this OverlayHost overlay, string title, string text)
    {
        var result = new TaskCompletionSource();
        var panel = new StackPanel();
        panel.Children.Add(Note(text));
        panel.Children.Add(MenuButton(Strings.Understood, () =>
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
        panel.Children.Add(MenuButton(Strings.Save, Accept, accent: true));
        overlay.Open(title, panel, () => result.TrySetResult(null));
        return result.Task;
    }
}
