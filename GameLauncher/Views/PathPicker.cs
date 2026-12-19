using System.Windows;
using Microsoft.Win32;

namespace GameLauncher.Views;

public enum PickKind { Folder, Exe, Image }

/// <summary>Выбор файла или папки через обычное окно Windows.</summary>
public static class PathPicker
{
    public static Task<string?> PickPathAsync(this OverlayHost overlay, string title, PickKind kind,
        string? startDir = null)
    {
        var owner = Application.Current?.MainWindow;
        var initial = Directory.Exists(startDir) ? startDir : null;
        string? path = null;

        if (kind == PickKind.Folder)
        {
            var dialog = new OpenFolderDialog { Title = title, InitialDirectory = initial ?? "" };
            if ((owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner)) == true) path = dialog.FolderName;
        }
        else
        {
            var dialog = new OpenFileDialog
            {
                Title = title,
                CheckFileExists = true,
                InitialDirectory = initial ?? "",
                Filter = kind == PickKind.Exe
                    ? "Программы (*.exe)|*.exe|Все файлы (*.*)|*.*"
                    : "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|Все файлы (*.*)|*.*",
            };
            if ((owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner)) == true) path = dialog.FileName;
        }

        return Task.FromResult<string?>(string.IsNullOrWhiteSpace(path) ? null : path);
    }
}
