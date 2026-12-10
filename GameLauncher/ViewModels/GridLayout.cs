using GameLauncher.Models;

namespace GameLauncher.ViewModels;

public static class GridLayout
{
    /// <summary>Отступ вокруг постера внутри ячейки (с каждой стороны).</summary>
    public const double CellPadding = 8;

    public static int Columns(double width, GridSize size) => size switch
    {
        GridSize.Large => Math.Clamp((int)(width / 200), 2, 6),
        GridSize.Small => Math.Clamp((int)(width / 110), 3, 12),
        _ => Math.Clamp((int)(width / 150), 2, 8),
    };

    public static (double Width, double Height) CellSize(double width, GridSize size)
    {
        var cell = Math.Floor(width / Columns(width, size));
        // Постер 3:4.
        return (cell, (cell - 2 * CellPadding) * 4 / 3 + 2 * CellPadding);
    }
}
