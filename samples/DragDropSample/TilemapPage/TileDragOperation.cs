using Avalonia;
using DragDropSample.ViewModels;
using DragDropSample.Views;
using MonacoLabs.DragDrop;
using System.Collections.Generic;

namespace DragDropSample.CustomDragDrop;

/// <summary>
/// Drags the tile of the pressed cell of a <see cref="TileMapView"/>. The palette allows only Copy, so it never loses a tile; the level moves
/// tiles, and removing one leaves what the target replaced (with <c>SwapOnDrop</c>) or an empty cell.
/// </summary>
public class TileDragOperation : SlotDragOperation
{
    private TileMapView View => (TileMapView)AttachedControl!;

    protected override object? ResolveSlot(Point point) => View.CellAt(point);

    protected override Rect GetSlotBounds(object slot) => View.CellBounds((TileCell)slot);

    protected override IReadOnlyList<object> ResolvePayloads(object slot) =>
        View.Map?[(TileCell)slot] is { } kind ? [kind] : [];

    protected override void RemoveFrom(object slot, IReadOnlyList<object> payloads, object? replacement)
    {
        if (View.Map is { } map)
            map[(TileCell)slot] = (TileKind?)replacement;
    }
}
