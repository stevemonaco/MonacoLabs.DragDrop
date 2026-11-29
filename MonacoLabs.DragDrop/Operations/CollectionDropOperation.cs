using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MonacoLabs.DragDrop.Abstractions;
using System.Collections;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Handles drop operations into flat collection controls
/// </summary>
public partial class CollectionDropOperation : DropOperationBase
{
    private DispatcherTimer? _autoScrollTimer;
    private ScrollViewer? _autoScrollViewer;
    private Vector _autoScrollStep;
    private readonly TargetIndexMemo _targetIndexes = new();
    private Func<IList, int, int?>? _resolveTargetIndex;

    /// <summary>
    /// True, so items can be reordered within the attached control, unless <see cref="ItemOrder"/> is <c>Sorted</c>.
    /// </summary>
    protected override bool AllowsSelfDrop => ItemOrder == ItemOrder.Positional;

    /// <summary>
    /// Item container under the pointer, or null when the pointer isn't over an item.
    /// </summary>
    protected Control? HoveredContainer { get; private set; }

    /// <summary>
    /// Where the payload lands relative to <see cref="HoveredContainer"/>.
    /// </summary>
    protected DropTargetOffset HoveredOffset { get; private set; } = DropTargetOffset.AfterTarget;

    /// <summary>
    /// Where the payload will be inserted, updated as the drag moves. Null when there is no target collection.
    /// </summary>
    protected CollectionDropLocation? DropLocation { get; private set; }

    /// <summary>
    /// Whether in-process payloads are inserted into <see cref="DropLocation"/> on drop. Requires <see cref="TargetCollection"/> by default.
    /// </summary>
    protected virtual bool TransfersPayload => TargetCollection is not null;

    private protected override void OnAttached() => ItemDropAdorner ??= new DropInsertionAdorner();

    /// <summary>
    /// Resolves <see cref="HoveredContainer"/>, <see cref="HoveredOffset"/> and <see cref="DropLocation"/>.
    /// </summary>
    protected override void OnResolveHover(DragEventArgs e)
    {
        UpdateHoveredContainer(e);
        DropLocation = ResolveDropLocation();
    }

    /// <summary>
    /// Also updates <see cref="ItemDropAdorner"/>, the hovered container's pseudo-classes and auto-scroll.
    /// </summary>
    protected override void OnUpdateFeedback(DragEventArgs e)
    {
        base.OnUpdateFeedback(e);

        if (ItemDropAdorner is not null)
            ItemDropAdorner.IsDropValid = IsDropValid;

        if (HoveredContainer is not null)
            SetContainerPseudoClasses(HoveredContainer, IsDropValid ? HoveredOffset : null, ResolveItemFlow());

        UpdateAutoScroll(e);
    }

    // A valid drop onto an item is outlined on the item alone; a rejection keeps the target's error highlight and its message
    private protected override bool ShowsDropAdorner => !(IsDropValid && IsOntoItem);

    /// <summary>
    /// Also clears the hovered container, auto-scroll and <see cref="DropLocation"/>.
    /// </summary>
    protected override void OnClearFeedback()
    {
        ClearHoveredContainer();
        StopAutoScroll();
        _autoScrollViewer = null;
        DropLocation = null;
        _targetIndexes.Clear();
        base.OnClearFeedback();
    }

    // Avalonia 12.2 (#22002) scrolls to a shifted selection anchor before the panel sees the insert, leaving a stale container
    private protected override IDisposable? BeginCompleteDrop() =>
        AttachedControl is SelectingItemsControl { AutoScrollToSelectedItem: true } control
            ? control.SetValue(SelectingItemsControl.AutoScrollToSelectedItemProperty, false, BindingPriority.Animation)
            : null;

    private void UpdateHoveredContainer(DragEventArgs e)
    {
        // A sorted collection places the drop itself, so no container is a meaningful position
        var (container, offset) = ItemOrder == ItemOrder.Sorted ? (null, DropTargetOffset.AfterTarget) : LocateHover(e);
        if (!ReferenceEquals(container, HoveredContainer))
        {
            ClearHoveredContainer();
            HoveredContainer = container;

            if (container is not null && ItemDropAdorner is not null)
            {
                ItemDropAdorner.TargetControl = GetInsertionTarget(container);
                ItemDropAdorner.Flow = ResolveItemFlow();
                ItemDropAdorner.Attach();
            }
        }

        HoveredOffset = offset;
        if (container is not null)
            ItemDropAdorner?.Update(offset);
    }

