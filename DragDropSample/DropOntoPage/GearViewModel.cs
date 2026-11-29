using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace DragDropSample.ViewModels;

public sealed class GearViewModel(string name, double hue)
{
    public string Name { get; } = name;

    public IBrush Fill { get; } = new ImmutableSolidColorBrush(new HslColor(1, hue, 0.45, 0.45).ToRgb());
}
