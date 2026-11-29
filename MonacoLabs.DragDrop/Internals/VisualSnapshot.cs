using Avalonia;
using Avalonia.Media.Imaging;

namespace MonacoLabs.DragDrop;

internal static class VisualSnapshot
{
    public static Bitmap Take(Visual source, double scaling) => Take(source, scaling, new Rect(source.Bounds.Size));

    public static Bitmap Take(Visual source, double scaling, Rect region)
    {
        var size = PixelSize.FromSize(source.Bounds.Size, scaling);
        using var rendered = new RenderTargetBitmap(size, new Vector(96 * scaling, 96 * scaling));
        rendered.Render(source);

        // An Image crops a bitmap above 96 DPI to its size in DIPs, so the pixels move to one whose pixels and DIPs agree
        var crop = PixelRect.FromRect(region, scaling).Intersect(new PixelRect(size));
        var snapshot = new WriteableBitmap(crop.Size, new Vector(96, 96), rendered.Format, rendered.AlphaFormat);
        using (var buffer = snapshot.Lock())
            rendered.CopyPixels(crop, buffer.Address, buffer.RowBytes * crop.Height, buffer.RowBytes);

        return snapshot;
    }
}