    private (Control?, DropTargetOffset) LocateHover(DragEventArgs e)
    {
        if (LocateTargetContainer(e) is { } hovered)
            return (hovered, OffsetOver(hovered, e, isHovered: true));

        if (LocateGapContainer(e) is not { } nearest)
            return (null, DropTargetOffset.AfterTarget);

        // Past the last item the drop appends, as with nothing hovered
        var offset = OffsetOver(nearest, e, isHovered: false);
        return offset == DropTargetOffset.AfterTarget && AttachedControl is ItemsControl { ItemCount: var count } && LocateTargetContainerIndex(nearest) == count - 1
            ? (null, DropTargetOffset.AfterTarget)
            : (nearest, offset);
    }

    private DropTargetOffset OffsetOver(Control container, DragEventArgs e, bool isHovered)
    {
        var insertionTarget = GetInsertionTarget(container);
        var position = e.GetPosition(insertionTarget);
        var offset = GetDropOffset(container, position, insertionTarget.Bounds.Size);

        // Only the item under the pointer takes a drop onto it; in a gap, the nearest item splits in halves
        return offset == DropTargetOffset.OnTarget && !isHovered ? SplitInHalves(position, insertionTarget.Bounds.Size) : offset;
    }

    // In the spacing between items, the nearest realized container stands in for the hovered one
    private protected virtual Control? LocateGapContainer(DragEventArgs e)
    {
        if (AttachedControl is not ItemsControl { ItemsPanelRoot: { } panel } items)
            return null;

        var position = e.GetPosition(panel);
        return new Rect(panel.Bounds.Size).Contains(position)
            ? NearestContainer.Find(items.GetRealizedContainers().Where(x => x.IsVisible), position, ResolveItemFlow())
            : null;
    }

    private void ClearHoveredContainer()
    {
        if (HoveredContainer is not null)
            SetContainerPseudoClasses(HoveredContainer, null, ItemFlow.Vertical);

        ItemDropAdorner?.Detach();
        HoveredContainer = null;
    }

    private static void SetContainerPseudoClasses(Control container, DropTargetOffset? offset, ItemFlow flow)
    {
        var before = offset == DropTargetOffset.BeforeTarget;
        var after = offset == DropTargetOffset.AfterTarget;
        var horizontal = flow is ItemFlow.Horizontal or ItemFlow.HorizontalWrap;
        var leftFirst = container.FlowDirection == FlowDirection.LeftToRight;

        var classes = (IPseudoClasses)container.Classes;
        classes.Set(":dropover", offset is not null);
        classes.Set(":dropbefore", before);
        classes.Set(":dropafter", after);
        classes.Set(":droptop", !horizontal && before);
        classes.Set(":dropbottom", !horizontal && after);
        classes.Set(":dropleft", horizontal && (leftFirst ? before : after));
        classes.Set(":dropright", horizontal && (leftFirst ? after : before));
        classes.Set(":dropinside", offset == DropTargetOffset.OnTarget);
    }

    /// <summary>
    /// Inserts <paramref name="values"/> consecutively, in order, at <see cref="DropLocation"/>, or appends them when the location has no index,
    /// and reports where the first landed. A Move whose payloads all still sit in the location's collection, when it has a public
    /// <c>Move(int, int)</c>, moves them with it instead, and a drop onto an item with <see cref="OntoAction"/> <c>Replace</c> replaces the item.
    /// Transfers nothing when <see cref="CanTransfer"/> is false.
    /// </summary>
    protected override DropInfo? Transfer(DragEventArgs e, DragInfo dragInfo, IReadOnlyList<object> values)
    {
        if (!CanTransfer(e) || DropLocation is not { } location)
            return null;

        if (IsReplacingItem && location.Index is int replacedIndex)
        {
            var replaced = location.Collection[replacedIndex];
            location.Collection[replacedIndex] = values[0];
            return CreateDropInfo(e, replacedIndex, 1, replacedPayload: replaced, isReplace: true);
        }

        if (TryReorder(e, dragInfo, values, location) is { } reordered)
            return reordered;

        var origins = (dragInfo as CollectionDragInfo)?.Items;
        int? firstIndex = null;
        var nextIndex = location.Index;

        for (var i = 0; i < values.Count; i++)
        {
            var origin = origins is not null && i < origins.Count ? origins[i] : null;
            var actualIndex = nextIndex is int index
                ? TransferPayloadIndexed(values[i], location.Collection, index, origin?.Collection, origin?.Index)
                : TransferPayload(values[i], location.Collection, origin?.Collection, origin?.Index);

            firstIndex ??= actualIndex;
            if (nextIndex is not null)
                nextIndex = actualIndex + 1;
        }

        return CreateDropInfo(e, firstIndex, values.Count);
    }

