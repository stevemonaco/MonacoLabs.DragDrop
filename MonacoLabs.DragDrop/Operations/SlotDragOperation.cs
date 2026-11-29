using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using MonacoLabs.DragDrop.Abstractions;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Drags from a control that draws its own content, by slot: an app-defined object naming a place on it, such as a cell, a seat or a time slot.
/// A press on a slot that holds payloads drags them, previewed by a snapshot of the slot's bounds, and a Move or a drop outside removes them
/// from the slot. Slots are compared with <see cref="object.Equals(object)"/>.
/// </summary>
public abstract partial class SlotDragOperation : DragOperationBase
{
    private object? _pressedSlot;

    /// <summary>
    /// Resolves the slot at <paramref name="point"/>, relative to the attached control, or null where there is none.
    /// </summary>
    protected abstract object? ResolveSlot(Point point);

    /// <summary>
    /// Gets the bounds of <paramref name="slot"/>, relative to the attached control: the region the preview shows, and what the grab offset is
    /// measured from.
    /// </summary>
    protected abstract Rect GetSlotBounds(object slot);

    /// <summary>
    /// Resolves the payloads <paramref name="slot"/> holds, in order. An empty list starts no drag.
    /// </summary>
    protected abstract IReadOnlyList<object> ResolvePayloads(object slot);

    /// <summary>
    /// Removes the dragged <paramref name="payloads"/> from <paramref name="slot"/> after a Move or a drop outside, leaving
    /// <paramref name="replacement"/> in it: the value the target replaced when <see cref="SwapOnDrop"/> is set, otherwise null. Does nothing by default.
    /// </summary>
    protected virtual void RemoveFrom(object slot, IReadOnlyList<object> payloads, object? replacement)
    {
    }

    /// <summary>
    /// Resolves the slot under the press, then its payloads; a press on no slot starts no drag.
    /// </summary>
    protected sealed override IReadOnlyList<object> ResolvePayloads(PointerPressedEventArgs pressedEventArgs)
    {
        ThrowIf.Null(pressedEventArgs);

        _pressedSlot = AttachedControl is null ? null : ResolveSlot(pressedEventArgs.GetPosition(AttachedControl));
        return _pressedSlot is null ? [] : ResolvePayloads(_pressedSlot);
    }

    /// <summary>
    /// Creates a <see cref="SlotDragInfo"/> with the pressed slot.
    /// </summary>
    protected override DragInfo CreateMetadata(PointerEventArgs e, Point origin)
    {
        ThrowIf.Null(e);

        return new SlotDragInfo
        {
            DragOperation = this,
            DragOrigin = origin,
            DragIds = InteractionIds.ToList(),
            PointerId = e.Pointer.Id,
            Slot = _pressedSlot ?? ResolveSlot(origin) ?? throw new InvalidOperationException($"No slot at {origin}")
        };
    }

    /// <summary>
    /// None: a slot is not a control, so the preview shows its region and <see cref="DraggedSlot"/> marks it.
    /// </summary>
    protected override Control? ResolveDragVisual(PointerPressedEventArgs pressedEventArgs) => null;

    private protected override Point ResolveGrabOffset(PointerPressedEventArgs triggerEvent, DragInfo dragInfo, Control? dragVisual)
    {
        if (AttachedControl is null || dragInfo is not SlotDragInfo slotInfo)
            return base.ResolveGrabOffset(triggerEvent, dragInfo, dragVisual);

        var press = triggerEvent.GetPosition(AttachedControl);
        var bounds = GetSlotBounds(slotInfo.Slot);
        return new Point(press.X - bounds.X, press.Y - bounds.Y);
    }

    /// <summary>
    /// A snapshot of the slot's bounds (<see cref="DragPreviewAdorner.ForRegion"/>), unless <see cref="DragOperationBase.DragPreviewTemplate"/>
    /// is set, which shows centered under the pointer.
    /// </summary>
    protected override DragPreviewAdorner? CreateDragPreview(DragInfo dragInfo, Control? dragVisual, Point grabOffset)
    {
        if (DragPreviewTemplate is not null || dragInfo is not SlotDragInfo slotInfo || AttachedControl is null)
            return base.CreateDragPreview(dragInfo, dragVisual, grabOffset);

        var bounds = GetSlotBounds(slotInfo.Slot);
        return DragPreviewAdorner.ForRegion(AttachedControl, bounds, new Point(bounds.X + grabOffset.X, bounds.Y + grabOffset.Y), dragInfo.Payloads.Count);
    }

    private protected override IDisposable? BeginDragging(DragInfo dragInfo)
    {
        if (dragInfo is not SlotDragInfo slotInfo)
            return null;

        DraggedSlot = slotInfo.Slot;
        return new DraggedSlotScope(this);
    }

    /// <summary>
    /// On a Move, removes the payloads from the slot the drag started from (<see cref="RemoveFrom"/>), leaving the target's replaced value with
    /// <see cref="SwapOnDrop"/>.
    /// </summary>
    public override void DropCompleted(DragDropEffects effect, DragInfo dragInfo, DropInfo dropInfo)
    {
        ThrowIf.Null(dropInfo);

        if (effect == DragDropEffects.Move && dragInfo is SlotDragInfo slotInfo)
            RemoveFrom(slotInfo.Slot, slotInfo.Payloads, SwapOnDrop ? dropInfo.ReplacedPayload : null);
    }

    /// <summary>
    /// Removes the payloads from the slot the drag started from (<see cref="RemoveFrom"/>).
    /// </summary>
    protected override void OnDroppedOutside(DragInfo dragInfo)
    {
        if (dragInfo is SlotDragInfo slotInfo)
            RemoveFrom(slotInfo.Slot, slotInfo.Payloads, null);
    }

    private sealed class DraggedSlotScope(SlotDragOperation owner) : IDisposable
    {
        public void Dispose() => owner.DraggedSlot = null;
    }
}
