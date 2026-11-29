using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using System.Globalization;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Snapshot of the dragged control, or content built for the drag, that follows the pointer while a drag is over the source's window.
/// Has the <c>:nodrop</c> pseudo-class while the hovered location rejects the drag, <c>:copy</c> while it would copy,
/// and <c>:remove</c> while dropping would remove the payload (see <see cref="Abstractions.DragOperationBase.RemoveOnDropOutside"/>).
/// A drag of several payloads shows their count in a badge and has the <c>:multiple</c> pseudo-class.
/// </summary>
public class DragPreviewAdorner : Border, IDisposable
{
    private readonly Point _grabOffset;
    private readonly Bitmap? _snapshot;
    private readonly Image? _image;
    private readonly Control? _content;
    private readonly Point? _relativeGrab;
    private Point? _pointer;

    static DragPreviewAdorner()
    {
        IsHitTestVisibleProperty.OverrideDefaultValue<DragPreviewAdorner>(false);
        // Translucent enough that the drop adorners under the pointer show through
        OpacityProperty.OverrideDefaultValue<DragPreviewAdorner>(0.6);
        BoxShadowProperty.OverrideDefaultValue<DragPreviewAdorner>(BoxShadows.Parse("0 8 20 0 #40000000"));
        ZIndexProperty.OverrideDefaultValue<DragPreviewAdorner>(int.MaxValue);
    }

    private DragPreviewAdorner(Point grabOffset, int payloadCount, Bitmap? snapshot, Size size, Control? content, Point? relativeGrab = null)
    {
        _grabOffset = grabOffset;
        _relativeGrab = relativeGrab;
        _snapshot = snapshot;
        _image = snapshot is null ? null : new Image { Source = snapshot, Width = size.Width, Height = size.Height };
        _content = content;
        PayloadCount = payloadCount;
        PseudoClasses.Set(":multiple", payloadCount > 1);
    }

    /// <summary>
    /// Number of payloads the drag carries.
    /// </summary>
    public int PayloadCount { get; }

    /// <summary>
    /// Creates a preview from a snapshot of <paramref name="source"/>, or null if it has no visible size.
    /// </summary>
    /// <param name="source">Control to snapshot, usually the pressed item container.</param>
    /// <param name="grabOffset">Pointer position relative to <paramref name="source"/> when the drag started.</param>
    /// <param name="payloadCount">Number of payloads the drag carries; above 1, the preview shows it in a badge.</param>
    public static DragPreviewAdorner? Create(Control source, Point grabOffset, int payloadCount = 1)
    {
        var size = source.Bounds.Size;
        if (size.Width < 1 || size.Height < 1)
            return null;

        var cornerRadius = source switch
        {
            Border border => border.CornerRadius,
            TemplatedControl templated => templated.CornerRadius,
            _ => default
        };

        return FromSnapshot(source, new Rect(size), grabOffset, payloadCount, cornerRadius);
    }

    /// <summary>
    /// Creates a preview from a snapshot of a <paramref name="region"/> of <paramref name="source"/>, such as one cell of a control that draws
    /// its own content, or null if the region has no visible size within the source.
    /// </summary>
    /// <param name="source">Control to snapshot.</param>
    /// <param name="region">Rectangle of <paramref name="source"/> to show, in its coordinates; the part outside its bounds is left out.</param>
    /// <param name="grabOffset">Pointer position relative to <paramref name="source"/> when the drag started, so the region starts out where it
    /// is in the source.</param>
    /// <param name="payloadCount">Number of payloads the drag carries; above 1, the preview shows it in a badge.</param>
    public static DragPreviewAdorner? ForRegion(Control source, Rect region, Point grabOffset, int payloadCount = 1)
    {
        ThrowIf.Null(source);

        var visible = region.Intersect(new Rect(source.Bounds.Size));
        if (visible.Width < 1 || visible.Height < 1)
            return null;

        return FromSnapshot(source, visible, new Point(grabOffset.X - visible.X, grabOffset.Y - visible.Y), payloadCount, default);
    }

    private static DragPreviewAdorner FromSnapshot(Control source, Rect region, Point grabOffset, int payloadCount, CornerRadius cornerRadius)
    {
        var snapshot = VisualSnapshot.Take(source, TopLevel.GetTopLevel(source)?.RenderScaling ?? 1d, region);
        var preview = new DragPreviewAdorner(grabOffset, payloadCount, snapshot, region.Size, null) { CornerRadius = cornerRadius };
        var backdrop = new Border
        {
            CornerRadius = cornerRadius,
            ClipToBounds = true,
            Background = FindBackdrop(source),
            Child = preview._image
        };
        preview.Child = WithCountBadge(backdrop, payloadCount);
        return preview;
    }

