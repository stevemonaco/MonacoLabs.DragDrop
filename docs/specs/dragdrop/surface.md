---
id: DD-SURFACE
title: Slot operations
package: MonacoLabs.DragDrop
namespaces:
  - MonacoLabs.DragDrop
sources:
  - MonacoLabs.DragDrop/Operations/SlotDragOperation.cs
  - MonacoLabs.DragDrop/Operations/SlotDragOperation.props.cs
  - MonacoLabs.DragDrop/Operations/SlotDropOperation.cs
  - MonacoLabs.DragDrop/Operations/SlotDropOperation.props.cs
  - MonacoLabs.DragDrop/Info/SlotDragInfo.cs
  - MonacoLabs.DragDrop/Info/SlotDropInfo.cs
types:
  - SlotDragOperation
  - SlotDropOperation
  - SlotDragInfo
  - SlotDropInfo
tests:
  - SurfaceTests
depends:
  - DD-DRAG
  - DD-DROP
  - DD-TRANSFER
  - DD-SESSION
  - DD-ADORNERS
---

# Slot operations

## Purpose

Slot operations make a control that draws its own content, with no control per item, a drag source and a drop target: a tilemap, a seat map, a calendar. A *slot* is an app-defined object naming a place on the control, such as a cell coordinate. Both operations are abstract: a subclass resolves the slot at a point (`ResolveSlot`) and its bounds (`GetSlotBounds`). `SlotDragOperation` drags what the pressed slot holds (`ResolvePayloads(slot)`), previews the slot's region (DD-SESSION-028), marks it through `DraggedSlot`, and removes the payloads on a Move or a drop outside (`RemoveFrom`). `SlotDropOperation` resolves the hovered slot through the protected hover steps (DD-DROP-047), validates it (`CanDropAt`), outlines it with a `DropRegionAdorner` (DD-ADORNERS), and either puts the payloads in it (`TransferTo`) or leaves the drop to `PayloadCommand`. It also sets `DropEventArgs.Slot` (DD-TRANSFER-019).

## Requirements

### Dragging from a slot

- **DD-SURFACE-001** — When a press starts a drag, the slot drag operation shall resolve the slot at the press with `ResolveSlot` and drag the payloads `ResolvePayloads` returns for it, in order; a press on no slot, or on a slot whose payload list is empty, shall start no drag.
  - Tests: `SurfaceTests.ThePressedSlotsPayloadIsDragged`, `SurfaceTests.APressOnNoSlotOrAnEmptySlotStartsNoDrag`
- **DD-SURFACE-002** — The drag's info shall be a `SlotDragInfo` whose `Slot` is the pressed slot, and its `GrabOffset` shall be the press relative to the top-left of the slot's bounds.
  - Tests: `SurfaceTests.ThePressedSlotsPayloadIsDragged`
- **DD-SURFACE-003** — The drag shall have no drag visual, so no control gets `:dragging`; its preview shall be a region preview of the slot's bounds (DD-SESSION-028) in the attached control's adorner layer, and `DraggedSlot` shall be the slot while the drag runs and null once it has ended.
  - Tests: `SurfaceTests.ThePressedSlotsPayloadIsDragged`
- **DD-SURFACE-004** — When a drag completes with Move, the slot drag operation shall call `RemoveFrom` with the drag's slot, its payloads and, when `SwapOnDrop` is set, the drop info's `ReplacedPayload`, otherwise null. Other effects shall remove nothing.
  - Tests: `SurfaceTests.AMoveRemovesFromTheSourceSlot`, `SurfaceTests.SwapOnDropTradesTheTwoSlots`, `SurfaceTests.ACopyLeavesTheSourceSlot`
- **DD-SURFACE-005** — When `RemoveOnDropOutside` is set and the drag is dropped where no drop target lives (DD-SESSION), the slot drag operation shall call `RemoveFrom` with the drag's slot, its payloads and null.
  - Tests: `SurfaceTests.DroppingOffTheSurfaceRemovesFromTheSourceSlot`
