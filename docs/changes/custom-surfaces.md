# Custom drag-and-drop surfaces: slots and free placement

## Why

Some of the most drag-heavy UIs aren't lists or trees, and aren't built from one control per item:

- a **tilemap or level editor**: a grid of cells drawn by one control, where tiles are painted from a palette, moved or swapped between cells, and erased by dragging them off;
- an **image editor**: a pasted or dropped image that is dragged around a canvas to align where it lands before it is applied;
- seat maps, calendar time slots, board games, diagram canvases.

The library has a subclassing story for validation (`CanDrop`) and transfer (`Transfer`), but such a surface hits walls:

- **No hover step to override.** Resolving what is under the pointer and drawing feedback are the `private protected` steps `ResolveHover`, `UpdateFeedback` and `ClearFeedback`, used only by the collection and tree targets. A custom target can't compute "the cell under the pointer" once per event before validation, and can only draw feedback from `OnDragOver`, after the effect is decided.
- **Feedback needs a control.** `DropInsertionAdorner` and the container pseudo-classes target controls. A cell drawn by `Render` has no control to outline.
- **The drag side thinks in controls too.** `ResolvePayloads` can pick a payload from the press position, but the default preview snapshots a whole control (DD-SESSION-021; a `CreateDragPreview` override can build another, DD-SESSION-002), `:dragging` marks a control, and `DropCompleted` has only `DragOrigin` (a point) to find what to remove.
- **Placement needs the grab point.** `DropEventArgs.Position` (DD-TRANSFER-016, added 2026-11-26) gives the pointer, but placing an object so it doesn't jump needs where in the object it was grabbed, and a snapped placement preview needs a hook.

Prompted by the review of 2026-11-26: a tilemap grid sample is required, and an image editor is the second case.

## What

Three layers, each usable without the next.

**1. The hover steps become protected.** `DropOperationBase` exposes the steps every target runs: resolving the hover (`OnResolveHover`), the structural check (`OnValidateHover`), updating and clearing feedback (`OnUpdateFeedback`, `OnClearFeedback`). They keep their order (DD-DROP's flow); the collection and tree targets become ordinary users of them.

**2. Slot operations.** A *slot* is an app-defined object naming a place on the surface: a cell coordinate, a seat, a time slot. A pair of operations, `SlotDragOperation` / `SlotDropOperation`, is overridden with:

| Drag side | Drop side |
|---|---|
| `ResolveSlot(point)`: the slot under a press, or null to not drag | `ResolveSlot(point)`: the slot under the pointer, or null |
| `GetSlotBounds(slot)`: the slot's rectangle, snapshotted as the preview (by the slot operation's `CreateDragPreview`) and marked as dragging | `GetSlotBounds(slot)`: the rectangle to outline |
| `ResolvePayloads(slot)` | `CanDropAt(slot, payloads)`, with `Reject(message)` as usual |
| `RemoveFrom(slot, payloads)` on a Move, or `Swap` with what the target replaced | `TransferTo(slot, values)`: returns the replaced value, if any |

The drop target outlines the slot's bounds with a new `DropRegionAdorner` (a styled rectangle with `:error`, like the other adorners), and `DropEventArgs` and the drop info carry the slot, so a command-only target can act on it. Slots are compared with `Equals`, and a drop onto the slot it came from is rejected structurally. Swap uses the same reporting as collection replaces (DD-COLLECTION-081, 083): the target reports what it replaced, and a drag side with `SwapOnDrop` puts it in the slot the drag came from.