    internal ItemFlow ResolveItemFlow() => ItemFlows.Resolve(ItemFlow, (AttachedControl as ItemsControl)?.ItemsPanelRoot);

    // All or nothing: only when every recorded origin is exact are the moves exact
    private CollectionDropInfo? TryReorder(DragEventArgs e, DragInfo dragInfo, IReadOnlyList<object> values, CollectionDropLocation location)
    {
        var collection = location.Collection;
        if (e.DragEffects != DragDropEffects.Move
            || dragInfo is not CollectionDragInfo { Items: var origins }
            || origins.Count != values.Count
            || CollectionReorder.FindMove(collection) is not { } move)
            return null;

        var indexes = new int[values.Count];
        for (var i = 0; i < values.Count; i++)
        {
            if (!ReferenceEquals(origins[i].Collection, collection)
                || origins[i].Index is not int index
                || index < 0 || index >= collection.Count
                || !Equals(collection[index], values[i]))
                return null;

            indexes[i] = index;
        }

        if (indexes.Distinct().Count() != indexes.Length)
            return null;

        var insertionIndex = Math.Clamp(location.Index ?? collection.Count, 0, collection.Count);
        var (moves, firstIndex) = CollectionReorder.Plan(indexes, insertionIndex, collection.Count);
        foreach (var (from, to) in moves)
            move(from, to);

        return CreateDropInfo(e, firstIndex, values.Count, movedWithinCollection: true);
    }

    /// <summary>
    /// True when <see cref="TransfersPayload"/> is true and there is a <see cref="DropLocation"/> whose collection is neither read-only nor fixed-size,
    /// or, for a drop onto an item with <see cref="OntoAction"/> <c>Replace</c>, isn't read-only. False for a Move out of a collection the source
    /// can't remove the original from, and for a drop onto an item with <see cref="OntoAction"/> <c>Command</c>.
    /// </summary>
    protected override bool CanTransfer(DragEventArgs e) =>
        TransfersPayload
        && DropLocation is { } location
        && (CollectionRemoval.CanChange(location.Collection) || (IsReplacingItem && CollectionRemoval.CanReplaceIn(location.Collection)))
        && !MovesOutOfUnchangeableCollection(e)
        && !(IsOntoItem && OntoAction == OntoAction.Command);

    private bool IsReplacingItem => IsOntoItem && OntoAction == OntoAction.Replace;

    // Nothing lands at an item a drop went onto, so removal shifts no index for it
    private protected override DropInfo CreateUntransferredDropInfo(DragEventArgs e, IReadOnlyList<object> values) =>
        CreateDropInfo(e, DropLocation?.Index, IsOntoItem ? 0 : values.Count);

    // A tree's onto location points into the node's children, with no index
    private bool IsOntoItem => HoveredOffset == DropTargetOffset.OnTarget && DropLocation is { Index: not null };

    private protected override DropTargetOffset CommandOffset => HoveredOffset;

    private protected override CollectionDropLocation? CommandLocation => DropLocation;

