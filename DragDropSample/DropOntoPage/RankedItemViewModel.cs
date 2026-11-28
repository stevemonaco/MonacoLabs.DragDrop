using Avalonia.Media;
using Avalonia.Media.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DragDropSample.ViewModels;

public sealed partial class RankedItemViewModel(string label, double hue) : ObservableObject
{
    public string Label { get; } = label;

    public IBrush Fill { get; } = new ImmutableSolidColorBrush(new HslColor(1, hue, 0.5, 0.5).ToRgb());

    [ObservableProperty]
    public partial int? Rank { get; set; }
}
