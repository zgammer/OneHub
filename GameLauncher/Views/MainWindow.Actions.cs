using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GameLauncher.Models;
using GameLauncher.Services;
using GameLauncher.Services.Scanning;
using GameLauncher.ViewModels;

namespace GameLauncher.Views;

public partial class MainWindow
{
    private const string GameBarHint =
        "Windows тоже реагирует на кнопку Xbox и открывает Game Bar. " +
        "Отключите это: Параметры → Игры → Game Bar → «Разрешить геймпаду открывать Game Bar».";

    public void ShowError(string message) => _ = _overlay.MessageAsync("Ошибка", message);

    public async Task FirstRunAsync()
    {
        await _vm.ScanAsync();
        FocusGrid();
        await _overlay.MessageAsync("Кнопка Xbox", GameBarHint);
    }

    /// <summary>Поиск при запуске программы: не мешает и не сбивает выбранную игру.</summary>
    public async Task ScanInBackgroundAsync()
    {
        var selected = SelectedGame?.Game.Id;
        await _vm.ScanAsync();
        if (!IsVisible) MemoryTrimmer.Trim();
        if (!IsVisible || _overlay.IsOpen || SearchBox.IsKeyboardFocused) return;
        var index = _vm.Games.ToList().FindIndex(g => g.Game.Id == selected);
        if (index >= 0) Select(index);
        else FocusGrid();
    }

    // ---------- запуск ----------

    private void Launch(GameViewModel item)
    {
        try
        {
            GameRunner.Launch(item.Game);
        }
        catch (Exception e) when (e is Win32Exception or FileNotFoundException or InvalidOperationException)
        {
            ShowError($"Не удалось запустить «{item.Name}». {e.Message}");
            return;
        }
        item.Game.LastPlayed = DateTime.Now;
        _store.Save();
        Hide();
        if (_store.Settings.Sort == SortMode.RecentlyPlayed) _vm.Refresh();
    }

    // ---------- поиск игр ----------

    private async void Scan_Click(object sender, RoutedEventArgs e) => await FindGamesAsync();

    public async Task FindGamesAsync()
    {
        var choice = await _overlay.MenuAsync("Найти игры",
            "Найти автоматически", "Указать папку с играми", "Указать файл игры (.exe)");

        if (choice == 0)
        {
            await _vm.ScanAsync();
            FocusGrid();
        }
        else if (choice == 1)
        {
            var folder = await _overlay.PickPathAsync("Папка с играми", PickKind.Folder);
            if (folder is null) return;
            if (!_store.Settings.Folders.Contains(folder, StringComparer.OrdinalIgnoreCase))
                _store.Settings.Folders.Add(folder);
            _store.Save();
            if (await _vm.ScanAsync() == 0)
                await _overlay.MessageAsync("Новых игр нет", "В этой папке не найдено новых запускаемых файлов.");
            else
                FocusGrid();
        }
        else if (choice == 2)
        {
            var file = await _overlay.PickPathAsync("Файл игры", PickKind.Exe);
            if (file is null) return;
            AddFile(file);
        }
    }

    private void AddFile(string path)
    {
        var game = FolderScanner.FromFile(path);
        var existing = _store.Games.FirstOrDefault(g => g.Id == game.Id);
        if (existing is null)
        {
            game.AddedAt = DateTime.Now;
            _store.Games.Add(game);
        }
        else
        {
            existing.Hidden = false;
        }
        _store.Save();
        _vm.Refresh();
        _vm.Status = "Игра добавлена: " + (existing ?? game).DisplayName;
        _ = _vm.LoadCoversAsync();
    }

    // ---------- меню игры ----------

    private async Task CardMenuAsync(GameViewModel item)
    {
        var game = item.Game;
        var choice = await _overlay.MenuAsync(item.Name,
            "Запустить",
            game.Favorite ? "Убрать из избранного" : "Добавить в избранное",
            "Переименовать",
            "Выбрать другой .exe",
            "Открыть папку",
            "Сменить обложку",
            game.Hidden ? "Вернуть из скрытых" : "Скрыть");

        switch (choice)
        {
            case 0:
                Launch(item);
                return;
            case 1:
                game.Favorite = !game.Favorite;
                break;
            case 2:
                var name = await _overlay.PromptAsync("Название игры", game.DisplayName);
                if (name is null) return;
                game.CustomName = name.Length == 0 || name == game.Name ? null : name;
                break;
            case 3:
                var exe = await _overlay.PickPathAsync("Запускаемый файл", PickKind.Exe, game.InstallDir);
                if (exe is null) return;
                game.ExeOverride = exe;
                break;
            case 4:
                OpenFolder(game);
                return;
            case 5:
                var image = await _overlay.PickPathAsync("Картинка обложки", PickKind.Image);
                if (image is null) return;
                await _covers.SetCustomAsync(game, image);
                break;
            case 6:
                game.Hidden = !game.Hidden;
                break;
            default:
                return;
        }

        _store.Save();
        _vm.Refresh();
        var index = _vm.Games.IndexOf(item);
        if (index >= 0) Select(index);
        else FocusGrid();
    }