**3. Free placement.**
- `DragInfo` and `DropEventArgs` carry the **grab offset**: the press point relative to the drag visual (or to the slot's bounds), so the dropped object's top-left is `Position - GrabOffset`.
- A drop target can show a **placement preview** instead of the floating preview while the drag is over it: an override, `ResolvePlacement(position, grabOffset)`, returns the rectangle where the object would land, after snapping or clamping, and the session draws the preview `CreateDragPreview` built there. The floating preview reappears when the pointer leaves the target.

**Samples** (both required by this change):
- **`TilemapPage` ("Tilemap"):** a level editor. A `TileMapView` control renders a 16×12 map itself, with no child per cell, from a view model holding the tiles. A palette strip drags tiles onto cells (Copy, paints). A cell drags onto another cell (Move, swaps when the target is occupied), and dragging a tile off the map erases it (`RemoveOnDropOutside`). `CanDropAt` rejects a building on water with a message. The hovered cell is outlined by `DropRegionAdorner`.
- **`ImageEditorPage` ("Image editor"):** a canvas with a base image. Paste an image (Ctrl+V; reading the clipboard is sample code, not library code) or drop an image file from Explorer at the pointer (`platform:files` plus `Position`) to create a floating layer. Drag the layer around with a placement preview snapped to an 8-pixel grid and clamped to the canvas; "Apply" flattens it.

**What does not change:** lists, trees and single-value operations; the interaction-id, validation and effect rules.

## Decisions

- **Slots are opaque, app-defined objects.** Reason: cells, seats and time slots have nothing in common but "a place under the pointer with bounds". Rejected: integer cell coordinates (fits tilemaps only).
- **Open the existing steps rather than add parallel hooks.** Reason: the collection and tree targets already prove the steps are the right seams; a second set would drift. Rejected: keeping them `private protected` and offering only slot operations.
- **Feedback by rectangle, not by control.** Reason: a surface that renders its own content has no per-slot controls, and adding one per cell just for feedback defeats the point. A control-based surface can return its control's bounds.
- **Placement preview replaces the floating preview over its target.** Reason: two previews (one at the pointer, one at the snapped spot) is confusing; the snapped one is where the object will actually land.
- **Paste stays in the sample.** Reason: clipboard handling isn't drag and drop; the library's part is placing what arrives, whether pasted, dropped from another app or dragged within the canvas.
- **Both samples ship.** Reason: they exercise different halves, discrete slots and continuous placement. Either alone would leave one half unproven.
- **Names.** Agreed 2026-11-29: the hover steps are `OnResolveHover`, `OnValidateHover`, `OnUpdateFeedback` and `OnClearFeedback`; the slot operations are `SlotDragOperation` / `SlotDropOperation` with `ResolveSlot` and `GetSlotBounds`; the placement hook is `ResolvePlacement`, and the grab point is `GrabOffset`, matching `CreateDragPreview`'s parameter. Rejected: the internal step names, `Surface…` and `Region…` operations, `GetPlacementBounds` and `GrabPoint`.
- **Drags within one control use the platform drag loop.** Agreed 2026-11-29. Moving the editor's layer is a drag like any other (cursor effects, Esc cancels, the placement preview). Rejected: a capture-based move inside one control, a second drag path to spec and test.
- **The editor pastes bitmaps.** Avalonia 12.2 reads them from the clipboard (`IClipboard.TryGetBitmapAsync`, `DataFormat.Bitmap`); the manual check confirms it on Win32.

## Spec changes

**DD-DROP**: the hover steps are protected and documented as the flow's extension points (requirements on their order stay as they are; DD-COLLECTION and DD-TREE become users of them).

**DD-TRANSFER**: `DragInfo` and `DropEventArgs` gain the grab offset; `DropEventArgs` and the drop info gain the slot.

**DD-SESSION**: the preview can be a region of the drag visual (a snapshot factory the slot drag side's `CreateDragPreview` uses), and can be replaced by a target's placement preview while over that target.

**DD-ADORNERS**: `DropRegionAdorner`.

**New spec** `dragdrop/surface.md` (DD-SURFACE): slot operations, slot resolution, structural rejection of self-drops, swap, removal on Move and outside drops.

ARCHITECTURE §5 and CLAUDE.md: the two pages and the slot operations.

## Tasks

Each task first writes the listed tests and confirms they fail, then changes the code, updates the spec and cites the tests.

1. ~~**Protected hover steps.**~~ Done: DD-DROP-047, the decisions "The hover steps are protected" and "The hover steps take the `On` prefix", an edge case (an override that skips the base), and DD-COLLECTION-023 now names `OnValidateHover`. The collection and tree targets override them as protected members; `ShowsDropAdorner`, `BeginCompleteDrop` and the other internal steps stay `private protected`. The collection's `OnValidateHover` combines with the base's.
   - `DropTargetTests.ACustomHoverStepRunsBeforeValidationOnEveryEvent`
2. ~~**Grab offset.**~~ Done: DD-TRANSFER-017 and 018, the decision "The grab offset travels with the drag", an edge case (zero in `DragStarted` and when a `DoDragDrop` override skips the base), and DD-SESSION-003 now says the preview's offset without a drag visual is measured from the attached control (it was zero; `WithoutADragVisualThePreviewUsesTheAttachedControlsLayer` changed to match). `DragInfo.GrabOffset` has an internal setter, like `Payloads`; `DropEventArgs.GrabOffset` is an init property rather than a constructor parameter. The slot drag side will measure it from the slot's bounds (task 4).
   - `EndToEndTests.TheDropSeesWhereTheDraggedVisualWasGrabbed`
3. ~~**Region preview and region adorner.**~~ Done: DD-SESSION-028 and DD-ADORNERS-027, 028 (018 now covers the region adorner's zero fade), the decisions "A region preview is a factory, `ForRegion`" and "The region adorner is the rectangle", and an open item (right-to-left targets untested). `ForRegion(source, region, grabOffset, payloadCount)` takes the grab offset relative to the source, like `Create`, renders the source and crops the region; `DropRegionAdorner.Update(Rect)` places the adorner itself through its margin and size, styled by a built-in theme like the highlight's. `DropAdornersAreNotHitTestableAndRefuseDrops` gained a row for it.
   - `DragSessionTests.APreviewCanShowARegionOfTheDragVisual`
   - `DropAdornerTests.TheRegionAdornerOutlinesItsRectangle` (pixel test)
4. ~~**Slot operations.**~~ Done: the new spec DD-SURFACE (001 to 012, its decisions and edge cases), DD-TRANSFER-019 (`DropEventArgs.Slot`) and DD-ADORNERS-029 (the region adorner sits beside the target's own adorner). Names beyond the settled ones: `RemoveFrom(slot, payloads, replacement)` is one hook for removing and swapping; `CanDropAt(e, slot, payloads)`; `TransfersPayload` opts into `TransferTo`, as on collections; `DraggedSlot` marks the dragged slot instead of `:dragging`, since the drag has no drag visual; `SlotDropAdorner`, `HoveredSlot`, `SlotDragInfo` and `SlotDropInfo`. Internal hooks: `ResolveGrabOffset` on the drag side, `CommandSlot` on the drop side, and a placement hook in `DropAdornerBase`. Added `DroppingOffTheSurfaceRemovesFromTheSourceSlot` with the listed tests, and later `APressOnNoSlotOrAnEmptySlotStartsNoDrag`, `ACopyLeavesTheSourceSlot` and `SwapOnDropDefaultsToFalse`, which passed at once, as guards.
   - `SurfaceTests.ThePressedSlotsPayloadIsDragged`
   - `SurfaceTests.TheHoveredSlotIsOutlinedAndValidated`
   - `SurfaceTests.DroppingOnTheSourceSlotIsRejected`
   - `SurfaceTests.AMoveRemovesFromTheSourceSlot`
   - `SurfaceTests.SwapOnDropTradesTheTwoSlots`
   - `SurfaceTests.ACommandOnlySurfaceReceivesTheSlot`
5. ~~**Placement preview.**~~ Done: DD-DROP-048 and DD-SESSION-029 (DD-SESSION-006 now defers to it), the decisions "A placement is a point, offered only while valid" and "A placement preview replaces the floating preview over its target", and an edge case (nested targets: the innermost wins). `ResolvePlacement(position, grabOffset)` returns a `Point?`, the top-left, rather than a rectangle, since the preview keeps its size. Each valid DragEnter or DragOver offers the placement in `Internals/DragPlacements`, keyed weakly by the event args, and the session's window handler consumes it. Added `ARejectedDragKeepsTheFloatingPreview`.
   - `DragSessionTests.ATargetsPlacementPreviewReplacesTheFloatingPreview`
   - `DragSessionTests.LeavingTheTargetRestoresTheFloatingPreview`
6. ~~**`TilemapPage`**~~ Done, as described, plus Ctrl to copy within the level. The palette is a 1×7 `TileMap` in the same `TileMapView`, dragged by the same `TileDragOperation` with `AllowedEffects="Copy"`; an empty cell (after an erase) draws gray. The sample theme styles `DropRegionAdorner` and its `:error` with the sample's accent and tag brushes. The page loads with no binding errors; the drags are for the manual check (task 8). The tab strip now wraps to a second line at the default window width.
7. ~~**`ImageEditorPage`**~~ Done, as described. The base image is a scene drawn by a `PictureView`, and Apply adds the layer to the images it draws on top. Ctrl+V uses the platform's paste gesture, and a Paste button does the same. Four sample images drawn in code (boat, cloud, star, balloon, on transparent backgrounds) are chips: dragging one onto the canvas makes it the layer, centered where its preview (the image itself) showed it snapped (the canvas's `OnResolveHover` notes the sample, so `ResolvePlacement` knows its size), and its Copy button puts it on the clipboard, so a paste needs no image from elsewhere. A large image is scaled to fit 60% of the canvas, and a new paste or drop replaces a layer not yet applied (its bitmap isn't disposed, because an in-process paste can return a sample's own bitmap). The canvas is a command-only `CanvasDropOperation` (for `app:layer` and `platform:files`) that rejects drops without an image file with a message; the layer's drag is an empty `DragOperationBase` subclass, so a Move removes nothing and the command moves the layer. The page loads with no binding errors; pasting and the drags are for the manual check.
8. **Manual check on the Win32 sample.** Paint, move, swap and erase tiles, and see a rejection (checked 2026-11-29, DD-SURFACE-013); paste an image and drop one from Explorer, drag it with snapping, and apply it.
9. **Close.** Names settled, specs cite every test, this proposal is deleted.

## Open questions

None. Settled 2026-11-29: the names (see Decisions), the platform drag loop for drags within one control, and clipboard bitmaps.