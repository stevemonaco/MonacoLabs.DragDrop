using Avalonia;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DragDropSample.ViewModels;

/// <summary>
/// The floating image not yet applied, shown at <see cref="X"/>, <see cref="Y"/> and scaled to <see cref="Width"/> by <see cref="Height"/>;
/// empty while <see cref="Bitmap"/> is null.
/// </summary>
public partial class LayerViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasImage), nameof(Width), nameof(Height))]
    public partial Bitmap? Bitmap { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Width), nameof(Height))]
    public partial double Scale { get; private set; } = 1;

    [ObservableProperty]
    public partial double X { get; private set; }

    [ObservableProperty]
    public partial double Y { get; private set; }

    public bool HasImage => Bitmap is not null;

    public double Width => (Bitmap?.Size.Width ?? 0) * Scale;

    public double Height => (Bitmap?.Size.Height ?? 0) * Scale;

    public Rect Bounds => new(X, Y, Width, Height);

    public void Show(Bitmap bitmap, double scale)
    {
        Bitmap = bitmap;
        Scale = scale;
    }

    public void Clear() => Bitmap = null;

    public void MoveTo(Point topLeft)
    {
        X = topLeft.X;
        Y = topLeft.Y;
    }
}
