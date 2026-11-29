using Avalonia;
using Avalonia.Controls;
using DragDropSample.ViewModels;
using MonacoLabs.DragDrop;
using MonacoLabs.DragDrop.Abstractions;

namespace DragDropSample.CustomDragDrop;

/// <summary>
/// Drags a sample image (the chip's <see cref="SampleImage"/>), previewed as the image itself at its own size and held at its center, as it
/// lands on the canvas.
/// </summary>
public class SampleDragOperation : DragOperationBase
{
    protected override DragPreviewAdorner? CreateDragPreview(DragInfo dragInfo, Control? dragVisual, Point grabOffset)
    {
        if (dragInfo.Payload is not SampleImage sample)
            return base.CreateDragPreview(dragInfo, dragVisual, grabOffset);

        var size = sample.Bitmap.Size;
        var image = new Image { Source = sample.Bitmap, Width = size.Width, Height = size.Height };
        return DragPreviewAdorner.ForContent(image, new Point(size.Width / 2, size.Height / 2));
    }
}
