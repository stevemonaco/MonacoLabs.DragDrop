using Avalonia;
using Avalonia.Media.Imaging;

namespace MonacoLabs.DragDrop;

internal static class VisualSnapshot
{
    public static Bitmap Take(Visual source, double scaling)
    {
        var size = PixelSize.FromSize(source.Bounds.Size, scaling);
        using var rendered = new RenderTargetBitmap(size, new Vector(96 * scaling, 96 * scaling));
        rendered.Render(source);

        // An Image crops a bitmap above 96 DPI to its size in DIPs, so the pixels move to one whose pixels and DIPs agree
        var snapshot = new WriteableBitmap(size, new Vector(96, 96), rendered.Format, rendered.AlphaFormat);
        using (var buffer = snapshot.Lock())
            rendered.CopyPixels(new PixelRect(size), buffer.Address, buffer.RowBytes * size.Height, buffer.RowBytes);

        return snapshot;
    }
}