    private void OpenFolder(Game game)
    {
        var folder = game.ExeOverride is { } exe ? Path.GetDirectoryName(exe) : game.InstallDir;
        if (Directory.Exists(folder))
            Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true })?.Dispose();
        else
            ShowError("Папка игры не найдена.");
    }

    // ---------- вид и фильтр ----------

    private async void View_Click(object sender, RoutedEventArgs e)
    {
        var choice = await _overlay.ChoiceAsync("Вид", (int)_store.Settings.Grid,
            "Крупная сетка", "Средняя сетка", "Мелкая сетка");
        if (choice < 0) return;
        _store.Settings.Grid = (GridSize)choice;
        _store.Save();
        UpdateCardSize();
    }

    private void Filter_Click(object sender, RoutedEventArgs e) => OpenFilter();

    private void OpenFilter()
    {
        var settings = _store.Settings;
        var panel = new StackPanel();

        void Apply()
        {
            _store.Save();
            _vm.Refresh();
        }

        void Check(string text, bool value, Action<bool> set)
        {
            var box = new CheckBox { Content = text, IsChecked = value };
            box.Checked += (_, _) => { set(true); Apply(); };
            box.Unchecked += (_, _) => { set(false); Apply(); };
            panel.Children.Add(box);
        }

        void Sort(string text, SortMode mode)
        {
            var radio = new RadioButton { Content = text, IsChecked = settings.Sort == mode, GroupName = "sort" };
            radio.Checked += (_, _) => { settings.Sort = mode; Apply(); };
            panel.Children.Add(radio);
        }

        panel.Children.Add(Dialogs.Note("Источник (ничего не отмечено — показаны все)"));
        foreach (var (source, text) in new[]
                 {
                     (GameSource.Steam, "Steam"), (GameSource.Epic, "Epic Games"), (GameSource.Gog, "GOG"),
                     (GameSource.Folder, "Из своих папок"), (GameSource.File, "Добавленные файлы"),
                 })
            Check(text, settings.Sources.Contains(source),
                on => { if (on) settings.Sources.Add(source); else settings.Sources.Remove(source); });

        panel.Children.Add(Dialogs.Note("Показывать"));
        Check("Только избранное", settings.FavoritesOnly, on => settings.FavoritesOnly = on);
        Check("Скрытые игры", settings.ShowHidden, on => settings.ShowHidden = on);

        panel.Children.Add(Dialogs.Note("Сортировка"));
        Sort("По названию", SortMode.Name);
        Sort("Недавно запущенные", SortMode.RecentlyPlayed);
        Sort("Недавно добавленные", SortMode.RecentlyAdded);

        var reset = Dialogs.MenuButton("Сбросить фильтр", () =>
        {
            settings.Sources.Clear();
            settings.FavoritesOnly = false;
            settings.ShowHidden = false;
            Apply();
            OpenFilter();
        });
        reset.Style = (Style)FindResource("DangerButton");
        panel.Children.Add(reset);
        _overlay.Open("Фильтр и сортировка", panel);
        // Кнопки «Готово» нет: мышью панель закрывается щелчком мимо неё.
        _overlay.ClosesOnOutsideClick = true;
    }

    // ---------- настройки ----------

    public void OpenSettings()
    {
        var settings = _store.Settings;
        var panel = new StackPanel();

        var autostart = new CheckBox
        {
            Content = "Запускать вместе с Windows",
            IsChecked = AutostartService.IsEnabled,
        };
        autostart.Checked += (_, _) => AutostartService.Set(true);
        autostart.Unchecked += (_, _) => AutostartService.Set(false);
        panel.Children.Add(autostart);

        panel.Children.Add(Dialogs.Note(
            "Ключ SteamGridDB — нужен для обложек игр не из Steam (steamgriddb.com → Preferences → API)."));
        var key = new TextBox { Text = settings.SteamGridDbKey, Margin = new Thickness(0, 0, 0, 6) };
        key.LostKeyboardFocus += (_, _) =>
        {
            if (settings.SteamGridDbKey == key.Text.Trim()) return;
            settings.SteamGridDbKey = key.Text.Trim();
            _store.Save();
            _ = _vm.LoadCoversAsync();
        };
        panel.Children.Add(key);

        if (settings.Folders.Count > 0)
            panel.Children.Add(Dialogs.Note("Папки с играми (нажмите, чтобы убрать из поиска)"));
        foreach (var folder in settings.Folders.ToList())
            panel.Children.Add(Dialogs.MenuButton("✕ " + folder, () =>
            {
                settings.Folders.Remove(folder);
                _store.Save();
                OpenSettings();
            }));

        panel.Children.Add(Dialogs.Note(GameBarHint));
        panel.Children.Add(Dialogs.MenuButton("Открыть настройки Game Bar", () =>
            Process.Start(new ProcessStartInfo("ms-settings:gaming-gamebar") { UseShellExecute = true })?.Dispose()));

        panel.Children.Add(Dialogs.MenuButton("Выйти из программы", () => ExitRequested?.Invoke()));
        panel.Children.Add(Dialogs.MenuButton("Готово", () =>
        {
            // Снятие фокуса сохраняет ключ, если он ещё в поле ввода.
            Keyboard.ClearFocus();
            _overlay.Close();
        }, accent: true));
        _overlay.Open("Настройки", panel);
    }
}