- **DD-SURFACE-006** (inherited) — When `SwapOnDrop` is not set, it shall be false.
  - Tests: `SurfaceTests.SwapOnDropDefaultsToFalse`

### Dropping onto a slot

- **DD-SURFACE-007** — On every DragEnter, DragOver and Drop of a drag meant for it, the slot drop operation shall resolve the slot under the pointer with `ResolveSlot` (`HoveredSlot`) and, before `CanDrop`, reject a drag over no slot and otherwise run `CanDropAt` with the slot and the in-process payloads (or a platform drag's files or text), so a message passed to `Reject` reaches `ErrorMessage`.
  - Tests: `SurfaceTests.TheHoveredSlotIsOutlinedAndValidated`
- **DD-SURFACE-008** — The slot drop operation shall accept drags from its own control (`AllowsSelfDrop`), and reject, with no message, a drag from its own control over the slot the drag started from (compared with `Equals`).
  - Tests: `SurfaceTests.DroppingOnTheSourceSlotIsRejected`
- **DD-SURFACE-009** — While a slot is hovered, `SlotDropAdorner` (a `DropRegionAdorner` created on attach when none is set) shall cover the slot's bounds on the attached control, with `IsDropValid` equal to the validation result; it shall be hidden while no slot is hovered and when the hover ends.
  - Tests: `SurfaceTests.TheHoveredSlotIsOutlinedAndValidated`
- **DD-SURFACE-010** — The target-wide `DropAdorner` shall show only while the drag is invalid and `ErrorMessage` is not empty, alongside the slot's outline, so a valid drag shows only the outline.
  - Tests: `SurfaceTests.TheHoveredSlotIsOutlinedAndValidated`
- **DD-SURFACE-011** — When `TransfersPayload` is true, an accepted in-process drop shall call `TransferTo` with the hovered slot and the values (DD-DROP-026), and report a `SlotDropInfo` with that slot, `IsReplace` true and `TransferTo`'s return value as `ReplacedPayload`.
  - Tests: `SurfaceTests.AMoveRemovesFromTheSourceSlot`, `SurfaceTests.SwapOnDropTradesTheTwoSlots`
- **DD-SURFACE-012** — When `TransfersPayload` is false, the default, the slot drop operation shall transfer nothing, so a drag is valid only where `PayloadCommand` can execute (DD-DROP-038); the command's `DropEventArgs.Slot` shall be the hovered slot, and the drag side shall receive a `SlotDropInfo` with that slot, `IsReplace` false and no `ReplacedPayload`.
  - Tests: `SurfaceTests.ACommandOnlySurfaceReceivesTheSlot`

### Sample

- **DD-SURFACE-013** — On the Tilemap sample, painting from the palette, moving a tile, swapping two tiles, Ctrl-copying, erasing a tile by dropping it off the map, and a building rejected on water with its message shall work, with the hovered cell outlined and the dragged cell faded.
  - Tests: manual — Win32, `samples/DragDropSample/TilemapPage`. Checked 2026-11-29.

## Invariants

- `RemoveFrom` runs at most once per drag: on a Move's `DropCompleted` or on a drop outside, never both.
- A slot drop never runs `TransferTo` for the slot the drag came from on the same control.

## Edge cases

- With `DragPreviewTemplate` set, the slot drag operation shows the template instead of the region, centered under the pointer, because the drag has no drag visual (DD-SESSION-024), or held at `DragPreviewGrabPoint` when it is set (DD-SESSION-031). Without a template, the region preview ignores `DragPreviewGrabPoint`.
- A Move whose drag carries an original in a collection the drag side can't take it out of doesn't transfer (as DD-DROP-040 says for the other targets), so it is valid only where `PayloadCommand` can execute.
- `SwapOnDrop` swaps with whatever the target reports as replaced, so a slot dropped onto an `ItemDropOperation` takes its previous value, and onto a collection replace (DD-COLLECTION-081) the replaced item. A target that replaced nothing reports null, and the slot is emptied. The other way round, a list with `SwapOnDrop` takes the slot's previous value into the dragged item's place (DD-COLLECTION-083).
- A copy onto the same control (Ctrl, DD-EFFECTS) puts the payloads in the hovered slot and leaves the source slot as it was.
- A press on a slot is tracked and handled as on any drag source (DD-DRAG), even when it starts no drag; a control that also handles presses itself sees them only with `HandledEventsToo`.

## Threading and lifetime

- UI thread only. `DraggedSlot` is set when the platform drag starts and cleared when it returns, after the drop's `DropCompleted` and before `OnDroppedOutside`.
- The operations hold slots only for the drag or hover that uses them: the drag info keeps the drag's slot, and `HoveredSlot` is cleared when the hover ends.

## Platform behavior

- No platform-specific behavior beyond the drag source's and drop target's (DD-DRAG, DD-DROP).

## Decisions

- **Slots are opaque, app-defined objects.** Agreed 2026-11-29 (custom-surfaces). Reason: cells, seats and time slots have nothing in common but "a place under the pointer with bounds". Rejected: integer cell coordinates (fit tilemaps only); generic operations typed by slot (a palette and a map have different slot types, the drop side compares a drag's slot it didn't type, and the info types would need type parameters too).
- **Feedback by rectangle, not by control.** The slot is previewed by its region (DD-SESSION-028) and outlined by a `DropRegionAdorner`. Reason: a surface that renders its own content has no per-slot controls, and adding one per cell just for feedback defeats the point. A control-based surface can return its control's bounds.
- **The dragged slot is a property, not `:dragging`.** The drag has no drag visual, and `DraggedSlot` names the slot, so the control draws it as dragged, bound one way to source like `IsDragging`. Reason: `:dragging` on the whole surface would style every cell. Rejected: the attached control as the drag visual.
- **One removal hook with a replacement.** `RemoveFrom(slot, payloads, replacement)` empties the slot or, with `SwapOnDrop`, leaves the target's replaced value in it. Reason: a slot holds one thing, so removing and swapping are both "set the slot", and one method keeps the subclass small. Rejected: separate remove and swap hooks.
- **Swap reuses the replaced-value report.** The target returns what it replaced from `TransferTo`, reported as `ReplacedPayload`, as single-value targets and collection replaces do (DD-COLLECTION-083). Reason: the drag side then swaps with any target, not only slots.
- **The source slot is rejected structurally.** A drop onto the slot the drag came from is invalid in the hover step, before `CanDrop`, with no message. Reason: it would replace the payload with itself and then let the drag side empty the slot, as a single-value target dropped on itself would. Rejected: an error message (the user is just starting the drag there).
- **The highlight shows only to carry a message.** Reason: the slot's outline is the feedback, and tinting the whole surface on every valid hover hides the cells; the highlight's badge is still where a rejection explains itself. The region adorner therefore sits beside the target's own adorner (DD-ADORNERS-029).
- **Transfers are opt-in.** `TransfersPayload` is false unless overridden, as `CanTransfer` is on the base. Reason: a target that doesn't implement `TransferTo` must not accept drags it can't complete. Rejected: inferring it from an override (not observable).
- **Names.** Agreed 2026-11-29 (custom-surfaces): `SlotDragOperation` / `SlotDropOperation`, `ResolveSlot` and `GetSlotBounds`. Reason: "slot" fits cells, seats and time slots alike. Rejected: `Surface…` operations (free placement is a surface too), `Region…` (sounds continuous, not discrete).
- **The press-based `ResolvePayloads` is sealed.** Subclasses override `ResolvePayloads(slot)`. Reason: the slot resolved from the press is what the drag info, grab offset and preview use, so a second way to pick payloads could disagree with them.

## Non-goals

- Free placement on a continuous surface; that is the placement preview (DD-SESSION).
- Dragging several slots at once.

## Open items

- None.
