using System.Windows.Media;
using System.Windows.Media.Imaging;
using GameLauncher.Models;
using GameLauncher.Services;

namespace GameLauncher.ViewModels;

public sealed class GameViewModel(Game game) : ObservableObject
{
    private ImageSource? _cover;
    private string? _loadedPath;

    public Game Game { get; } = game;
    public string Name => Game.DisplayName;
    public bool Favorite => Game.Favorite;
    public double Opacity => Game.Hidden ? 0.45 : 1;
    public StoreKind Badge => StoreBadge.Detect(Game.InstallDir);

    public string SourceName => Game.Source switch
    {
        GameSource.Steam => "Steam",
        GameSource.Epic => "Epic Games",
        GameSource.Gog => "GOG",
        _ => Strings.CustomGames,
    };

    public ImageSource? Cover
    {
        get
        {
            if (_loadedPath != Game.CoverPath)
            {
                _loadedPath = Game.CoverPath;
                _cover = Load(_loadedPath);
            }
            return _cover;
        }
    }

    public void Refresh() => Raise(string.Empty);

    /// <summary>Выгружает картинку из памяти; при следующем показе она прочитается с диска.</summary>
    public void ReleaseCover()
    {
        _cover = null;
        _loadedPath = null;
    }

    private static ImageSource? Load(string? path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 480; // экономим память в фоне
            image.UriSource = new Uri(path);
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception e) when (e is NotSupportedException or IOException or FileFormatException)
        {
            return null;
        }
    }
}
