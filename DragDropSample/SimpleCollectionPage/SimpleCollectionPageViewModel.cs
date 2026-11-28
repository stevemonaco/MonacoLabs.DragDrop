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
    public partial int DeletedCount { get; set; }

    public string Status => (IsDraggingFromInbox, IsDraggingFromArchive) switch
    {
        (true, _) => "Dragging from Inbox: drop on a list to move, or on the trash to delete",
        (_, true) => "Dragging from Archive: drop on a list to move, or on the trash to delete",
        _ when DeletedCount > 0 => $"{DeletedCount} deleted",
        _ => "Pick items up to show the trash"
    };

    public SimpleCollectionPageViewModel()
    {
        Title = "Simple Collection";
        Description = "Reorder within a list, move items between lists, or drop them on the trash, which shows while a drag runs. Ctrl+click to multi-select, then drag any selected item. Hold Ctrl while dropping to copy instead of move.";
        LeftGuids = new(Enumerable.Range(0, 20).Select(x => Guid.NewGuid()));
    }

    // The trash only records the count: the drag side removes the items after a Move
    [RelayCommand(CanExecute = nameof(CanDelete))]
    private void Delete(DropEventArgs args) => DeletedCount += args.Items.Count;

    private static bool CanDelete(DropEventArgs? args) => args?.Effect == DragDropEffects.Move;
}