    /// <summary>
    /// Creates a preview that shows <paramref name="content"/> as it is, with no backdrop or corner radius of its own. Disposing the preview
    /// releases the content, so it can show in a later preview.
    /// </summary>
    /// <param name="content">Control to show, built for the drag; it must have no parent.</param>
    /// <param name="grabOffset">Point of <paramref name="content"/> kept under the pointer.</param>
    /// <param name="payloadCount">Number of payloads the drag carries; above 1, the preview shows it in a badge.</param>
    public static DragPreviewAdorner ForContent(Control content, Point grabOffset, int payloadCount = 1)
    {
        ThrowIf.Null(content);

        var preview = new DragPreviewAdorner(grabOffset, payloadCount, null, default, content);
        preview.Child = WithCountBadge(content, payloadCount);
        return preview;
    }

    // The grab point is a fraction of the preview's size, which is known only once it is laid out
    internal static DragPreviewAdorner ForContentAtRelativePoint(Control content, Point relativeGrab, int payloadCount)
    {
        var preview = new DragPreviewAdorner(default, payloadCount, null, default, content, relativeGrab);
        preview.Child = WithCountBadge(content, payloadCount);
        return preview;
    }

    private static Control WithCountBadge(Control child, int payloadCount) =>
        payloadCount > 1 ? new Panel { Children = { child, CreateCountBadge(payloadCount) } } : child;

    private static Border CreateCountBadge(int count) => new()
    {
        Name = "PART_CountBadge",
        Background = AdornerBrushes.Accent,
        CornerRadius = new CornerRadius(10),
        MinWidth = 20,
        Height = 20,
        Padding = new Thickness(6, 0),
        HorizontalAlignment = HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Top,
        Margin = new Thickness(0, -8, -8, 0),
        Child = new TextBlock
        {
            Text = count.ToString(CultureInfo.CurrentCulture),
            Foreground = Brushes.White,
            FontSize = 12,
            FontWeight = FontWeight.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        }
    };

    /// <summary>
    /// Positions the preview so its grab point sits under <paramref name="pointer"/>, in AdornerLayer coordinates.
    /// </summary>
    public void MoveTo(Point pointer)
    {
        _pointer = pointer;
        var grabOffset = _relativeGrab is { } relative ? new Point(relative.X * Bounds.Width, relative.Y * Bounds.Height) : _grabOffset;
        Canvas.SetLeft(this, pointer.X - grabOffset.X);
        Canvas.SetTop(this, pointer.Y - grabOffset.Y);
    }

    // Where a drop target would place the object; a later MoveTo returns the preview to the pointer
    internal void PlaceAt(Point topLeft)
    {
        _pointer = null;
        Canvas.SetLeft(this, topLeft.X);
        Canvas.SetTop(this, topLeft.Y);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        // Repositioning within the layout pass that sized the preview keeps it from rendering once at the wrong place
        if (change.Property == BoundsProperty && _relativeGrab is not null && _pointer is { } pointer
            && change.GetOldValue<Rect>().Size != change.GetNewValue<Rect>().Size)
            MoveTo(pointer);
    }

    /// <summary>
    /// Reflects the hovered location through the <c>:nodrop</c>, <c>:copy</c> and <c>:remove</c> pseudo-classes.
    /// </summary>
    /// <param name="effect">Effect a drop at the hovered location would have.</param>
    /// <param name="isRemoving">Dropping here removes the payload from its source.</param>
    public void SetEffect(DragDropEffects effect, bool isRemoving)
    {
        PseudoClasses.Set(":nodrop", effect == DragDropEffects.None);
        PseudoClasses.Set(":copy", effect == DragDropEffects.Copy && !isRemoving);
        PseudoClasses.Set(":remove", isRemoving);
    }

    internal bool IsDisposed { get; private set; }

    /// <summary>
    /// Releases the snapshot bitmap, or the content of a <see cref="ForContent"/> preview. The preview shows nothing afterwards.
    /// </summary>
    public void Dispose()
    {
        if (IsDisposed)
            return;

        IsDisposed = true;
        if (_image is not null)
            _image.Source = null;

        _snapshot?.Dispose();

        if (_content?.Parent is Panel badged)
            badged.Children.Remove(_content);
        else if (ReferenceEquals(Child, _content))
            Child = null;
    }

    // The snapshot omits whatever is painted behind the source, so transparent sources need the nearest opaque backdrop
    private static IBrush? FindBackdrop(Visual source)
    {
        foreach (var ancestor in source.GetVisualAncestors())
        {
            var brush = ancestor switch
            {
                Border border => border.Background,
                Panel panel => panel.Background,
                TemplatedControl templated => templated.Background,
                _ => null
            };

            if (brush is ISolidColorBrush { Color.A: 255, Opacity: >= 1 } or (not null and not ISolidColorBrush))
                return brush;
        }

        return null;
    }
}
