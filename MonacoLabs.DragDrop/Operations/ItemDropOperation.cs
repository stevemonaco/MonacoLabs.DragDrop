using Avalonia.Input;
using MonacoLabs.DragDrop.Abstractions;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Drops a single value: an accepted in-process drop replaces <see cref="PayloadTarget"/> with the payload.
/// Drags carrying more than one payload are not meant for it unless <see cref="DropOperationBase.AcceptsMultiplePayloads"/> is set.
/// </summary>
public partial class ItemDropOperation : DropOperationBase
{
    static ItemDropOperation()
    {
        AcceptsMultiplePayloadsProperty.OverrideDefaultValue<ItemDropOperation>(false);
    }

    /// <summary>
    /// Sets <see cref="PayloadTarget"/> to the first of <paramref name="values"/> and reports a replace (<see cref="DropInfo.IsReplace"/>) of the
    /// previous value.
    /// </summary>
    protected override DropInfo? Transfer(DragEventArgs e, DragInfo dragInfo, IReadOnlyList<object> values)
    {
        if (!CanTransfer(e))
            return null;

        var replaced = PayloadTarget;
        SetCurrentValue(PayloadTargetProperty, values[0]);

        return new DropInfo
        {
            DragEventArgs = e,
            HoveredControl = AttachedControl!,
            HoverLocation = e.GetPosition(AttachedControl!),
            ReplacedPayload = replaced,
            IsReplace = true
        };
    }

    /// <summary>
    /// True, so every accepted in-process drop replaces <see cref="PayloadTarget"/>, except a Move out of a read-only or fixed-size
    /// collection, whose original the source can't remove.
    /// </summary>
    protected override bool CanTransfer(DragEventArgs e) => !MovesOutOfUnchangeableCollection(e);
}
