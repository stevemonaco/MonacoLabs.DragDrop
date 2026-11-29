using Avalonia;
using Avalonia.Input;
using DragDropSample.ViewModels;
using DragDropSample.Views;
using MonacoLabs.DragDrop;
using System.Collections.Generic;

namespace DragDropSample.CustomDragDrop;

/// <summary>
/// Puts a dropped tile in the hovered cell of a <see cref="TileMapView"/> and reports the tile it replaced, so a level drag can swap.
/// Buildings can't go on water.
/// </summary>
public class TileDropOperation : SlotDropOperation
{
    private TileMapView View => (TileMapView)AttachedControl!;

    protected override bool TransfersPayload => true;

    protected override object? ResolveSlot(Point point) => View.CellAt(point);

    protected override Rect GetSlotBounds(object slot) => View.CellBounds((TileCell)slot);

    protected override bool CanDropAt(DragEventArgs e, object slot, IReadOnlyList<object> payloads)
    {
        if (payloads is [TileKind kind] && kind.IsBuilding() && View.Map?[(TileCell)slot] == TileKind.Water)
            return Reject("Buildings can't go on water");

        return true;
    }

    protected override object? TransferTo(object slot, IReadOnlyList<object> values)
    {
        if (View.Map is not { } map || values is not [TileKind kind])
            return null;

        var cell = (TileCell)slot;
        var replaced = map[cell];
        map[cell] = kind;
        return replaced;
    }
}
