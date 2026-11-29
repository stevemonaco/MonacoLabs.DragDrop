using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonacoLabs.DragDrop;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace DragDropSample.ViewModels;

public partial class SimpleCollectionPageViewModel : PageViewModel
{
    public ObservableCollection<Guid> LeftGuids { get; }
    public ObservableCollection<Guid> RightGuids { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    public partial bool IsDraggingFromInbox { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    public partial bool IsDraggingFromArchive { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    public partial int DraggedCount { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    public partial string? LastOutcome { get; set; }

    private int _deletedCount;
    private bool _deletedByThisDrag;

    public string Status => (IsDraggingFromInbox, IsDraggingFromArchive) switch
    {
        (true, _) => $"Dragging {Items(DraggedCount)} from Inbox: drop on a list to move, or on the trash to delete",
        (_, true) => $"Dragging {Items(DraggedCount)} from Archive: drop on a list to move, or on the trash to delete",
        _ => LastOutcome ?? "Pick items up to show the trash"
    };

    public SimpleCollectionPageViewModel()
    {
        Title = "Simple list";
        Description = "Reorder within a list, move items between lists, or drop them on the trash, which shows while a drag runs. Ctrl+click to multi-select, then drag any selected item. Hold Ctrl while dropping to copy instead of move.";
        LeftGuids = new(Enumerable.Range(0, 20).Select(x => Guid.NewGuid()));
    }

    [RelayCommand]
    private void DragStarted(DragStartedEventArgs args)
    {
        _deletedByThisDrag = false;
        DraggedCount = args.DragInfo.Payloads.Count;
    }

    [RelayCommand]
    private void DragEnded(DragEndedEventArgs args)
    {
        var items = Items(args.DragInfo.Payloads.Count);
        LastOutcome = args switch
        {
            { Exception: { } failure } => $"The drag failed: {failure.Message}",
            _ when _deletedByThisDrag => $"Deleted {items} ({_deletedCount} in all)",
            { Effect: DragDropEffects.Move } => $"Moved {items}",
            { Effect: DragDropEffects.Copy } => $"Copied {items}",
            _ => "Canceled, or dropped where nothing accepts it: nothing changed"
        };
    }

    // The trash only records the count: the drag side removes the items after a Move
    [RelayCommand(CanExecute = nameof(CanDelete))]
    private void Delete(DropEventArgs args)
    {
        _deletedCount += args.Items.Count;
        _deletedByThisDrag = true;
    }

    private static bool CanDelete(DropEventArgs? args) => args?.Effect == DragDropEffects.Move;

    private static string Items(int count) => count == 1 ? "1 item" : $"{count} items";
}
