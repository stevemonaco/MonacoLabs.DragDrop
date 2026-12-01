using Avalonia;
using Avalonia.Input;
using DragDropSample.ViewModels;
using MonacoLabs.DragDrop.Abstractions;
using System.Linq;

namespace DragDropSample.CustomDragDrop;

/// <summary>
/// The image editor's canvas, a command-only target: while the floating layer or a sample image is dragged over it, the preview shows where it
/// would land, snapped to the grid and kept inside the canvas, and dropped files must include an image.
/// </summary>
public class CanvasDropOperation : DropOperationBase
{
    private SampleImage? _sample;

    private ImageEditorPageViewModel? Editor => AttachedControl?.DataContext as ImageEditorPageViewModel;

    // Resolved once per event, so the placement knows a sample's size
    protected override void OnResolveHover(DragEventArgs e) => _sample = TryGetPayload<SampleImage>(e, out var sample) ? sample : null;

    protected override bool CanDrop(DragEventArgs e)
    {
        if (HasInProcessPayload(e) || IsPlatformDataPending(e))
            return base.CanDrop(e);

        if (!TryGetFiles(e, out var files))
            return false;

        return files.Any(ImageEditorPageViewModel.IsImage) || Reject("Only PNG, JPG, GIF, BMP or WebP images");
    }

    // A sample lands centered on the pointer, where its preview holds it; the layer keeps the point it was grabbed by
    protected override Point? ResolvePlacement(Point position, Point grabOffset) => _sample is { } sample
        ? Editor?.PlaceCentered(sample.Bitmap, position)
        : Editor?.PlaceLayer(new Point(position.X - grabOffset.X, position.Y - grabOffset.Y));

    protected override void OnClearFeedback()
    {
        _sample = null;
        base.OnClearFeedback();
    }
}
