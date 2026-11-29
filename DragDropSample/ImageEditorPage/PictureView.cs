using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.VisualTree;
using DragDropSample.ViewModels;
using System;

namespace DragDropSample.Views;

/// <summary>
/// Draws a <see cref="Picture"/>: a base scene of sky and hills, then the images applied onto it.
/// </summary>
public class PictureView : Control
{
    public static readonly StyledProperty<Picture?> PictureProperty =
        AvaloniaProperty.Register<PictureView, Picture?>(nameof(Picture));

    private static readonly IBrush Sky = new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        GradientStops = { new GradientStop(Color.Parse("#8EC9F0"), 0), new GradientStop(Color.Parse("#DDEFFB"), 1) }
    }.ToImmutable();

    private static readonly IBrush Sun = new ImmutableSolidColorBrush(Color.Parse("#FFD54F"));
    private static readonly IBrush FarHill = new ImmutableSolidColorBrush(Color.Parse("#8BC48A"));
    private static readonly IBrush NearHill = new ImmutableSolidColorBrush(Color.Parse("#5FA35E"));

    static PictureView()
    {
        AffectsMeasure<PictureView>(PictureProperty);
        AffectsRender<PictureView>(PictureProperty);
    }

    public Picture? Picture
    {
        get => GetValue(PictureProperty);
        set => SetValue(PictureProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize) => Picture is { } picture ? new Size(picture.Width, picture.Height) : default;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (Picture is { } picture)
            picture.Changed += OnPictureChanged;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (Picture is { } picture)
            picture.Changed -= OnPictureChanged;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property != PictureProperty || !this.IsAttachedToVisualTree())
            return;

        if (change.GetOldValue<Picture?>() is { } oldPicture)
            oldPicture.Changed -= OnPictureChanged;
        if (change.GetNewValue<Picture?>() is { } newPicture)
            newPicture.Changed += OnPictureChanged;
    }

    private void OnPictureChanged(object? sender, EventArgs e) => InvalidateVisual();

    public override void Render(DrawingContext context)
    {
        if (Picture is not { } picture)
            return;

        var (width, height) = (picture.Width, picture.Height);
        context.FillRectangle(Sky, new Rect(0, 0, width, height));
        context.DrawEllipse(Sun, null, new Point(width * 0.8, height * 0.22), 32, 32);
        context.DrawEllipse(FarHill, null, new Point(width * 0.3, height * 1.1), width * 0.55, height * 0.45);
        context.DrawEllipse(NearHill, null, new Point(width * 0.85, height * 1.15), width * 0.5, height * 0.4);

        foreach (var (bitmap, bounds) in picture.Applied)
            context.DrawImage(bitmap, bounds);
    }
}
