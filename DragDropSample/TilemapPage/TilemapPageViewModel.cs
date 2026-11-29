using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace DragDropSample.ViewModels;

public partial class TilemapPageViewModel : PageViewModel
{
    public TileMap Palette { get; }

    public TileMap Level { get; } = new(16, 12);

    // Bound from the level's DraggedSlot, so the map draws the cell a drag came from as dragged
    [ObservableProperty]
    public partial object? DraggedCell { get; set; }

    public TilemapPageViewModel()
    {
        Title = "Tilemap";
        Description = "A level editor whose map draws its own cells. Drag a tile from the palette to paint a cell, drag a cell to move its tile (it swaps with what's there, and Ctrl copies), and drop a tile off the map to erase it. Buildings can't go on water.";

        var kinds = Enum.GetValues<TileKind>();
        Palette = new TileMap(1, kinds.Length);
        for (var i = 0; i < kinds.Length; i++)
            Palette[new TileCell(0, i)] = kinds[i];

        FillLevel();
    }

    private void FillLevel()
    {
        for (var row = 0; row < Level.Rows; row++)
        {
            for (var column = 0; column < Level.Columns; column++)
                Level[new TileCell(column, row)] = TileKind.Grass;
        }

        // A lake with a beach, a wood and a village
        for (var row = 6; row < 11; row++)
        {
            for (var column = 9; column < 15; column++)
            {
                var edge = row is 6 or 10 || column is 9 or 14;
                Level[new TileCell(column, row)] = edge ? TileKind.Sand : TileKind.Water;
            }
        }

        foreach (var (column, row) in new[] { (1, 1), (2, 1), (1, 2), (3, 2), (2, 3), (4, 1) })
            Level[new TileCell(column, row)] = TileKind.Tree;

        Level[new TileCell(6, 4)] = TileKind.House;
        Level[new TileCell(8, 3)] = TileKind.House;
        Level[new TileCell(7, 2)] = TileKind.Tower;
        Level[new TileCell(4, 8)] = TileKind.Rock;
        Level[new TileCell(5, 9)] = TileKind.Rock;
    }
}
