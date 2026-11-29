using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Logging;
using Avalonia.LogicalTree;
using MonacoLabs.DragDrop.Abstractions;
using System.Collections;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Handles drag operations from flat collection controls
/// </summary>
public class CollectionDragOperation : DragOperationBase
{
    private (RoutedEventArgs Pressed, IReadOnlyList<DragEntry> Entries)? _resolved;

    public static readonly StyledProperty<IList?> SourceCollectionProperty =
        AvaloniaProperty.Register<CollectionDragOperation, IList?>(nameof(SourceCollection));

    /// <summary>
    /// Specifies the collection the Payload is inside of so it can be removed when
    /// the Drop transfer occurs
    /// </summary>
    public IList? SourceCollection
    {
        get => GetValue(SourceCollectionProperty);
        set => SetValue(SourceCollectionProperty, value);
    }

    public static readonly StyledProperty<DraggedItems> DraggedItemsProperty =
        AvaloniaProperty.Register<CollectionDragOperation, DraggedItems>(nameof(DraggedItems), defaultValue: DraggedItems.SelectedItems);

    /// <summary>
    /// Which items a drag carries: the selection when the pressed item is one of several selected (the default), or only the pressed item.
    /// </summary>
    public DraggedItems DraggedItems
    {
        get => GetValue(DraggedItemsProperty);
        set => SetValue(DraggedItemsProperty, value);
    }

    public static readonly StyledProperty<bool> SwapOnDropProperty =
        AvaloniaProperty.Register<CollectionDragOperation, bool>(nameof(SwapOnDrop));

    /// <summary>
    /// When a Move of one item replaces an item at the drop target, the replaced item takes the original's place instead of the original being removed.
    /// The replaced item isn't validated against this source.
    /// </summary>
    public bool SwapOnDrop
    {
        get => GetValue(SwapOnDropProperty);
        set => SetValue(SwapOnDropProperty, value);
    }

    public CollectionDragOperation()
    {
        Routing = RoutingStrategies.Tunnel;
    }

    /// <summary>
    /// On an <see cref="ItemsControl"/>, tracks only presses inside an item container; otherwise behaves as the base.
    /// </summary>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (AttachedControl is ItemsControl && LocatePayloadContainerIndex(LocatePayloadContainer(e)) is null or < 0)
            return;

