using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using GameLauncher.Models;
using GameLauncher.Services.Scanning;

namespace GameLauncher.Services;

/// <summary>Запускает игры и проверяет, идёт ли сейчас какая-нибудь из них.</summary>
public static class GameRunner
{
    [DllImport("kernel32.dll")]
    private static extern IntPtr OpenProcess(uint access, bool inherit, int processId);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder name, ref int size);

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int state);

    private const uint QueryLimitedInformation = 0x1000;
    private const int RunningD3DFullScreen = 3;

    public static void Launch(Game game)
    {
        // Выбранный вручную .exe важнее всего. Игры Epic запускаем через Epic, даже если они
        // добавлены как «своя папка», иначе пропадают сохранения и язык.
        var target = game.ExeOverride ?? EpicLibrary.Find(game.InstallDir)?.LaunchUri
                     ?? game.LaunchUri ?? game.ExePath
                     ?? throw new FileNotFoundException("Для игры не найден запускаемый файл.");
        var start = new ProcessStartInfo(target) { UseShellExecute = true };
        if (File.Exists(target))
            start.WorkingDirectory = Path.GetDirectoryName(target)!;
        else if (!target.Contains("://") && !target.StartsWith("shell:"))
            throw new FileNotFoundException($"Файл не найден: {target}");
        Process.Start(start)?.Dispose();
    }

    public static bool IsGameRunning(IReadOnlyCollection<Game> games)
    {
        if (SHQueryUserNotificationState(out var state) == 0 && state == RunningD3DFullScreen)
            return true;

        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var folders = new List<string>();
        foreach (var game in games)
        {
            if (game.ExeOverride is { } custom) files.Add(custom);
            if (game.ExePath is { } exe) files.Add(exe);
            // У отдельно добавленного файла папка может быть общей (например, «Загрузки»).
            if (game.Source != GameSource.File && game.InstallDir.Length > 3)
                folders.Add(Path.TrimEndingDirectorySeparator(Path.GetFullPath(game.InstallDir))
                            + Path.DirectorySeparatorChar);
        }

        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (ImagePath(process.Id) is not { } path || path == Environment.ProcessPath) continue;
                if (files.Contains(path) ||
                    folders.Any(f => path.StartsWith(f, StringComparison.OrdinalIgnoreCase)))
                    return true;
            }
        }
        return false;
    }

    private static string? ImagePath(int processId)
    {
        var handle = OpenProcess(QueryLimitedInformation, false, processId);
        if (handle == IntPtr.Zero) return null;
        try
        {
            var buffer = new StringBuilder(1024);
            var size = buffer.Capacity;
            return QueryFullProcessImageName(handle, 0, buffer, ref size) ? buffer.ToString() : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }
}
