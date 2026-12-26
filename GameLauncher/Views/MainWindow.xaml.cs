using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using GameLauncher.Models;
using GameLauncher.Services;
using GameLauncher.Services.Input;
using GameLauncher.ViewModels;

namespace GameLauncher.Views;

/// <summary>Окно и управление. Действия с играми и диалоги — в MainWindow.Actions.cs.</summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly LibraryStore _store;
    private readonly CoverService _covers;
    private readonly OverlayHost _overlay;

    private InputKind _device = InputKind.Xbox;

    // Опрос геймпадов понемногу набирает память, поэтому в трее она периодически очищается.
    private readonly DispatcherTimer _trimTimer = new() { Interval = TimeSpan.FromMinutes(2) };

    /// <summary>Какой геймпад использовать для подсказок, пока рука не легла на клавиатуру.</summary>
    public InputKind PadDevice { get; set; } = InputKind.Xbox;

    public bool AllowClose { get; set; }

    public MainWindow(MainViewModel vm, LibraryStore store, CoverService covers)
    {
        InitializeComponent();
        _vm = vm;
        _store = store;
        _covers = covers;
        DataContext = vm;

        _overlay = new OverlayHost(OverlayRoot, OverlayTitle, OverlayContent);
        _overlay.Closed += () => Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (!_overlay.IsOpen) FocusGrid();
        });

        OverlayRoot.MouseLeftButtonDown += (_, args) =>
        {
            if (args.OriginalSource == OverlayRoot && _overlay.ClosesOnOutsideClick) _overlay.Cancel();
        };

        _vm.Suspend(); // окно ещё не показано
        _trimTimer.Tick += (_, _) => MemoryTrimmer.Trim();
        _trimTimer.Start();
        IsVisibleChanged += (_, args) => OnVisibilityChanged((bool)args.NewValue);

        PreviewKeyDown += OnKeyDown;
        // Подсказки следуют за тем, чем пользователь управляет прямо сейчас.
        PreviewKeyDown += (_, _) => SetDevice(InputKind.Keyboard);
        PreviewMouseDown += (_, _) => SetDevice(InputKind.Keyboard);
        Loaded += (_, _) => InputHints.Fill(HintsPanel, _device);
        StateChanged += (_, _) => UpdateMargin();
        SourceInitialized += (_, _) =>
        {
            WindowService.RoundCorners(this);
            WindowService.HideFromAltTab(this);
            UpdateMargin();
        };
    }

    private void SetDevice(InputKind device)
    {
        if (device == _device) return;
        _device = device;
        InputHints.Fill(HintsPanel, device);
    }

    // ---------- показ и скрытие ----------

    private string? _selectedBeforeHide;

    private void OnVisibilityChanged(bool visible)
    {
        if (visible)
        {
            _trimTimer.Stop();
            _vm.Resume();
            var index = _vm.Games.ToList().FindIndex(g => g.Game.Id == _selectedBeforeHide);
            if (index >= 0) GameList.SelectedIndex = index;
            return;
        }

        _selectedBeforeHide = SelectedGame?.Game.Id;
        _vm.Suspend();
        _trimTimer.Start();
        // Когда сборка мусора и очистка пройдут после закрытия окна, картинки уже не нужны.
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, MemoryTrimmer.Trim);
    }

    public void ShowLauncher()
    {
        WindowService.BringToFront(this);
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (!_overlay.IsOpen) FocusGrid();
        });
    }

    public void HideLauncher()
    {
        WindowService.ReturnToPrevious();
        Hide();
    }

    public void Toggle()
    {
        if (IsVisible && IsActive) HideLauncher();
        else ShowLauncher();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // Alt+F4 только прячет окно; программа продолжает работать в трее.
        if (!AllowClose)
        {
            e.Cancel = true;
            HideLauncher();
        }
        base.OnClosing(e);
    }

    private void UpdateMargin() =>
        // Развёрнутое окно без рамки выходит за края экрана на несколько пикселей.
        Root.Margin = new Thickness(WindowState == WindowState.Maximized ? 7 : 0);

    // ---------- сетка ----------

    private double GridWidth => Math.Max(GameList.ActualWidth - 40, 300);

    private int Columns => GridLayout.Columns(GridWidth, _store.Settings.Grid);

    private void GameList_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateCardSize();

    private void UpdateCardSize() =>
        (_vm.CardWidth, _vm.CardHeight) = GridLayout.CellSize(GridWidth, _store.Settings.Grid);

    private void FocusGrid()
    {
        if (_vm.Games.Count == 0) ScanButton.Focus();
        else Select(Math.Max(GameList.SelectedIndex, 0));
    }

    private void Select(int index)
    {
        GameList.SelectedIndex = index;
        GameList.ScrollIntoView(GameList.SelectedItem);
        GameList.UpdateLayout();
        (GameList.ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem)?.Focus();
    }

    private void MoveSelection(int dx, int dy)
    {
        var count = _vm.Games.Count;
        if (count == 0) return;
        var current = GameList.SelectedIndex;
        if (current < 0)
        {
            Select(0);
            return;
        }

        var columns = Columns;
        if (dy < 0 && current < columns)
        {
            ScanButton.Focus();
            return;
        }

        var next = current + dx + dy * columns;
        // Вниз из предпоследнего ряда в неполный последний.
        if (dy > 0 && next >= count && current / columns < (count - 1) / columns) next = count - 1;
        if (next >= 0 && next < count) Select(next);
    }

    private GameViewModel? SelectedGame => GameList.SelectedItem as GameViewModel;

    private void Card_MouseEnter(object sender, MouseEventArgs e) => ((ListBoxItem)sender).IsSelected = true;

    // Игра запускается, только если кнопку нажали и отпустили на одной карточке. Иначе двойной клик
    // в окне выбора файла (оно закрывается на нажатии) запускал игру под курсором при отпускании.
    private object? _pressedCard;

    private void Card_MouseDown(object sender, MouseButtonEventArgs e) => _pressedCard = sender;

    private void Card_Click(object sender, MouseButtonEventArgs e)
    {
        var pressed = _pressedCard;
        _pressedCard = null;
        if (!ReferenceEquals(pressed, sender)) return;
        if (((ListBoxItem)sender).DataContext is GameViewModel game) Launch(game);
    }

    private async void Card_RightClick(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (((ListBoxItem)sender).DataContext is GameViewModel game) await CardMenuAsync(game);
    }

    // ---------- клавиатура ----------

    private async void OnKeyDown(object sender, KeyEventArgs e)
    {
        var focused = Keyboard.FocusedElement;

        if (_overlay.IsOpen)
        {
            switch (e.Key)
            {
                case Key.Escape:
                    _overlay.Cancel();
                    break;
                case Key.Up:
                    FocusNavigator.Move(FocusNavigationDirection.Previous);
                    break;
                case Key.Down:
                    FocusNavigator.Move(FocusNavigationDirection.Next);
                    break;
                case Key.Enter when focused is CheckBox or RadioButton:
                    FocusNavigator.Activate();
                    break;
                default:
                    return;
            }
            e.Handled = true;
            return;
        }

        var inGrid = GameList.IsKeyboardFocusWithin;
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            SearchBox.Focus();
            SearchBox.SelectAll();
        }
        else if (e.Key == Key.F5)
        {
            e.Handled = true;
            await FindGamesAsync();
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            if (inGrid) HideLauncher();
            else
            {
                _vm.Search = "";
                FocusGrid();
            }
        }
        else if (inGrid)
        {
            e.Handled = true;
            switch (e.Key)
            {
                case Key.Left: MoveSelection(-1, 0); break;
                case Key.Right: MoveSelection(1, 0); break;
                case Key.Up: MoveSelection(0, -1); break;
                case Key.Down: MoveSelection(0, 1); break;
                case Key.Enter when SelectedGame is { } game: Launch(game); break;
                case Key.Apps when SelectedGame is { } game: await CardMenuAsync(game); break;
                default: e.Handled = false; break;
            }
        }
        else if (e.Key == Key.Down || (e.Key == Key.Enter && focused == SearchBox))
        {
            e.Handled = true;
            FocusGrid();
        }
    }

    // ---------- джойстик ----------

    public async void HandleGamepad(PadButton button)
    {
        // В фоне кнопки принадлежат игре, а не лаунчеру.
        if (!IsVisible || !IsActive) return;
        SetDevice(PadDevice);

        if (_overlay.IsOpen)
        {
            switch (button)
            {
                case PadButton.A: FocusNavigator.Activate(); break;
                case PadButton.B: _overlay.Cancel(); break;
                case PadButton.Up: FocusNavigator.Move(FocusNavigationDirection.Previous); break;
                case PadButton.Down: FocusNavigator.Move(FocusNavigationDirection.Next); break;
                case PadButton.Left: FocusNavigator.Move(FocusNavigationDirection.Left); break;
                case PadButton.Right: FocusNavigator.Move(FocusNavigationDirection.Right); break;
            }
            return;
        }

        var inGrid = GameList.IsKeyboardFocusWithin;
        switch (button)
        {
            case PadButton.A when inGrid:
                if (SelectedGame is { } game) Launch(game);
                break;
            case PadButton.A:
                FocusNavigator.Activate();
                break;
            case PadButton.B when inGrid:
                HideLauncher();
                break;
            case PadButton.B:
                FocusGrid();
                break;
            case PadButton.Menu when SelectedGame is { } selected:
                await CardMenuAsync(selected);
                break;
            case PadButton.View:
                await FindGamesAsync();
                break;
            case PadButton.Y:
                SearchBox.Focus();
                SearchBox.SelectAll();
                FocusNavigator.OpenOnScreenKeyboard();
                break;
            case PadButton.X:
                OpenFilter();
                break;
            case PadButton.LB:
                MoveToolbar(-1);
                break;
            case PadButton.RB:
                MoveToolbar(1);
                break;
            case PadButton.Up:
                if (inGrid) MoveSelection(0, -1);
                break;
            case PadButton.Down:
                if (inGrid) MoveSelection(0, 1);
                else FocusGrid();
                break;
            case PadButton.Left:
                if (inGrid) MoveSelection(-1, 0);
                else MoveToolbar(-1);
                break;
            case PadButton.Right:
                if (inGrid) MoveSelection(1, 0);
                else MoveToolbar(1);
                break;
        }
    }

    private void MoveToolbar(int step)
    {
        Control[] items = { SearchBox, ViewButton, FilterButton, ScanButton };
        var current = Array.FindIndex(items, i => i.IsKeyboardFocused);
        var next = current < 0 ? (step > 0 ? 0 : items.Length - 1) : (current + step + items.Length) % items.Length;
        items[next].Focus();
    }
}
