using System;

namespace DragDropSample.ViewModels;

public enum TileKind
{
    Grass,
    Sand,
    Water,
    Tree,
    Rock,
    House,
    Tower
}

public static class TileKinds
{
    public static bool IsBuilding(this TileKind kind) => kind is TileKind.House or TileKind.Tower;
}

/// <summary>
/// A place on a <see cref="TileMap"/>; the slot the tilemap's drag and drop operations resolve.
/// </summary>
public readonly record struct TileCell(int Column, int Row);

/// <summary>
/// A grid of tiles, where an empty cell holds null. Raises <see cref="Changed"/> after any cell changes.
/// </summary>
public sealed class TileMap(int columns, int rows)
{
    private readonly TileKind?[] _cells = new TileKind?[columns * rows];

    public int Columns { get; } = columns;

    public int Rows { get; } = rows;

    public TileKind? this[TileCell cell]
    {
        get => _cells[IndexOf(cell)];
        set
        {
            _cells[IndexOf(cell)] = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? Changed;

    public bool Contains(TileCell cell) => cell.Column >= 0 && cell.Column < Columns && cell.Row >= 0 && cell.Row < Rows;

    private int IndexOf(TileCell cell)
    {
        if (!Contains(cell))
            throw new ArgumentOutOfRangeException(nameof(cell), cell, null);

        return cell.Row * Columns + cell.Column;
    }
}
