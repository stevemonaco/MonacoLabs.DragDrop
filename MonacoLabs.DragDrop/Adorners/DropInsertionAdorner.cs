using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Adorner that draws an insertion line before or after the hovered item, across its <see cref="Flow"/>, or an outline around it for drops into the item.
/// The owning drop operation decides the <see cref="Offset"/>.
/// </summary>
public class DropInsertionAdorner : DropAdornerBase
{
    private DropTargetOffset _offset = DropTargetOffset.BeforeTarget;
    public static readonly DirectProperty<DropInsertionAdorner, DropTargetOffset> OffsetProperty =
        AvaloniaProperty.RegisterDirect<DropInsertionAdorner, DropTargetOffset>(nameof(Offset), o => o.Offset);

    /// <summary>
    /// Where the payload lands relative to <see cref="DropAdornerBase.TargetControl"/>.
    /// </summary>
    public DropTargetOffset Offset
    {
        get => _offset;
        private set => SetAndRaise(OffsetProperty, ref _offset, value);
    }

    private ItemFlow _flow = ItemFlow.Vertical;
    public static readonly DirectProperty<DropInsertionAdorner, ItemFlow> FlowProperty =
        AvaloniaProperty.RegisterDirect<DropInsertionAdorner, ItemFlow>(nameof(Flow), o => o.Flow, (o, v) => o.Flow = v);

    /// <summary>
    /// How the target's items flow, set by the owning drop operation: the line is vertical for <c>Horizontal</c> and <c>HorizontalWrap</c>
    /// and horizontal otherwise.
    /// </summary>
    public ItemFlow Flow
    {
        get => _flow;
        set => SetAndRaise(FlowProperty, ref _flow, value);
    }

    public static readonly StyledProperty<IBrush?> LineBrushProperty =
        AvaloniaProperty.Register<DropInsertionAdorner, IBrush?>(nameof(LineBrush), AdornerBrushes.Accent);

    /// <summary>
    /// Brush of the insertion line and its end marker.
    /// </summary>
    public IBrush? LineBrush
    {
        get => GetValue(LineBrushProperty);
        set => SetValue(LineBrushProperty, value);
    }

    private double _gapOffset;

    static DropInsertionAdorner()
    {
        BorderBrushProperty.OverrideDefaultValue<DropInsertionAdorner>(Brushes.Transparent);
        IsHitTestVisibleProperty.OverrideDefaultValue<DropInsertionAdorner>(false);
        ClipToBoundsProperty.OverrideDefaultValue<DropInsertionAdorner>(false);
        FadeInDurationProperty.OverrideDefaultValue<DropInsertionAdorner>(TimeSpan.Zero);
    }

    public DropInsertionAdorner()
    {
        AdornerLayer.SetIsClipEnabled(this, false);
        // The adorner layer already mirrors the adorner of a right-to-left target; inheriting RightToLeft would mirror it back
        FlowDirection = FlowDirection.LeftToRight;
        Child = new InsertionMarker(this);
    }

    /// <summary>
    /// Moves the indicator to <paramref name="offset"/> relative to <see cref="DropAdornerBase.TargetControl"/>.
    /// </summary>
    public virtual void Update(DropTargetOffset offset)
    {
        if (TargetControl is null)
            return;

        Offset = offset;

        // Covering the target exactly keeps the adorner on its pixel-aligned bounds; the marker draws the line at the edge
        _gapOffset = offset == DropTargetOffset.OnTarget ? 0 : GetGapCenterOffset(offset == DropTargetOffset.BeforeTarget);
        Width = TargetControl.Bounds.Width;
        Height = TargetControl.Bounds.Height;
        Child?.InvalidateVisual();
    }

    private bool IsLineVertical => Flow is ItemFlow.Horizontal or ItemFlow.HorizontalWrap;

    /// <summary>
    /// Gets the distance from the target's edge to the middle of the gap shared with its neighbor in the same line, so "after item N"
    /// and "before item N+1" draw at the same place in flat lists.
    /// </summary>
    private double GetGapCenterOffset(bool isBefore)
    {
        if (TargetControl is null || ItemsControl.ItemsControlFromItemContainer(TargetControl) is not { } owner)
            return 0;

        var index = owner.IndexFromContainer(TargetControl);
        if (index < 0 || owner.ContainerFromIndex(isBefore ? index - 1 : index + 1) is not { } neighbor
            || neighbor.TransformToVisual(TargetControl) is not { } transform)
            return 0;

        var bounds = new Rect(neighbor.Bounds.Size).TransformToAABB(transform);
        var size = TargetControl.Bounds.Size;
        if (IsLineVertical)
        {
            // A neighbor on another line shares no gap with the target
            if (bounds.Bottom <= 0 || bounds.Top >= size.Height)
                return 0;

            return ((isBefore ? bounds.Right : bounds.Left) - (isBefore ? 0 : size.Width)) / 2;
        }

        if (bounds.Right <= 0 || bounds.Left >= size.Width)
            return 0;

        return ((isBefore ? bounds.Bottom : bounds.Top) - (isBefore ? 0 : size.Height)) / 2;
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsDropValidProperty || change.Property == LineBrushProperty || change.Property == FlowProperty)
            Child?.InvalidateVisual();
    }

    private sealed class InsertionMarker(DropInsertionAdorner owner) : Control
    {
        private const double MarkerRadius = 3.5;
        private const double Thickness = 2;

        public override void Render(DrawingContext context)
        {
            if (!owner.IsDropValid || owner.LineBrush is not { } brush)
                return;

            var size = Bounds.Size;
            var scaling = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1d;
            var thicknessPixels = Math.Max(1, Math.Round(Thickness * scaling));
            var thickness = thicknessPixels / scaling;
            var pen = new Pen(brush, thickness, lineCap: PenLineCap.Round);

            if (owner.Offset == DropTargetOffset.OnTarget)
            {
                context.DrawRectangle(null, pen, new Rect(size).Deflate(thickness / 2), 4, 4);
                return;
            }

            var before = owner.Offset == DropTargetOffset.BeforeTarget;
            var markerCenter = MarkerRadius + thickness / 2;
            var lineStart = MarkerRadius * 2 + thickness / 2;
            if (owner.IsLineVertical)
            {
                var x = SnapLineCenter((before ? 0 : size.Width) + owner._gapOffset, thicknessPixels, scaling);
                context.DrawEllipse(null, pen, new Point(x, markerCenter), MarkerRadius, MarkerRadius);
                context.DrawLine(pen, new Point(x, lineStart), new Point(x, size.Height - thickness / 2));
                return;
            }

            var y = SnapLineCenter((before ? 0 : size.Height) + owner._gapOffset, thicknessPixels, scaling);
            context.DrawEllipse(null, pen, new Point(markerCenter, y), MarkerRadius, MarkerRadius);
            context.DrawLine(pen, new Point(lineStart, y), new Point(size.Width - thickness / 2, y));
        }

        // Aligns the stroke to whole device pixels so both sides of a shared edge rasterize identically
        private static double SnapLineCenter(double y, double thicknessPixels, double scaling)
        {
            var topPixel = Math.Round(y * scaling - thicknessPixels / 2);
            return (topPixel + thicknessPixels / 2) / scaling;
        }
    }
}
