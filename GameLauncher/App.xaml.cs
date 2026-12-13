using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Threading;
using GameLauncher.Services;
using GameLauncher.Services.Input;
using GameLauncher.ViewModels;
using GameLauncher.Views;

namespace GameLauncher;

public partial class App : Application
{
    private const string MutexName = "OneHub.SingleInstance";
    private const string ShowSignalName = "OneHub.Show";
    private DispatcherTimer? _coverRetry;

    private Mutex? _mutex;
    private EventWaitHandle? _showSignal;
    private TrayService? _tray;
    private GamepadService? _gamepad;
    private HotkeyService? _hotkey;
    private MainWindow? _window;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Команды установщика: выполнить и выйти, окно и трей не нужны.
        var steamOn = e.Args.Contains("--steam-guide-on");
        if (steamOn || e.Args.Contains("--steam-guide-off"))
        {
            Shutdown(SteamGuideButton.Run(steamOn));
            return;
        }

        // Вторая копия только просит первую показать окно.
        _mutex = new Mutex(true, MutexName, out var isFirst);
        if (!isFirst)
        {
            if (EventWaitHandle.TryOpenExisting(ShowSignalName, out var signal)) signal.Set();
            Shutdown();
            return;
        }

        var store = new LibraryStore();
        store.Load();
        DispatcherUnhandledException += (_, args) => OnError(store.DataDir, args);

        var covers = new CoverService(store.DataDir);
        var viewModel = new MainViewModel(store, covers);
        var window = new MainWindow(viewModel, store, covers);
        window.ExitRequested += ExitApp;
        _window = window;

        _showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSignalName);
        ThreadPool.RegisterWaitForSingleObject(_showSignal,
            (_, _) => Dispatcher.BeginInvoke(window.ShowLauncher), null, Timeout.Infinite, false);

        _tray = new TrayService(
            window.ShowLauncher,
            () => { window.ShowLauncher(); _ = window.FindGamesAsync(); },
            () => { window.ShowLauncher(); window.OpenSettings(); },
            ExitApp);

        _gamepad = new GamepadService
        {
            // Пока лаунчер на экране, хватает короткого нажатия.
            RequireHold = () => !window.IsActive && GameRunner.IsGameRunning(store.Games),
        };
        _gamepad.GuidePressed += window.Toggle;
        _gamepad.ButtonPressed += button =>
        {
            window.PadDevice = _gamepad.LastDevice;
            window.HandleGamepad(button);
        };
        _gamepad.Start();

        _hotkey = new HotkeyService(window);
        _hotkey.Pressed += window.Toggle;

        // Недостающие обложки докачиваются, как только появляется интернет.
        NetworkChange.NetworkAvailabilityChanged += (_, network) =>
        {
            if (network.IsAvailable) Dispatcher.BeginInvoke(() => _ = viewModel.LoadCoversAsync());
        };
        _coverRetry = new DispatcherTimer { Interval = TimeSpan.FromMinutes(10) };
        _coverRetry.Tick += (_, _) => _ = viewModel.LoadCoversAsync();
        _coverRetry.Start();

        if (!store.Settings.FirstRunDone)
        {
            if (!AutostartService.ChosenByInstaller) AutostartService.Set(true);
            store.Settings.FirstRunDone = true;
            store.Save();
            window.ShowLauncher();
            _ = window.FirstRunAsync();
        }
        else
        {
            AutostartService.RefreshPath();
            if (!e.Args.Contains("--background")) window.ShowLauncher();
            // Новые, перемещённые и удалённые игры; заодно догружаются недостающие обложки.
            _ = window.ScanInBackgroundAsync();
        }
    }

    private void OnError(string dataDir, DispatcherUnhandledExceptionEventArgs args)
    {
        // Фоновая программа не должна молча падать из-за одной ошибки.
        Directory.CreateDirectory(dataDir);
        File.AppendAllText(Path.Combine(dataDir, "errors.log"), $"{DateTime.Now:s} {args.Exception}\n");
        _window?.ShowError(args.Exception.Message);
        args.Handled = true;
    }

    private void ExitApp()
    {
        if (_window is not null) _window.AllowClose = true;
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _gamepad?.Stop();
        _hotkey?.Dispose();
        _tray?.Dispose();
        _showSignal?.Dispose();
        _mutex?.Dispose();
        base.OnExit(e);
    }
}
