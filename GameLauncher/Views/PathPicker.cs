using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GameLauncher.Views;

public enum PickKind { Folder, Exe, Image }

/// <summary>Выбор файла или папки, удобный и для джойстика.</summary>
public static class PathPicker
{
    public static Task<string?> PickPathAsync(this OverlayHost overlay, string title, PickKind kind,
        string? startDir = null)
    {
        var result = new TaskCompletionSource<string?>();
        var pathBox = new TextBox { Margin = new Thickness(0, 0, 0, 10) };
        var list = new StackPanel();
        var scroll = new ScrollViewer
        {
            Content = list,
            Height = 380,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Focusable = false,
        };

        var extensions = kind switch
        {
            PickKind.Exe => new[] { ".exe" },
            PickKind.Image => new[] { ".jpg", ".jpeg", ".png", ".bmp" },
            _ => Array.Empty<string>(),
        };

        void Choose(string path)
        {
            overlay.Close();
            result.TrySetResult(path);
        }

        void Add(string text, Action click) => list.Children.Add(Dialogs.MenuButton(text, click));

        void Show(string? dir)
        {
            list.Children.Clear();
            pathBox.Text = dir ?? "";
            scroll.ScrollToTop();

            if (dir is null)
            {
                foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
                {
                    var root = drive.RootDirectory.FullName;
                    Add("💽 " + root, () => Show(root));
                }
                var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                Add("🖥 Рабочий стол", () => Show(desktop));
            }
            else
            {
                if (kind == PickKind.Folder)
                    list.Children.Add(Dialogs.MenuButton("✓ Выбрать эту папку", () => Choose(dir), accent: true));
                Add("⬆ Назад", () => Show(Directory.GetParent(dir)?.FullName));
                try
                {
                    var options = new EnumerationOptions { IgnoreInaccessible = true };
                    foreach (var sub in Directory.GetDirectories(dir, "*", options).Order())
                        Add("📁 " + Path.GetFileName(sub), () => Show(sub));
                    foreach (var file in Directory.GetFiles(dir, "*", options).Order())
                        if (extensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
                            Add("📄 " + Path.GetFileName(file), () => Choose(file));
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    list.Children.Add(Dialogs.Note("Не удалось открыть папку: " + e.Message));
                }
            }

            list.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input,
                () => list.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)));
        }

        // Путь можно вставить вручную и нажать Enter.
        pathBox.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            var typed = pathBox.Text.Trim().Trim('"');
            if (File.Exists(typed) && extensions.Contains(Path.GetExtension(typed).ToLowerInvariant()))
                Choose(typed);
            else if (Directory.Exists(typed))
                Show(typed);
        };

        var panel = new StackPanel();
        panel.Children.Add(Dialogs.Note("Выберите в списке или вставьте путь и нажмите Enter."));
        panel.Children.Add(pathBox);
        panel.Children.Add(scroll);
        overlay.Open(title, panel, () => result.TrySetResult(null));
        Show(Directory.Exists(startDir) ? startDir : null);
        return result.Task;
    }
}