    private CollectionDropInfo CreateDropInfo(DragEventArgs e, int? targetIndex, int targetCount, bool movedWithinCollection = false,
        object? replacedPayload = null, bool isReplace = false)
    {
        // Replacing an item recycles its container, so the info then points at the control instead
        var container = HoveredContainer is { } hovered && ItemsControl.ItemsControlFromItemContainer(hovered) is not null ? hovered : null;
        return new()
        {
            MovedWithinCollection = movedWithinCollection,
            IsReplace = isReplace,
            ReplacedPayload = replacedPayload,
            DragEventArgs = e,
            HoveredControl = container ?? AttachedControl!,
            HoverLocation = e.GetPosition(AttachedControl!),
            TargetCollection = DropLocation?.Collection,
            TargetIndex = targetIndex,
            TargetCount = targetCount,
            TargetContainer = container,
            TargetParent = DropLocation?.Parent
        };
    }

    /// <summary>
    /// Appends the payload to the target collection
    /// </summary>
    /// <returns>Actual index where payload was stored</returns>
    protected virtual int TransferPayload(object payload, IList targetCollection, IList? sourceCollection, int? sourceIndex)
    {
        targetCollection.Add(payload);
        return targetCollection.Count - 1;
    }

    /// <summary>
    /// Inserts the payload at <paramref name="targetIndex"/> in the target collection
    /// </summary>
    /// <returns>Actual index where payload was stored</returns>
    protected virtual int TransferPayloadIndexed(object payload, IList targetCollection, int targetIndex, IList? sourceCollection, int? sourceIndex)
    {
        targetCollection.Insert(targetIndex, payload);
        return targetIndex;
    }

    /// <summary>
    /// Rejects drops onto a dragged item and replaces by several payloads, then runs <see cref="CanDropAtLocation"/>.
    /// </summary>
    protected override bool OnValidateHover(DragEventArgs e) =>
        base.OnValidateHover(e) && !IsOntoADraggedItem(e) && !ReplacesWithSeveral(e) && CanDropAtLocation(e);

    private bool ReplacesWithSeveral(DragEventArgs e) =>
        IsReplacingItem && TryGetPayloads<object>(e, out var payloads) && payloads.Count > 1;

    private bool IsOntoADraggedItem(DragEventArgs e)
    {
        if (!IsOntoItem || DropLocation is not { Index: int index } location)
            return false;

        if (TryGetDragInfo<CollectionDragInfo>(e, out var dragInfo))
            return dragInfo.Items.Any(x => ReferenceEquals(x.Collection, location.Collection) && x.Index == index);

        return location.Item is not null && TryGetPayloads<object>(e, out var payloads) && payloads.Any(x => ReferenceEquals(x, location.Item));
    }

    /// <summary>
    /// Structural check of <see cref="DropLocation"/> that runs before <see cref="DropOperationBase.CanDrop"/>, so overrides of CanDrop can't skip it.
    /// Return <see cref="DropOperationBase.Reject"/> with a message to explain a rejection.
    /// </summary>
    protected virtual bool CanDropAtLocation(DragEventArgs e) => true;

    /// <summary>
    /// Resolves where a drop at the current hover position inserts the payload.
    /// </summary>
    protected virtual CollectionDropLocation? ResolveDropLocation()
    {
        var collection = TargetCollection ?? (AttachedControl as ItemsControl)?.ItemsSource as IList;
        if (collection is null)
            return null;

        if (HoveredContainer is null || LocateTargetContainerIndex(HoveredContainer) is not int index || index < 0)
            return new CollectionDropLocation(collection, null, null, AttachedControl);

        var displayIndex = HoveredOffset == DropTargetOffset.AfterTarget ? index + 1 : index;
        var items = AttachedControl as ItemsControl;
        var targetIndex = items is not null && !ReferenceEquals(items.ItemsSource, collection)
            ? _targetIndexes.Resolve(collection, items.ItemsView, displayIndex, _resolveTargetIndex ??= ResolveTargetIndex)
            : displayIndex;
        return new CollectionDropLocation(collection, targetIndex, null, AttachedControl)
        {
            Item = HoveredOffset == DropTargetOffset.OnTarget ? items?.ItemFromContainer(HoveredContainer) : null
        };
    }