        base.OnPointerPressed(e);
    }

    /// <summary>
    /// Uses the pressed item container's item, or every selected item when the press is on one of several (see <see cref="DraggedItems"/>),
    /// so the payloads always match <see cref="CollectionDragInfo.Items"/>. Falls back to <see cref="DragOperationBase.Payload"/> when the press
    /// isn't on an item container.
    /// </summary>
    protected override IReadOnlyList<object> ResolvePayloads(PointerPressedEventArgs pressedEventArgs)
    {
        var entries = ResolveDragEntries(pressedEventArgs);
        _resolved = entries.Count > 0 ? (pressedEventArgs, entries) : null;
        return [.. entries.Select(x => x.Item.Item)];
    }

    /// <summary>
    /// The pressed item container, or the attached control when the press isn't on one.
    /// </summary>
    protected override Control? ResolveDragVisual(PointerPressedEventArgs pressedEventArgs) =>
        LocatePayloadContainer(pressedEventArgs) is { } container ? DragVisualOf(container) : base.ResolveDragVisual(pressedEventArgs);

    private protected virtual Control DragVisualOf(Control container) => container;

    private protected override IDisposable? BeginDragging(DragInfo dragInfo)
    {
        if (dragInfo is not CollectionDragInfo info)
            return null;

        var items = info.Items as RebasingDragItems;
        items?.Start();
        return info.Tracking = new DragTracking(info.Slots.Count > 0 ? new DraggedContainers(info.Slots, DragVisualOf) : null, items);
    }

    // Ends when the drop begins (CollectionDragInfo.EndTracking) or when the drag ends, whichever comes first
    private sealed class DragTracking(DraggedContainers? containers, RebasingDragItems? items) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            containers?.Dispose();
            items?.Stop();
        }
    }

    /// <summary>
    /// Creates a <see cref="CollectionDragInfo"/> with the pressed container and, per payload, its collection, index and container.
    /// </summary>
    protected override DragInfo CreateMetadata(PointerEventArgs e, Point origin)
    {
        // The drag start resolves payloads then metadata for the same press, so the entries are reused rather than mapped again
        var entries = _resolved is var (pressed, resolved) && ReferenceEquals(pressed, e) ? resolved : ResolveDragEntries(e);
        _resolved = null;
        return new CollectionDragInfo()
        {
            DragOperation = this,
            DragOrigin = origin,
            Formats = Formats.ToList(),
            PointerId = e.Pointer.Id,
            Items = new RebasingDragItems(entries.Select(x => x.Item)),
            PressedContainer = LocatePayloadContainer(e),
            Slots = [.. entries.Select(x => x.Slot).OfType<DraggedSlot>()],
            Selected = [.. entries.Select(x => x.Selected)]
        };
    }

    private IReadOnlyList<DragEntry> ResolveDragEntries(RoutedEventArgs e)
    {
        if (LocatePayloadContainer(e) is not { } pressed || ItemsControl.ItemsControlFromItemContainer(pressed) is null)
            return ResolveDefaultPayload() is { } payload ? [new(new CollectionDragItem(payload, ResolveSourceCollection(null), null, null), null, null, false)] : [];

        if (DraggedItems == DraggedItems.SelectedItems && ResolveSelectedItems(pressed) is { Count: > 0 } selected)
            return MapSourceIndexes(selected);

        return ToDragEntry(pressed) is { } entry ? MapSourceIndexes([entry]) : [];
    }

    // Entries arrive with display indexes; those shown through a view of their collection are mapped together, one call per collection
    private DragEntry[] MapSourceIndexes(IReadOnlyList<DragEntry> entries)
    {
        var mapped = entries.ToArray();
        var viewed = Enumerable.Range(0, mapped.Length)
            .Where(i => mapped[i] is { Owner: { } owner, Item: { Collection: { } collection, Index: >= 0 } } && !ReferenceEquals(owner.ItemsSource, collection))
            .GroupBy(i => (object)mapped[i].Item.Collection!, ReferenceEqualityComparer.Instance);

        foreach (var group in viewed)
        {
            var positions = group.ToArray();
            var indexes = ResolveSourceIndexes((IList)group.Key, [.. positions.Select(i => mapped[i].Item.Index!.Value)]);
            for (var j = 0; j < positions.Length; j++)
                mapped[positions[j]] = mapped[positions[j]] with { Item = mapped[positions[j]].Item with { Index = indexes[j] } };
        }

        return mapped;
    }

    // Null when the drag carries only the pressed item
    private protected virtual IReadOnlyList<DragEntry>? ResolveSelectedItems(Control pressedContainer)
    {
        if (AttachedControl is not ListBox { Selection: { Count: > 1 } selection } list
            || LocatePayloadContainerIndex(pressedContainer) is not int pressedIndex
            || !selection.IsSelected(pressedIndex))
            return null;

        // The selection model knows the index and item of every selected item, realized or not
        return [.. selection.SelectedIndexes
            .Zip(selection.SelectedItems)
            .Where(x => x.Second is not null)
            .OrderBy(x => x.First)
            .Select(x =>
            {
                var container = list.ContainerFromIndex(x.First);
                return new DragEntry(new CollectionDragItem(x.Second!, ResolveSourceCollection(container), x.First, container), list, new DraggedSlot(list, x.First), true);
            })];
    }

    // The entry's index is still the display index; MapSourceIndexes maps it into the collection
    private protected DragEntry? ToDragEntry(Control container)
    {
        if (ItemsControl.ItemsControlFromItemContainer(container) is not { } owner || owner.ItemFromContainer(container) is not { } item)
            return null;

        var displayIndex = owner.IndexFromContainer(container);
        return new DragEntry(new CollectionDragItem(item, ResolveSourceCollection(container), LocatePayloadContainerIndex(container), container), owner,
            displayIndex >= 0 ? new DraggedSlot(owner, displayIndex) : null, container is ISelectable { IsSelected: true });
    }

    private protected readonly record struct DragEntry(CollectionDragItem Item, ItemsControl? Owner, DraggedSlot? Slot, bool Selected);

    /// <summary>
    /// Maps the positions of dragged items in the attached control's items to their indexes in <paramref name="collection"/>, when the control
    /// shows a filtered or sorted view of the collection rather than the collection itself; one entry per display index, in order. By default,
    /// the index of the item shown at each position, equal items matched by occurrence. Null leaves that item to be found by equality when it is removed.
    /// </summary>
    protected virtual IReadOnlyList<int?> ResolveSourceIndexes(IList collection, IReadOnlyList<int> displayIndexes) =>
        AttachedControl is ItemsControl items
            ? DisplayIndexMap.ToCollectionIndexes(items.ItemsView, collection, displayIndexes)
            : [.. displayIndexes.Select(x => (int?)x)];

    /// <summary>
    /// Resolves the collection a dragged item is removed from after a Move, given its item container, or null when it isn't realized.
    /// </summary>
    protected virtual IList? ResolveSourceCollection(Control? container) => SourceCollection;

    /// <summary>
    /// Finds the item container under the event's source: its topmost logical ancestor below the attached control, or null when the
    /// attached control isn't an <see cref="ItemsControl"/>.
    /// </summary>
    protected virtual Control? LocatePayloadContainer(RoutedEventArgs triggerEvent)
    {
        if (AttachedControl is ItemsControl items && triggerEvent.Source is Control sourceItem)
        {
            var ancestors = sourceItem.GetSelfAndLogicalAncestors();
            return ancestors.TakeWhile(x => x != AttachedControl).OfType<Control>().LastOrDefault();
        }
        else
        {
            return null;
        }
    }

    /// <summary>
    /// Gets the index of <paramref name="container"/> in the attached control, or null when there is none. Negative when it isn't an item container.
    /// </summary>
    protected virtual int? LocatePayloadContainerIndex(Control? container)
    {
        if (AttachedControl is ItemsControl items && container is not null)
        {
            return items.IndexFromContainer(container);
        }
        else
        {
            return null;
        }
    }

    /// <summary>
    /// On a Move, removes every original from its collection, checking each recorded index before trusting it, or empties its slot in a
    /// fixed-size list. With <see cref="SwapOnDrop"/>, a one-item drop onto any target that replaced something puts the replaced item in the
    /// original's place instead. Collections the originals can't leave are skipped with a warning, and nothing is removed when the target already
    /// moved the items within their collection. When the drop landed in the attached control, the dragged items that were selected are selected
    /// again where they landed.
    /// </summary>
    public override void DropCompleted(DragDropEffects effect, DragInfo dragInfo, DropInfo dropInfo)
    {
        base.DropCompleted(effect, dragInfo, dropInfo);

        if (effect != DragDropEffects.Move || dragInfo is not CollectionDragInfo collectionDragInfo)
            return;

        var drop = dropInfo as CollectionDropInfo;
        var swap = SwapOnDrop && dropInfo.IsReplace && collectionDragInfo.Items.Count == 1;
        var removedBeforeTarget = 0;
        if (drop is not { MovedWithinCollection: true })
        {
            WarnUnchangeable(collectionDragInfo.Items);
            CollectionRemoval.RemoveAfterDrop(collectionDragInfo.Items, drop?.TargetCollection, drop?.TargetIndex, drop?.TargetCount ?? 0, (collection, indexes) =>
            {
                // Swapping in nothing would put a null into a list that can shrink instead
                if (swap && (dropInfo.ReplacedPayload is not null || collection.IsFixedSize))
                {
                    collection[indexes[0]] = dropInfo.ReplacedPayload;
                    return;
                }

                if (ReferenceEquals(collection, drop?.TargetCollection) && drop.TargetIndex is int target && !collection.IsFixedSize)
                    removedBeforeTarget = indexes.Count(x => x < target);

                RemoveOrEmpty(collection, indexes);
            }, replaced: dropInfo.IsReplace);
        }

        if (drop is { TargetCollection: { } landed, TargetIndex: int index } && IsInAttachedControl(drop.HoveredControl))
            Reselect(collectionDragInfo, landed, index - removedBeforeTarget);
    }

    // Avalonia's selection deselects an item that is removed or moved, so a reorder would otherwise end with nothing selected
    private void Reselect(CollectionDragInfo info, IList landed, int start)
    {
        if (info.Selected.Count != info.Items.Count || !info.Selected.Contains(true))
            return;

        var reselected = new List<(int Index, object Item)>();
        for (var i = 0; i < info.Items.Count; i++)
        {
            // A command may have placed the items elsewhere than the location it was given
            if (start + i < 0 || start + i >= landed.Count || !Equals(landed[start + i], info.Items[i].Item))
                return;

            if (info.Selected[i])
                reselected.Add((start + i, info.Items[i].Item));
        }

        SelectDropped(landed, reselected);
    }

    private protected virtual bool IsInAttachedControl(Control hovered) =>
        ReferenceEquals(hovered, AttachedControl) || ReferenceEquals(ItemsControl.ItemsControlFromItemContainer(hovered), AttachedControl);

    // The items arrive ascending by index in the collection they landed in
    private protected virtual void SelectDropped(IList landed, IReadOnlyList<(int Index, object Item)> items)
    {
        if (AttachedControl is not ListBox list)
            return;

        var shown = ReferenceEquals(list.ItemsSource, landed);
        var displayIndexes = items.Select(x => shown ? x.Index : list.ItemsView.IndexOf(x.Item)).Where(x => x >= 0).Order().ToArray();
        list.Selection.BeginBatchUpdate();
        try
        {
            for (var first = 0; first < displayIndexes.Length;)
            {
                var last = first;
                while (last + 1 < displayIndexes.Length && displayIndexes[last + 1] == displayIndexes[last] + 1)
                    last++;

                list.Selection.SelectRange(displayIndexes[first], displayIndexes[last]);
                first = last + 1;
            }
        }
        finally
        {
            list.Selection.EndBatchUpdate();
        }
    }

    /// <summary>
    /// Removes every original from its collection, or empties its slot in a fixed-size list. Collections the originals can't leave are skipped
    /// with a warning.
    /// </summary>
    protected override void OnDroppedOutside(DragInfo dragInfo)
    {
        if (dragInfo is not CollectionDragInfo collectionDragInfo)
            return;

        WarnUnchangeable(collectionDragInfo.Items);
        CollectionRemoval.RemoveDroppedOutside(collectionDragInfo.Items, RemoveOrEmpty);
    }

    /// <summary>
    /// Removes moved originals from <paramref name="collection"/>, once per changeable source collection after a Move or a drop outside. The
    /// <paramref name="indexes"/> are distinct, ascending and hold the originals when called; by default each is removed with RemoveAt, from the highest down.
    /// </summary>
    /// <remarks>Override it to remove a large drag's originals in one batch, such as one compaction pass with a single Reset.</remarks>
    protected virtual void RemoveOriginals(IList collection, IReadOnlyList<int> indexes) => CollectionRemoval.RemoveFromHighest(collection, indexes);

    private void RemoveOrEmpty(IList collection, IReadOnlyList<int> indexes)
    {
        if (collection.IsFixedSize)
            CollectionRemoval.RemoveOrEmpty(collection, indexes);
        else
            RemoveOriginals(collection, indexes);
    }

    private void WarnUnchangeable(IReadOnlyList<CollectionDragItem> originals)
    {
        foreach (var collection in CollectionRemoval.UnchangeableCollections(originals))
        {
            Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(this,
                "Moved items were not removed from {Collection}, which is read-only, or fixed-size with items that can't be null; remove them in PayloadCommand", collection);
        }
    }
}
