using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Xunit;

namespace MonacoLabs.DragDrop.Tests;

public class ItemFlowTests
{
    [AvaloniaTheory]
    [InlineData(nameof(StackPanel), Orientation.Vertical, ItemFlow.Vertical)]
    [InlineData(nameof(StackPanel), Orientation.Horizontal, ItemFlow.Horizontal)]
    [InlineData(nameof(VirtualizingStackPanel), Orientation.Vertical, ItemFlow.Vertical)]
    [InlineData(nameof(VirtualizingStackPanel), Orientation.Horizontal, ItemFlow.Horizontal)]
    [InlineData(nameof(WrapPanel), Orientation.Horizontal, ItemFlow.HorizontalWrap)]
    [InlineData(nameof(WrapPanel), Orientation.Vertical, ItemFlow.VerticalWrap)]
    public void AnOrientedPanelDecidesTheFlow(string panel, Orientation orientation, ItemFlow expected)
    {
        Panel created = panel switch
        {
            nameof(StackPanel) => new StackPanel { Orientation = orientation },
            nameof(VirtualizingStackPanel) => new VirtualizingStackPanel { Orientation = orientation },
            _ => new WrapPanel { Orientation = orientation }
        };

        Assert.Equal(expected, ItemFlows.FromPanel(created));
    }

    [AvaloniaFact]
    public void AUniformGridFlowsInHorizontalLines() => Assert.Equal(ItemFlow.HorizontalWrap, ItemFlows.FromPanel(new UniformGrid { Columns = 4 }));

    [AvaloniaTheory]
    [InlineData(nameof(Grid))]
    [InlineData(nameof(Canvas))]
    [InlineData(null)]
    public void AnyOtherPanelFlowsVertically(string? panel)
    {
        var created = panel switch
        {
            nameof(Grid) => new Grid(),
            nameof(Canvas) => new Canvas(),
            _ => (Panel?)null
        };

        Assert.Equal(ItemFlow.Vertical, ItemFlows.FromPanel(created));
    }

    [AvaloniaTheory]
    [InlineData(ItemFlow.Vertical)]
    [InlineData(ItemFlow.Horizontal)]
    [InlineData(ItemFlow.HorizontalWrap)]
    [InlineData(ItemFlow.VerticalWrap)]
    public void ASetFlowWinsOverThePanel(ItemFlow flow) =>
        Assert.Equal(flow, ItemFlows.Resolve(flow, new WrapPanel { Orientation = flow == ItemFlow.HorizontalWrap ? Orientation.Vertical : Orientation.Horizontal }));

    [AvaloniaFact]
    public void AutoUsesThePanel() => Assert.Equal(ItemFlow.Horizontal, ItemFlows.Resolve(ItemFlow.Auto, new StackPanel { Orientation = Orientation.Horizontal }));
}