    /// <summary>
    /// Maps a position in the attached control's items to an index in <paramref name="collection"/>, when the control shows a filtered or sorted
    /// view of it rather than the collection itself. By default, the index of the item shown at <paramref name="displayIndex"/> (equal items
    /// matched by occurrence), or just after the last shown item at the end of the view. Return null to append. Called at most once per display
    /// index during a hover, until the collection or the control's items change.
    /// </summary>
    protected virtual int? ResolveTargetIndex(IList collection, int displayIndex) =>
        AttachedControl is ItemsControl items ? DisplayIndexMap.ToCollectionIndex(items.ItemsView, collection, displayIndex) : displayIndex;

    /// <summary>
    /// Decides where the payload lands relative to the hovered container from the pointer position over its insertion target, along the
    /// flow's line (<see cref="ItemFlow"/>): by <see cref="DropMode"/>, before it in the first half and after it in the second, or onto it
    /// in its middle half or anywhere over it.
    /// </summary>
    protected virtual DropTargetOffset GetDropOffset(Control container, Point position, Size size)
    {
        var (along, length) = AlongFlow(position, size);
        return DropMode switch
        {
            DropMode.Onto => DropTargetOffset.OnTarget,
            DropMode.InsertOrOnto when along < length / 4 => DropTargetOffset.BeforeTarget,
            DropMode.InsertOrOnto when along > length - length / 4 => DropTargetOffset.AfterTarget,
            DropMode.InsertOrOnto => DropTargetOffset.OnTarget,
            _ => SplitInHalves(position, size)
        };
    }

    private protected DropTargetOffset SplitInHalves(Point position, Size size)
    {
        var (along, length) = AlongFlow(position, size);
        return along < length / 2 ? DropTargetOffset.BeforeTarget : DropTargetOffset.AfterTarget;
    }

    // Avalonia mirrors a right-to-left control, so X in the container's own coordinates already runs in its flow direction
    private (double Along, double Length) AlongFlow(Point position, Size size) =>
        ResolveItemFlow() is ItemFlow.Horizontal or ItemFlow.HorizontalWrap ? (position.X, size.Width) : (position.Y, size.Height);

    /// <summary>
    /// Gets the control that <see cref="ItemDropAdorner"/> is drawn over for a hovered container.
    /// </summary>
    protected virtual Control GetInsertionTarget(Control container) => container;

    /// <summary>
    /// Finds the item container under the drag event's source: its topmost logical ancestor below the attached control,
    /// or null when that is part of the attached control's own template.
    /// </summary>
    protected virtual Control? LocateTargetContainer(RoutedEventArgs triggerEvent)
    {
        if (AttachedControl is ItemsControl
            && triggerEvent.Source is Control sourceItem
            && sourceItem.TemplatedParent != AttachedControl)
        {
            var ancestors = sourceItem.GetSelfAndLogicalAncestors();
            var target = ancestors.TakeWhile(x => x != AttachedControl).OfType<Control>().LastOrDefault();

            if (target?.TemplatedParent == AttachedControl)
                return null;

            return target;
        }

        return null;
    }

    /// <summary>
    /// Gets the index of <paramref name="container"/> in its items control, or null when there is none.
    /// </summary>
    protected virtual int? LocateTargetContainerIndex(Control? container)
    {
        if (AttachedControl is ItemsControl items && container is not null)
            return items.IndexFromContainer(container);

        return null;
    }

    private void UpdateAutoScroll(DragEventArgs e)
    {
        _autoScrollViewer ??= AttachedControl as ScrollViewer ?? AttachedControl?.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
        if (_autoScrollViewer is null || AutoScrollMargin <= 0)
            return;

        var position = e.GetPosition(_autoScrollViewer);
        var size = _autoScrollViewer.Bounds.Size;
        _autoScrollStep = new Vector(
            AutoScroll.Step(position.X, size.Width, AutoScrollMargin),
            AutoScroll.Step(position.Y, size.Height, AutoScrollMargin));

        if (_autoScrollStep == default)
        {
            StopAutoScroll();
            return;
        }

        _autoScrollTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Input, (_, _) => AutoScrollTick());
        _autoScrollTimer.Start();
    }

    private void AutoScrollTick()
    {
        if (_autoScrollViewer is null)
        {
            StopAutoScroll();
            return;
        }

        _autoScrollViewer.Offset += _autoScrollStep;
    }

    private void StopAutoScroll()
    {
        _autoScrollTimer?.Stop();
        _autoScrollStep = default;
    }
}
