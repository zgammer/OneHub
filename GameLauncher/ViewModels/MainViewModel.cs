using System.Collections.ObjectModel;
using GameLauncher.Services;
using GameLauncher.Services.Scanning;

namespace GameLauncher.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly LibraryStore _store;
    private readonly CoverService _covers;
    private readonly Dictionary<string, GameViewModel> _cache = new();
    private string _search = "";
    private string _status = "";
    private double _cardWidth = 160;
    private double _cardHeight = 210;
    private bool _scanning;
    private bool _loadingCovers;
    private bool _coversRequestedAgain;

    public MainViewModel(LibraryStore store, CoverService covers)
    {
        _store = store;
        _covers = covers;
        Refresh();
    }

    public ObservableCollection<GameViewModel> Games { get; } = new();

    public string Search
    {
        get => _search;
        set { Set(ref _search, value); Refresh(); }
    }

    public string Status { get => _status; set => Set(ref _status, value); }
    public double CardWidth { get => _cardWidth; set => Set(ref _cardWidth, value); }
    public double CardHeight { get => _cardHeight; set => Set(ref _cardHeight, value); }

    public int FilterCount => LibraryQuery.ActiveFilterCount(_store.Settings);
    public bool HasFilters => FilterCount > 0;
    public bool IsEmpty => Games.Count == 0;

    public string EmptyText => _store.Games.Count == 0
        ? "Игр пока нет. Нажмите «Найти игры» справа вверху."
        : "Ничего не найдено. Измените запрос или фильтр.";

    /// <summary>Пока окно скрыто, список не строится и обложки не держатся в памяти.</summary>
    public bool Suspended { get; private set; }

    public void Suspend()
    {
        Suspended = true;
        Games.Clear();
        foreach (var vm in _cache.Values) vm.ReleaseCover();
    }

    public void Resume()
    {
        Suspended = false;
        Refresh();
    }

    public void Refresh()
    {
        if (Suspended) return;
        var wanted = LibraryQuery.Apply(_store.Games, _store.Settings, Search).ToList();
        Games.Clear();
        foreach (var game in wanted)
        {
            if (!_cache.TryGetValue(game.Id, out var vm) || vm.Game != game)
                _cache[game.Id] = vm = new GameViewModel(game);
            vm.Refresh();
            Games.Add(vm);
        }
        Raise(nameof(FilterCount));
        Raise(nameof(HasFilters));
        Raise(nameof(IsEmpty));
        Raise(nameof(EmptyText));
    }

    /// <returns>Число новых игр или null, если поиск уже идёт.</returns>
    public async Task<int?> ScanAsync()
    {
        if (_scanning) return null;
        _scanning = true;
        try
        {
            Status = "Ищу игры…";
            var folders = _store.Settings.Folders.ToList();
            var removed = _store.Settings.RemovedIds;
            var found = (await Task.Run(() => LibraryScanner.ScanAll(folders)))
                .Where(g => !removed.Contains(g.Id)).ToList();
            var added = LibraryScanner.Merge(_store.Games, found, DateTime.Now);
            _store.Save();
            Refresh();
            Status = $"Игр в библиотеке: {_store.Games.Count}, новых: {added}";
            _ = LoadCoversAsync();
            return added;
        }
        finally
        {
            _scanning = false;
        }
    }

    /// <summary>Скачивает обложки тем играм, у которых их ещё нет.</summary>
    public async Task LoadCoversAsync()
    {
        if (_loadingCovers)
        {
            _coversRequestedAgain = true;
            return;
        }
        _loadingCovers = true;
        try
        {
            do
            {
                _coversRequestedAgain = false;
                foreach (var game in _store.Games.ToList())
                {
                    if (!await _covers.FetchAsync(game, _store.Settings.SteamGridDbKey)) continue;
                    _store.Save();
                    if (_cache.TryGetValue(game.Id, out var vm)) vm.Refresh();
                }
            } while (_coversRequestedAgain);
        }
        finally
        {
            _loadingCovers = false;
        }
    }
}
