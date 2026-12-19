using System.Globalization;
using Microsoft.Win32;

namespace GameLauncher;

/// <summary>
/// Тексты интерфейса на русском и английском. Язык выбирает установщик (HKCU\Software\OneHub\Language);
/// без установщика берётся язык Windows: русский — русский, остальные — английский.
/// </summary>
public static class Strings
{
    public static bool IsRussian { get; private set; } = true;

    /// <summary>Для тестов: переключает язык без реестра.</summary>
    public static void Use(bool russian) => IsRussian = russian;

    /// <summary>Вызывается один раз при старте, до создания окон.</summary>
    public static void Init()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\OneHub");
        IsRussian = Resolve(key?.GetValue("Language") as string, CultureInfo.CurrentUICulture);
    }

    /// <summary>Выбор языка: сохранённый установщиком важнее языка Windows.</summary>
    public static bool Resolve(string? saved, CultureInfo windows) => saved?.ToLowerInvariant() switch
    {
        "ru" => true,
        "en" => false,
        _ => windows.TwoLetterISOLanguageName == "ru",
    };

    private static string T(string ru, string en) => IsRussian ? ru : en;

    // ---------- главное окно ----------
    public static string Library => T("Библиотека", "Library");
    public static string SearchHint => T("Поиск в библиотеке", "Search the library");
    public static string ViewTip => T("Вид", "View");
    public static string FilterAndSort => T("Фильтр и сортировка", "Filter and sort");
    public static string FindGames => T("Найти игры", "Find games");

    public static string EmptyLibrary => T(
        "Игр пока нет. Нажмите «Найти игры» справа вверху.",
        "No games yet. Click \"Find games\" in the top right.");
    public static string NothingFound => T(
        "Ничего не найдено. Измените запрос или фильтр.",
        "Nothing found. Change the search or filter.");
    public static string Searching => T("Ищу игры…", "Searching for games…");
    public static string LibraryStatus(int total, int added) => T(
        $"Игр в библиотеке: {total}, новых: {added}",
        $"Games in the library: {total}, new: {added}");
    public static string GameAdded(string name) => T("Игра добавлена: ", "Game added: ") + name;
    public static string GameRemoved(string name) => T("Удалено из библиотеки: ", "Removed from the library: ") + name;
    public static string CustomGames => T("Свои игры", "Custom games");

    // ---------- трей ----------
    public static string TrayOpen => T("Открыть", "Open");
    public static string TrayExit => T("Выход", "Exit");

    // ---------- подсказки внизу окна ----------
    public static string HintLaunch => T("запустить", "launch");
    public static string HintBack => T("назад", "back");
    public static string HintGameMenu => T("меню игры", "game menu");
    public static string HintSearch => T("поиск", "search");
    public static string HintFilter => T("фильтр", "filter");
    public static string HintFindGames => T("найти игры", "find games");
    public static string KeyRightClick => T("ПКМ", "RMB");

    // ---------- диалоги ----------
    public static string Error => T("Ошибка", "Error");
    public static string Understood => T("Понятно", "Got it");
    public static string Save => T("Сохранить", "Save");
    public static string XboxButton => T("Кнопка Xbox", "Xbox button");
    public static string GameBarHint => T(
        "Windows тоже реагирует на кнопку Xbox и открывает Game Bar. " +
        "Отключите это: Параметры → Игры → Game Bar → «Разрешить геймпаду открывать Game Bar».",
        "Windows also reacts to the Xbox button and opens Game Bar. " +
        "Turn it off: Settings → Gaming → Game Bar → \"Allow your controller to open Game Bar\".");
    public static string LaunchFailed(string name, string reason) => T(
        $"Не удалось запустить «{name}». {reason}",
        $"Could not launch \"{name}\". {reason}");
    public static string NoLaunchFile => T("Для игры не найден запускаемый файл.", "No launch file was found for the game.");
    public static string FileNotFound(string path) => T($"Файл не найден: {path}", $"File not found: {path}");
    public static string FolderNotFound => T("Папка игры не найдена.", "The game folder was not found.");

    // ---------- поиск игр ----------
    public static string AutoFind => T("Найти автоматически", "Find automatically");
    public static string PickFolder => T("Указать папку с играми", "Choose a games folder");
    public static string PickExe => T("Указать файл игры (.exe)", "Choose a game file (.exe)");
    public static string AddMinecraft => T("Добавить лаунчер Minecraft", "Add a Minecraft launcher");
    public static string GamesFolder => T("Папка с играми", "Games folder");
    public static string GameFile => T("Файл игры", "Game file");
    public static string NoNewGames => T("Новых игр нет", "No new games");
    public static string NoNewGamesText => T(
        "В этой папке не найдено новых запускаемых файлов.",
        "No new executable files were found in this folder.");
    public static string LauncherNotFound => T("Лаунчер не найден", "Launcher not found");
    public static string LauncherNotFoundText => T(
        "Установите лаунчер Minecraft или добавьте его через «Указать файл игры (.exe)».",
        "Install a Minecraft launcher or add it with \"Choose a game file (.exe)\".");
    public static string MinecraftLauncher => T("Лаунчер Minecraft", "Minecraft launcher");

    // ---------- меню игры ----------
    public static string Launch => T("Запустить", "Launch");
    public static string RemoveFavorite => T("Убрать из избранного", "Remove from favorites");
    public static string AddFavorite => T("Добавить в избранное", "Add to favorites");
    public static string Rename => T("Переименовать", "Rename");
    public static string ChooseOtherExe => T("Выбрать другой .exe", "Choose another .exe");
    public static string OpenFolder => T("Открыть папку", "Open folder");
    public static string ChangeCover => T("Сменить обложку", "Change cover");
    public static string Unhide => T("Вернуть из скрытых", "Unhide");
    public static string Hide => T("Скрыть", "Hide");
    public static string RemoveFromLibrary => T("Удалить из библиотеки", "Remove from library");
    public static string GameName => T("Название игры", "Game name");
    public static string LaunchFile => T("Запускаемый файл", "Launch file");
    public static string CoverImage => T("Картинка обложки", "Cover image");
    public static string ConfirmRemove(string name) => T($"Удалить «{name}» из библиотеки?", $"Remove \"{name}\" from the library?");
    public static string Remove => T("Удалить", "Remove");
    public static string Cancel => T("Отмена", "Cancel");

    // ---------- вид, фильтр, сортировка ----------
    public static string LargeGrid => T("Крупная сетка", "Large grid");
    public static string MediumGrid => T("Средняя сетка", "Medium grid");
    public static string SmallGrid => T("Мелкая сетка", "Small grid");
    public static string SourceNote => T("Источник (ничего не отмечено — показаны все)", "Source (nothing ticked — all are shown)");
    public static string FromFolders => T("Из своих папок", "From your folders");
    public static string AddedFiles => T("Добавленные файлы", "Added files");
    public static string Show => T("Показывать", "Show");
    public static string FavoritesOnly => T("Только избранное", "Favorites only");
    public static string HiddenGames => T("Скрытые игры", "Hidden games");
    public static string Sorting => T("Сортировка", "Sort by");
    public static string ByName => T("По названию", "Name");
    public static string RecentlyPlayed => T("Недавно запущенные", "Recently played");
    public static string RecentlyAdded => T("Недавно добавленные", "Recently added");
    public static string ResetFilter => T("Сбросить фильтр", "Reset filter");

    // ---------- окна выбора файлов ----------
    public static string ExeFilter => T("Программы (*.exe)|*.exe|Все файлы (*.*)|*.*", "Programs (*.exe)|*.exe|All files (*.*)|*.*");
    public static string ImageFilter => T(
        "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|Все файлы (*.*)|*.*",
        "Images (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|All files (*.*)|*.*");
}
