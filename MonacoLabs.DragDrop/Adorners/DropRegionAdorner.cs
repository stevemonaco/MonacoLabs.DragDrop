using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Styling;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Adorner that marks a rectangle of <see cref="DropAdornerBase.TargetControl"/>, such as a cell of a control that draws its own content.
/// The owning drop operation sets it with <see cref="Update"/>. The adorner itself is the rectangle, and its defaults come from a built-in
/// <see cref="ControlTheme"/>, so app styles targeting <c>DropRegionAdorner</c> and <c>:error</c> override them.
/// </summary>
public class DropRegionAdorner : DropAdornerBase
{
    private Rect _region;
    public static readonly DirectProperty<DropRegionAdorner, Rect> RegionProperty =
        AvaloniaProperty.RegisterDirect<DropRegionAdorner, Rect>(nameof(Region), o => o.Region);

    /// <summary>
    /// The rectangle the adorner covers, in <see cref="DropAdornerBase.TargetControl"/>'s coordinates.
    /// </summary>
    public Rect Region
    {
        get => _region;
        private set => SetAndRaise(RegionProperty, ref _region, value);
    }

    private static readonly ControlTheme DefaultTheme = new(typeof(DropRegionAdorner))
    {
        Setters =
        {
            new Setter(BackgroundProperty, AdornerBrushes.AccentFill),
            new Setter(BorderBrushProperty, AdornerBrushes.Accent),
            new Setter(BorderThicknessProperty, new Thickness(2)),
        },
        Children =
        {
            new Style(x => x.Nesting().Class(":error"))
            {
                Setters =
                {
                    new Setter(BackgroundProperty, AdornerBrushes.ErrorFill),
                    new Setter(BorderBrushProperty, AdornerBrushes.Error),
                }
            },
        }
    };

    static DropRegionAdorner()
    {
        ThemeProperty.OverrideDefaultValue<DropRegionAdorner>(DefaultTheme);
        FadeInDurationProperty.OverrideDefaultValue<DropRegionAdorner>(TimeSpan.Zero);
        HorizontalAlignmentProperty.OverrideDefaultValue<DropRegionAdorner>(HorizontalAlignment.Left);
        VerticalAlignmentProperty.OverrideDefaultValue<DropRegionAdorner>(VerticalAlignment.Top);
    }

    private protected override bool IsPlacedOver(Control target) =>
        Parent is AdornerLayer && ReferenceEquals(AdornerLayer.GetAdornedElement(this), target);

    // Added to the layer beside the target's own adorner, so a drop target's highlight can show with it
    private protected override void PlaceOver(Control target)
    {
        if (AdornerLayer.GetAdornerLayer(target) is not { } layer)
            return;

        (Parent as AdornerLayer)?.Children.Remove(this);
        AdornerLayer.SetAdornedElement(this, target);
        layer.Children.Add(this);
    }

    private protected override void RemoveFrom(Control target) => (Parent as AdornerLayer)?.Children.Remove(this);

    /// <summary>
    /// Moves the adorner to <paramref name="region"/>, in <see cref="DropAdornerBase.TargetControl"/>'s coordinates.
    /// </summary>
    public virtual void Update(Rect region)
    {
        Region = region;
        Margin = new Thickness(region.X, region.Y, 0, 0);
        Width = region.Width;
        Height = region.Height;
    }
}
