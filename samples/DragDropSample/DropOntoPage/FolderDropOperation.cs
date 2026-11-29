using Avalonia.Input;
using DragDropSample.ViewModels;
using MonacoLabs.DragDrop;
using System.Linq;

namespace DragDropSample.CustomDragDrop;

/// <summary>
/// Files messages into the folder they are dropped onto, except Sent and the folder they are already in
/// </summary>
public class FolderDropOperation : CollectionDropOperation
{
    protected override bool CanDrop(DragEventArgs e)
    {
        if (DropLocation?.Item is not FolderViewModel folder || !TryGetPayloads<MessageViewModel>(e, out var messages))
            return true;

        if (folder.IsSent)
            return Reject("Sent only holds messages you wrote");

        if (messages.All(folder.Messages.Contains))
            return Reject($"Already in {folder.Name}");

        return true;
    }
}
