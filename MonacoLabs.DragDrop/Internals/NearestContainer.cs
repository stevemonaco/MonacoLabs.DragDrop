using Avalonia;
using Avalonia.Controls;

namespace MonacoLabs.DragDrop;

internal static class NearestContainer
{
    /// <summary>
    /// The container nearest <paramref name="position"/> along the flow's lines, among those in the line nearest it; every container
    /// shares one line unless the flow wraps. Bounds and position are in the panel's coordinates.
    /// </summary>
    public static Control? Find(IEnumerable<Control> containers, Point position, ItemFlow flow)
    {
        var horizontal = flow is ItemFlow.Horizontal or ItemFlow.HorizontalWrap;
        var wraps = flow is ItemFlow.HorizontalWrap or ItemFlow.VerticalWrap;
        Control? nearest = null;
        var best = (Across: double.MaxValue, Along: double.MaxValue);

        foreach (var container in containers)
        {
            var bounds = container.Bounds;
            var distance = horizontal
                ? (Across: wraps ? Distance(position.Y, bounds.Top, bounds.Bottom) : 0, Along: Distance(position.X, bounds.Left, bounds.Right))
                : (Across: wraps ? Distance(position.X, bounds.Left, bounds.Right) : 0, Along: Distance(position.Y, bounds.Top, bounds.Bottom));

            if (distance.CompareTo(best) < 0)
            {
                best = distance;
                nearest = container;
            }
        }

        return nearest;
    }

    private static double Distance(double value, double start, double end) => value < start ? start - value : value > end ? value - end : 0;
}
