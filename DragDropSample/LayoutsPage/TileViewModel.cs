using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace DragDropSample.ViewModels;

public sealed class TileViewModel(string label, double hue)
{
    public string Label { get; } = label;

    public string Initial { get; } = label[..1];

    public IBrush Fill { get; } = new ImmutableSolidColorBrush(new HslColor(1, hue, 0.5, 0.5).ToRgb());
}
