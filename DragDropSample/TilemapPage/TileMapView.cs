using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.VisualTree;
using DragDropSample.ViewModels;
using System;

namespace DragDropSample.Views;

/// <summary>
/// Draws a <see cref="TileMap"/> itself, one square per cell with no child control per cell, and dims <see cref="DraggedCell"/>.
/// </summary>
public class TileMapView : Control
{
    public static readonly StyledProperty<TileMap?> MapProperty =
        AvaloniaProperty.Register<TileMapView, TileMap?>(nameof(Map));

    public static readonly StyledProperty<object?> DraggedCellProperty =
        AvaloniaProperty.Register<TileMapView, object?>(nameof(DraggedCell));

    public static readonly StyledProperty<double> CellSizeProperty =
        AvaloniaProperty.Register<TileMapView, double>(nameof(CellSize), 32);

    private static readonly IPen GridPen = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromArgb(0x30, 0, 0, 0)));

    static TileMapView()
    {
        AffectsMeasure<TileMapView>(MapProperty, CellSizeProperty);
        AffectsRender<TileMapView>(MapProperty, DraggedCellProperty, CellSizeProperty);
    }

    public TileMap? Map
    {
        get => GetValue(MapProperty);
        set => SetValue(MapProperty, value);
    }

    /// <summary>
    /// The <see cref="TileCell"/> a running drag came from, drawn faded; null when none.
    /// </summary>
    public object? DraggedCell
    {
        get => GetValue(DraggedCellProperty);
        set => SetValue(DraggedCellProperty, value);
    }

    public double CellSize
    {
        get => GetValue(CellSizeProperty);
        set => SetValue(CellSizeProperty, value);
    }

    public TileCell? CellAt(Point point)
    {
        if (Map is not { } map)
            return null;

        var cell = new TileCell((int)Math.Floor(point.X / CellSize), (int)Math.Floor(point.Y / CellSize));
        return map.Contains(cell) ? cell : null;
    }

    public Rect CellBounds(TileCell cell) => new(cell.Column * CellSize, cell.Row * CellSize, CellSize, CellSize);

    protected override Size MeasureOverride(Size availableSize) =>
        Map is { } map ? new Size(map.Columns * CellSize, map.Rows * CellSize) : default;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (Map is { } map)
            map.Changed += OnMapChanged;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (Map is { } map)
            map.Changed -= OnMapChanged;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property != MapProperty || !this.IsAttachedToVisualTree())
            return;

        if (change.GetOldValue<TileMap?>() is { } oldMap)
            oldMap.Changed -= OnMapChanged;
        if (change.GetNewValue<TileMap?>() is { } newMap)
            newMap.Changed += OnMapChanged;
    }

    private void OnMapChanged(object? sender, EventArgs e) => InvalidateVisual();

    public override void Render(DrawingContext context)
    {
        if (Map is not { } map)
            return;

        for (var row = 0; row < map.Rows; row++)
        {
            for (var column = 0; column < map.Columns; column++)
            {
                var cell = new TileCell(column, row);
                var bounds = CellBounds(cell);
                if (Equals(DraggedCell, cell))
                {
                    using (context.PushOpacity(0.35))
                        TileArt.Draw(context, map[cell], bounds);
                }
                else
                {
                    TileArt.Draw(context, map[cell], bounds);
                }

                context.DrawRectangle(null, GridPen, bounds.Deflate(0.5));
            }
        }
    }
}
