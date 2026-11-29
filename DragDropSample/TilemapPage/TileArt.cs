using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using DragDropSample.ViewModels;

namespace DragDropSample.Views;

/// <summary>
/// Draws one tile into a cell from simple shapes: its ground, then its feature.
/// </summary>
public static class TileArt
{
    private static readonly IBrush Empty = Brush("#E4E7EB");
    private static readonly IBrush Grass = Brush("#7DB75B");
    private static readonly IBrush Sand = Brush("#E8D7A1");
    private static readonly IBrush Water = Brush("#4A90D9");
    private static readonly IPen Wave = new ImmutablePen(Brush("#9CC7F0"), 1.5);
    private static readonly IBrush Wood = Brush("#7A5230");
    private static readonly IBrush Leaves = Brush("#2F7D32");
    private static readonly IBrush Stone = Brush("#8D939B");
    private static readonly IBrush StoneLight = Brush("#B5BAC0");
    private static readonly IBrush Wall = Brush("#E9D3B0");
    private static readonly IBrush Roof = Brush("#C0392B");
    private static readonly IBrush Window = Brush("#3D4248");

    public static void Draw(DrawingContext context, TileKind? kind, Rect cell)
    {
        context.FillRectangle(GroundOf(kind), cell);

        switch (kind)
        {
            case TileKind.Water:
                context.DrawLine(Wave, At(cell, 0.2, 0.4), At(cell, 0.5, 0.4));
                context.DrawLine(Wave, At(cell, 0.5, 0.65), At(cell, 0.8, 0.65));
                break;
            case TileKind.Tree:
                context.FillRectangle(Wood, Part(cell, 0.44, 0.55, 0.56, 0.86));
                context.DrawEllipse(Leaves, null, At(cell, 0.5, 0.42), cell.Width * 0.3, cell.Height * 0.3);
                break;
            case TileKind.Rock:
                context.DrawEllipse(Stone, null, At(cell, 0.5, 0.6), cell.Width * 0.32, cell.Height * 0.24);
                context.DrawEllipse(StoneLight, null, At(cell, 0.42, 0.52), cell.Width * 0.1, cell.Height * 0.07);
                break;
            case TileKind.House:
                context.FillRectangle(Wall, Part(cell, 0.22, 0.48, 0.78, 0.86));
                context.DrawGeometry(Roof, null, Triangle(At(cell, 0.14, 0.5), At(cell, 0.5, 0.16), At(cell, 0.86, 0.5)));
                context.FillRectangle(Wood, Part(cell, 0.44, 0.64, 0.56, 0.86));
                break;
            case TileKind.Tower:
                context.FillRectangle(Stone, Part(cell, 0.3, 0.26, 0.7, 0.88));
                foreach (var left in new[] { 0.3, 0.45, 0.6 })
                    context.FillRectangle(Stone, Part(cell, left, 0.14, left + 0.1, 0.26));
                context.FillRectangle(Window, Part(cell, 0.45, 0.4, 0.55, 0.54));
                break;
        }
    }

    private static IBrush GroundOf(TileKind? kind) => kind switch
    {
        null => Empty,
        TileKind.Sand => Sand,
        TileKind.Water => Water,
        _ => Grass
    };

    private static Point At(Rect cell, double x, double y) => new(cell.X + x * cell.Width, cell.Y + y * cell.Height);

    private static Rect Part(Rect cell, double left, double top, double right, double bottom) => new(At(cell, left, top), At(cell, right, bottom));

    private static StreamGeometry Triangle(Point a, Point b, Point c)
    {
        var geometry = new StreamGeometry();
        using (var figure = geometry.Open())
        {
            figure.BeginFigure(a, true);
            figure.LineTo(b);
            figure.LineTo(c);
            figure.EndFigure(true);
        }

        return geometry;
    }

    private static ImmutableSolidColorBrush Brush(string color) => new(Color.Parse(color));
}
