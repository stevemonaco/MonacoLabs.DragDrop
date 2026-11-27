using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Selection;
using Avalonia.Input;
using DragDropSample.ViewModels;
using MonacoLabs.DragDrop;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;

namespace DragDropSample.CustomDragDrop;

/// <summary>
/// A collection drag source that records how long starting the drag and removing the moved originals take.
/// </summary>
public class TimedCollectionDragOperation : CollectionDragOperation
{
    public static readonly StyledProperty<DragDropTimings?> TimingsProperty =
        AvaloniaProperty.Register<TimedCollectionDragOperation, DragDropTimings?>(nameof(Timings));

    public DragDropTimings? Timings
    {
        get => GetValue(TimingsProperty);
        set => SetValue(TimingsProperty, value);
    }

    public static readonly StyledProperty<bool> BulkRemovalProperty =
        AvaloniaProperty.Register<TimedCollectionDragOperation, bool>(nameof(BulkRemoval));

    /// <summary>
    /// Removes moved originals from a <see cref="BulkObservableCollection{T}"/> in one pass with one Reset, instead of one RemoveAt each.
    /// </summary>
    public bool BulkRemoval
    {
        get => GetValue(BulkRemovalProperty);
        set => SetValue(BulkRemovalProperty, value);
    }

    protected override void RemoveOriginals(IList collection, IReadOnlyList<int> indexes)
    {
        if (!BulkRemoval || collection is not BulkObservableCollection<RowItemViewModel> rows)
        {
            base.RemoveOriginals(collection, indexes);
            return;
        }

        // Avalonia 12.2's ListBox restores its selection after a Reset with an IndexOf per selected item, and clearing it is quadratic,
        // so the list gets a fresh selection, and the old one stops following the items
        if (AttachedControl is ListBox { Selection: var selection } list)
        {
            list.Selection = new SelectionModel<object?> { SingleSelect = false };
            selection.Source = null;
        }

        rows.RemoveAt(indexes);
    }

    // Resolving the payloads is the first step of a drag start, and the drag visual is resolved once the data transfer is built
    protected override IReadOnlyList<object> ResolvePayloads(PointerPressedEventArgs pressedEventArgs)
    {
        var start = Stopwatch.GetTimestamp();
        var payloads = base.ResolvePayloads(pressedEventArgs);
        Timings?.BeginDragStart(start, payloads.Count);
        return payloads;
    }

    protected override Control? ResolveDragVisual(PointerPressedEventArgs pressedEventArgs)
    {
        Timings?.EndDragStart();
        return base.ResolveDragVisual(pressedEventArgs);
    }

    public override void DropCompleted(DragDropEffects effect, DragInfo dragInfo, DropInfo dropInfo)
    {
        var start = Stopwatch.GetTimestamp();
        base.DropCompleted(effect, dragInfo, dropInfo);
        Timings?.SetRemoval(Stopwatch.GetElapsedTime(start));
    }
}

/// <summary>
/// A collection drop target that records how long each hover and the drop take, and how much of that is mapping display indexes and inserting.
/// </summary>
public class TimedCollectionDropOperation : CollectionDropOperation
{
    public static readonly StyledProperty<DragDropTimings?> TimingsProperty =
        AvaloniaProperty.Register<TimedCollectionDropOperation, DragDropTimings?>(nameof(Timings));

    public DragDropTimings? Timings
    {
        get => GetValue(TimingsProperty);
        set => SetValue(TimingsProperty, value);
    }

    // The first step of every hover and drop, so each is timed from here to its notification
    protected override bool IsDropTargetFor(DragEventArgs e)
    {
        if (e.RoutedEvent == Avalonia.Input.DragDrop.DropEvent)
            Timings?.BeginDrop();
        else
            Timings?.BeginEvent();

        return base.IsDropTargetFor(e);
    }

    protected override void OnDragEnter(DragEventArgs e) => Timings?.EndHover();

    protected override void OnDragOver(DragEventArgs e) => Timings?.EndHover();

    protected override void OnDrop(DragEventArgs e) => Timings?.EndDrop();

    protected override int? ResolveTargetIndex(IList collection, int displayIndex)
    {
        var start = Stopwatch.GetTimestamp();
        var index = base.ResolveTargetIndex(collection, displayIndex);
        Timings?.AddMapping(Stopwatch.GetElapsedTime(start));
        return index;
    }

    protected override DropInfo? Transfer(DragEventArgs e, DragInfo dragInfo, IReadOnlyList<object> values)
    {
        var start = Stopwatch.GetTimestamp();
        var info = base.Transfer(e, dragInfo, values);
        Timings?.SetTransfer(Stopwatch.GetElapsedTime(start));
        return info;
    }
}
