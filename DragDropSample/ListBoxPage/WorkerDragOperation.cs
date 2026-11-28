using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using DragDropSample.Resources;
using DragDropSample.ViewModels;
using MonacoLabs.DragDrop;
using System.Globalization;
using System.Linq;

namespace DragDropSample.CustomDragDrop;

/// <summary>
/// Drags workers with a summary card built in code: the first worker's name, how many more, and the salary of them all.
/// </summary>
public class WorkerDragOperation : CollectionDragOperation
{
    protected override DragPreviewAdorner? CreateDragPreview(DragInfo dragInfo, Control? dragVisual, Point grabOffset)
    {
        var workers = dragInfo.Payloads.OfType<WorkerViewModel>().ToList();
        if (workers.Count == 0)
            return base.CreateDragPreview(dragInfo, dragVisual, grabOffset);

        var summary = new StackPanel { Spacing = 2 };
        summary.Children.Add(new TextBlock { Text = workers[0].Name, FontWeight = FontWeight.SemiBold });
        if (workers.Count > 1)
            summary.Children.Add(new TextBlock { Text = $"and {workers.Count - 1} more", FontSize = 12, Classes = { "subtle" } });

        summary.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4,
            Children =
            {
                new PathIcon { Data = AppIcons.Gold, Classes = { "stat", "vflip" } },
                new TextBlock { Text = workers.Sum(x => x.Salary).ToString("N0", CultureInfo.CurrentCulture) }
            }
        });

        var card = new Border { MinWidth = 160, Classes = { "preview-card" }, Child = summary };

        // The card's size isn't known until it's laid out, so the pointer holds it near its top-left corner
        return DragPreviewAdorner.ForContent(card, new Point(16, 12), dragInfo.Payloads.Count);
    }
}
