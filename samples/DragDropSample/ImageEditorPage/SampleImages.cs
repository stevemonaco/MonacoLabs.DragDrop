using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using System;
using System.Collections.Generic;

namespace DragDropSample.ViewModels;

public sealed record SampleImage(string Name, Bitmap Bitmap);

/// <summary>
/// Small pictures with transparent backgrounds, drawn in code, for the image editor to copy to the clipboard.
/// </summary>
public static class SampleImages
{
    private static readonly IBrush Wood = Brush("#8D5524");
    private static readonly IBrush Sail = Brush("#FAFAFA");
    private static readonly IBrush Jib = Brush("#E3F2FD");
    private static readonly IPen SailEdge = new ImmutablePen(Brush("#90A4AE"), 1.5);
    private static readonly IBrush Cloud = Brush("#FFFFFF");
    private static readonly IBrush Gold = Brush("#FFC107");
    private static readonly IPen GoldEdge = new ImmutablePen(Brush("#FF8F00"), 2);
    private static readonly IBrush Red = Brush("#E53935");
    private static readonly IPen String = new ImmutablePen(Brush("#546E7A"), 1.5);

    public static IReadOnlyList<SampleImage> Create() =>
    [
        new("Boat", Draw(120, 96, DrawBoat)),
        new("Cloud", Draw(128, 72, DrawCloud)),
        new("Star", Draw(96, 96, DrawStar)),
        new("Balloon", Draw(72, 120, DrawBalloon)),
    ];

    private static RenderTargetBitmap Draw(int width, int height, Action<DrawingContext, Rect> draw)
    {
        var bitmap = new RenderTargetBitmap(new PixelSize(width, height));
        using (var context = bitmap.CreateDrawingContext())
            draw(context, new Rect(0, 0, width, height));

        return bitmap;
    }

    private static void DrawBoat(DrawingContext context, Rect area)
    {
        context.DrawGeometry(Wood, null, Polygon(area, (0.08, 0.7), (0.92, 0.7), (0.76, 0.94), (0.24, 0.94)));
        context.FillRectangle(Wood, Part(area, 0.48, 0.08, 0.52, 0.7));
        context.DrawGeometry(Sail, SailEdge, Polygon(area, (0.55, 0.1), (0.55, 0.64), (0.9, 0.64)));
        context.DrawGeometry(Jib, SailEdge, Polygon(area, (0.45, 0.2), (0.45, 0.64), (0.16, 0.64)));
    }

    private static void DrawCloud(DrawingContext context, Rect area)
    {
        context.DrawEllipse(Cloud, null, At(area, 0.28, 0.62), area.Width * 0.22, area.Height * 0.3);
        context.DrawEllipse(Cloud, null, At(area, 0.5, 0.45), area.Width * 0.25, area.Height * 0.4);
        context.DrawEllipse(Cloud, null, At(area, 0.72, 0.62), area.Width * 0.22, area.Height * 0.3);
        context.FillRectangle(Cloud, Part(area, 0.28, 0.6, 0.72, 0.92));
    }

    private static void DrawStar(DrawingContext context, Rect area)
    {
        var points = new (double X, double Y)[10];
        for (var i = 0; i < points.Length; i++)
        {
            var angle = -Math.PI / 2 + i * Math.PI / 5;
            var radius = i % 2 == 0 ? 0.46 : 0.2;
            points[i] = (0.5 + radius * Math.Cos(angle), 0.53 + radius * Math.Sin(angle));
        }

        context.DrawGeometry(Gold, GoldEdge, Polygon(area, points));
    }

    private static void DrawBalloon(DrawingContext context, Rect area)
    {
        context.DrawLine(String, At(area, 0.5, 0.72), At(area, 0.44, 0.98));
        context.DrawGeometry(Red, null, Polygon(area, (0.5, 0.68), (0.42, 0.76), (0.58, 0.76)));
        context.DrawEllipse(Red, null, At(area, 0.5, 0.37), area.Width * 0.42, area.Height * 0.32);
    }

    private static Point At(Rect area, double x, double y) => new(area.X + x * area.Width, area.Y + y * area.Height);

    private static Rect Part(Rect area, double left, double top, double right, double bottom) => new(At(area, left, top), At(area, right, bottom));

    private static StreamGeometry Polygon(Rect area, params (double X, double Y)[] points)
    {
        var geometry = new StreamGeometry();
        using (var figure = geometry.Open())
        {
            figure.BeginFigure(At(area, points[0].X, points[0].Y), true);
            for (var i = 1; i < points.Length; i++)
                figure.LineTo(At(area, points[i].X, points[i].Y));
            figure.EndFigure(true);
        }

        return geometry;
    }

    private static ImmutableSolidColorBrush Brush(string color) => new(Color.Parse(color));
}
