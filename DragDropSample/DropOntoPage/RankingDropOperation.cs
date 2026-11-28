using Avalonia.Input;
using DragDropSample.ViewModels;
using MonacoLabs.DragDrop;
using System.Linq;

namespace DragDropSample.CustomDragDrop;

/// <summary>
/// Keeps the ranking at its size: once full, items from elsewhere can only replace a rank, not be inserted between ranks
/// </summary>
public class RankingDropOperation : CollectionDropOperation
{
    protected override bool CanDrop(DragEventArgs e)
    {
        if (HoveredOffset == DropTargetOffset.OnTarget || TargetCollection is not { } ranks || ranks.Count < DropOntoPageViewModel.RankCount)
            return true;

        // A reorder within the ranking keeps its size
        if (TryGetDragInfo<CollectionDragInfo>(e, out var info) && info.Items.All(x => ReferenceEquals(x.Collection, ranks)))
            return true;

        return Reject($"The top {DropOntoPageViewModel.RankCount} is full: drop onto a rank to replace it");
    }
}
