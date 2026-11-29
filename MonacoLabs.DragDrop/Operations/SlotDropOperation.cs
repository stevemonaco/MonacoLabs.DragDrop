using Avalonia;
using Avalonia.Input;
using MonacoLabs.DragDrop.Abstractions;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Drops onto a control that draws its own content, by slot: an app-defined object naming a place on it, such as a cell, a seat or a time slot.
/// The slot under the pointer is outlined by <see cref="SlotDropAdorner"/> and validated by <see cref="CanDropAt"/>; a drop onto the slot the drag
/// came from is rejected. A target that overrides <see cref="TransfersPayload"/> and <see cref="TransferTo"/> puts the payloads in the slot;
/// otherwise it is command-only, and <see cref="DropEventArgs.Slot"/> tells the command where. Slots are compared with
/// <see cref="object.Equals(object)"/>.
/// </summary>
public abstract partial class SlotDropOperation : DropOperationBase
{
    /// <summary>
    /// The slot under the pointer, resolved on every event of the hover; null when there is none or no drag is over the target.
    /// </summary>
    protected object? HoveredSlot { get; private set; }

    /// <summary>
    /// True: a drag can move from one slot of the attached control to another.
    /// </summary>
    protected override bool AllowsSelfDrop => true;

    /// <summary>
    /// Whether drops put the payloads in the slot through <see cref="TransferTo"/>. False by default, so the target is command-only.
    /// </summary>
    protected virtual bool TransfersPayload => false;

    /// <summary>
    /// Resolves the slot at <paramref name="point"/>, relative to the attached control, or null where there is none; a drag over no slot is invalid.
    /// </summary>
    protected abstract object? ResolveSlot(Point point);

    /// <summary>
    /// Gets the bounds of <paramref name="slot"/>, relative to the attached control: the rectangle <see cref="SlotDropAdorner"/> outlines.
    /// </summary>
    protected abstract Rect GetSlotBounds(object slot);

    /// <summary>
    /// Checks whether <paramref name="payloads"/> can drop into <paramref name="slot"/>, before <see cref="DropOperationBase.CanDrop"/>; return
    /// <see cref="DropOperationBase.Reject"/> with a message to explain a rejection. Accepts every slot by default.
    /// </summary>
    /// <param name="e">The drag event.</param>
    /// <param name="slot">The slot under the pointer.</param>
    /// <param name="payloads">The in-process payloads, or the files or text of a platform drag.</param>
    protected virtual bool CanDropAt(DragEventArgs e, object slot, IReadOnlyList<object> payloads) => true;

    /// <summary>
    /// Puts <paramref name="values"/> in <paramref name="slot"/> and returns the value it replaced, or null when the slot was empty. Called only
    /// when <see cref="TransfersPayload"/> is true. Returns null by default.
    /// </summary>
    /// <param name="slot">The slot under the pointer.</param>
    /// <param name="values">The payloads in order, or their copies on a Copy drop.</param>
    protected virtual object? TransferTo(object slot, IReadOnlyList<object> values) => null;

    private protected override void OnAttached() => SlotDropAdorner ??= new DropRegionAdorner();

    /// <summary>
    /// Resolves <see cref="HoveredSlot"/>.
    /// </summary>
    protected override void OnResolveHover(DragEventArgs e) =>
        HoveredSlot = AttachedControl is null || e is null ? null : ResolveSlot(e.GetPosition(AttachedControl));

    /// <summary>
    /// Rejects a drag over no slot and a drop onto the slot the drag came from, then runs <see cref="CanDropAt"/>.
    /// </summary>
    protected override bool OnValidateHover(DragEventArgs e) =>
        base.OnValidateHover(e) && HoveredSlot is { } slot && !IsSourceSlot(e, slot) && CanDropAt(e, slot, HoveredItems(e));

    private bool IsSourceSlot(DragEventArgs e, object slot) =>
        TryGetDragInfo<SlotDragInfo>(e, out var dragInfo)
        && ReferenceEquals(dragInfo.DragOperation.AttachedControl, AttachedControl)
        && Equals(dragInfo.Slot, slot);

    private IReadOnlyList<object> HoveredItems(DragEventArgs e)
    {
        if (TryGetPayloads<object>(e, out var payloads))
            return payloads;

        return TryGetPlatformItems(e, out var items) ? items : [];
    }

    /// <summary>
    /// True when <see cref="TransfersPayload"/> and a slot is under the pointer, except for a Move out of a read-only or fixed-size collection.
    /// </summary>
    protected override bool CanTransfer(DragEventArgs e) => TransfersPayload && HoveredSlot is not null && !MovesOutOfUnchangeableCollection(e);

    /// <summary>
    /// Puts the values in the slot under the pointer through <see cref="TransferTo"/>, and reports a <see cref="SlotDropInfo"/> with a replace
    /// (<see cref="DropInfo.IsReplace"/>) of the slot's previous value.
    /// </summary>
    protected override DropInfo? Transfer(DragEventArgs e, DragInfo dragInfo, IReadOnlyList<object> values)
    {
        ThrowIf.Null(e);

        if (!CanTransfer(e) || HoveredSlot is not { } slot)
            return null;

        var replaced = TransferTo(slot, values);
        return CreateDropInfo(e, slot, replaced, isReplace: true);
    }

    private protected override DropInfo CreateUntransferredDropInfo(DragEventArgs e, IReadOnlyList<object> values) =>
        HoveredSlot is { } slot ? CreateDropInfo(e, slot, null, isReplace: false) : base.CreateUntransferredDropInfo(e, values);

    private SlotDropInfo CreateDropInfo(DragEventArgs e, object slot, object? replaced, bool isReplace) => new()
    {
        DragEventArgs = e,
        HoveredControl = AttachedControl!,
        HoverLocation = e.GetPosition(AttachedControl!),
        Slot = slot,
        ReplacedPayload = replaced,
        IsReplace = isReplace
    };

    private protected override object? CommandSlot => HoveredSlot;

    // The slot's outline is the feedback; the target-wide highlight shows only to carry a rejection's message
    private protected override bool ShowsDropAdorner => !IsDropValid && !string.IsNullOrEmpty(ErrorMessage);

    /// <summary>
    /// Also outlines the slot under the pointer with <see cref="SlotDropAdorner"/>, in its error state while the drag is invalid.
    /// </summary>
    protected override void OnUpdateFeedback(DragEventArgs e)
    {
        base.OnUpdateFeedback(e);

        if (SlotDropAdorner is not { } adorner)
            return;

        if (HoveredSlot is not { } slot)
        {
            adorner.Detach();
            return;
        }

        adorner.TargetControl = AttachedControl;
        adorner.IsDropValid = IsDropValid;
        adorner.Update(GetSlotBounds(slot));
        adorner.Attach();
    }

    /// <summary>
    /// Also hides <see cref="SlotDropAdorner"/> and clears <see cref="HoveredSlot"/>.
    /// </summary>
    protected override void OnClearFeedback()
    {
        SlotDropAdorner?.Detach();
        HoveredSlot = null;
        base.OnClearFeedback();
    }
}
