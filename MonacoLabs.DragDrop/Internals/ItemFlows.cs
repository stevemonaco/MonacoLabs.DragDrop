using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;

namespace MonacoLabs.DragDrop;

internal static class ItemFlows
{
    /// <summary>
    /// <paramref name="setting"/>, or the flow of <paramref name="panel"/> when it is <see cref="ItemFlow.Auto"/>.
    /// </summary>
    public static ItemFlow Resolve(ItemFlow setting, Panel? panel) => setting == ItemFlow.Auto ? FromPanel(panel) : setting;

    /// <summary>
    /// The flow a panel arranges its children in; never <see cref="ItemFlow.Auto"/>.
    /// </summary>
    public static ItemFlow FromPanel(Panel? panel) => panel switch
    {
        StackPanel { Orientation: Orientation.Horizontal } or VirtualizingStackPanel { Orientation: Orientation.Horizontal } => ItemFlow.Horizontal,
        WrapPanel { Orientation: Orientation.Horizontal } or UniformGrid => ItemFlow.HorizontalWrap,
        WrapPanel => ItemFlow.VerticalWrap,
        _ => ItemFlow.Vertical
    };
}
