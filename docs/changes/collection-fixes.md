# Collection fixes: reorder selection, `:dragging` on recycled containers, read-only collections

## Why

Three bugs, found by probing the library with headless end-to-end drags on 2026-11-26:

- **A reorder clears the selection.** Dragging `a` below `c` in a `ListBox` of `a,b,c,d` gives `b,c,a,d` with nothing selected. Pressing an unselected item selects it (DD-DRAG), so every single-item reorder ends with the moved item deselected, and a multi-item reorder loses the whole selection. The collection also sees `Add` then `Remove`, because the target inserts (DD-COLLECTION-025) and the source removes (DD-COLLECTION-007). A probe showed `ObservableCollection.Move` **also** deselects the moved item, because Avalonia's selection model handles a move as a removal plus an insertion. So switching to `Move` alone does not fix it.
- **`:dragging` lands on the wrong items in virtualized lists.** With items 0–2 of a 200-item `ListBox` selected and dragged, scrolling during the drag (auto-scroll does this) left `:dragging` on the recycled containers now showing items 58 and 59, and the dragged items lost it. The session sets the pseudo-class on container instances when the drag starts (DD-COLLECTION-005, DD-SESSION-001), and virtualization reuses those instances for other items.
- **Read-only and fixed-size collections are accepted while hovering, then throw on drop.** A `ReadOnlyObservableCollection` target throws "Collection is read-only" and an array target throws "Collection was of a fixed size", both `NotSupportedException` from `Insert`. `CanTransfer` (DD-COLLECTION-048) never checks `IList.IsReadOnly` or `IsFixedSize`. On Win32 the exception becomes a logged `COMException` and `DragFailed`, so the user sees a valid insertion line and then nothing happens. Trees are the most exposed: `TreeDropOperation.TransfersPayload` is always true and its collections come from the tree, which DynamicData-style view models expose as read-only. A read-only *source* has the same problem on the drag side: `RemoveAt` throws in `DropCompleted` after the target already inserted, leaving the item in both places.

## What

**Reorders keep their selection.** When a Move drop lands in the control the drag started from, on a `ListBox` or `TreeView`, the items that were selected and dragged are selected again in their new positions once the drag source has removed the originals. A single-item reorder therefore leaves the moved item selected, as it was after the press. Drops into another control still don't select anything (the decision "The library does not select the dropped items" is narrowed to cross-control drops, see Decisions).

**`:dragging` follows the dragged items, not containers.** While a drag from a collection or tree runs, every container that shows a dragged item has `:dragging`, including containers realized during the drag, and a container recycled to show another item loses it. The drag source tracks the dragged items' display indexes and listens to its items control's container lifecycle (`ContainerPrepared`, `ContainerIndexChanged`, `ContainerClearing`). The pressed container stays as it is: Avalonia keeps the focused container realized.

**Collections that can't change are never changed.**
- Drop side: `CanTransfer` is false when the location's collection is read-only or fixed-size, for flat and tree targets alike. Per DD-DROP-038, the drag is then valid only where `PayloadCommand` can execute, so an app that owns its collections (a DynamicData `SourceList` behind a read-only view) handles the drop in its command, and a target with no command shows the drag as invalid instead of failing on drop.
- Drag side: the drag source never removes from a read-only or fixed-size collection and logs a Warning under `DragDrop` instead, and the built-in targets don't transfer a Move whose originals sit in one, so a library transfer never duplicates an item. Commands still run with `Effect = Move`, so an app that owns its collections completes the move itself; Ctrl still copies.

**Reorders within one collection use `Move`.** When a Move drop would insert the dragged items back into the collection every one of them came from, and that collection has a public `Move(int, int)` method (`ObservableCollection<T>`, `AvaloniaList<T>`, DynamicData's `ObservableCollectionExtended<T>`), the target moves them with it instead of inserting copies for the source to remove. Observers get one `Move` notification per item that changes place (none for an item dropped where it already is). Containers are not kept: Avalonia's `VirtualizingStackPanel` handles `Move` as a removal plus an insertion and recycles the moved item's container either way. The drop info says the items were moved (`CollectionDropInfo.MovedWithinCollection`), so the drag source removes nothing. Every other drop (another collection, mixed origins, a stale recorded index, a collection without `Move`, a Copy) inserts and removes as today.

**What does not change:** removal rules for writable collections (DD-COLLECTION-008, 009, 044) outside same-collection reorders, the order of transfer, report and command, and what cross-control drops do with selection.

## Decisions

- **Restore the selection explicitly.** The drag source reselects the dragged items after removing the originals. Reason: Avalonia's selection model deselects moved items on both `Add`+`Remove` and `Move`, so no change to how the collection is mutated keeps it. Rejected: switching to `Move` and relying on Avalonia (the probe disproved it).
- **Only reorders within one control keep their selection.** Reason: the user's selection in that control is the thing they dragged, so keeping it is not a choice about the target's selection; what a different target should select remains an app decision. The collection spec's decision "The library does not select the dropped items" is reworded to "into another control".
- **Track dragged items by display index.** Containers are matched by the index they show, recorded at drag start. Reason: indexes are exact for value payloads that repeat (the sample's Guids), and collections don't change during a drag. Rejected: matching containers by item equality, which marks every equal item.
- **Unchangeable collections fail validation, not the drop.** Reason: a drop that would throw is a drop that would do nothing, which DD-DROP-038 already rejects while hovering. Rejected: catching the exception at drop time (the user already saw a valid insertion line).
- **No message for an unchangeable target.** Reason: the other "would do nothing" rejections have none, and the condition is a developer error (wiring a read-only `TargetCollection` without a command).
- **Read-only sources: skip, warn and don't transfer** (settled 2026-11-26). Rejected: stripping Move at drag start (a Move-only source can't drop anywhere, and DynamicData tree reorders need a subclass); only skipping and logging (duplicates whenever the target transfers).
- **The target performs a same-collection reorder** (settled 2026-11-26: include `Move` in this change). Reason: only the target knows the location, and the source still knows nothing about the target's kind: it reads one flag on the drop info. The split "target inserts, source removes" is kept for every drop that isn't a reorder. Rejected: the target reporting a requested move for the source to perform (the source would need the location and the move algorithm, and `DropCompleted` would no longer follow the transfer).
- **`Move` is found by its signature.** The library calls a public instance `Move(int, int)` through reflection, looked up once per collection type. Reason: `IList` has no move, and the common observable collections share that method but no interface. Rejected: `ObservableCollection<T>` only (misses `AvaloniaList<T>` and DynamicData); a public overridable hook (more API before a consumer needs it; easy to add later).
- **All or nothing.** `Move` is used only when every payload's recorded origin is in the location's collection and still holds an equal item. Reason: a half-moved, half-inserted drop needs both reports at once, and these conditions are exactly the ones under which the moves are exact.
- **Reorders bypass `TransferPayloadIndexed`.** A subclass that overrides the insert hooks sees them called for every drop except same-collection reorders. Nothing in the library or sample overrides them today.

## Spec changes

**DD-COLLECTION**
- Added: "When a Move drop lands in the control the drag started from, and that control is a `ListBox` or `TreeView`, the drag operation shall, after removing the originals, select every dragged item that was selected when the drag started."
- Changed **DD-COLLECTION-005**: "…While the drag runs, every container that shows a dragged item shall have `:dragging`, including containers realized during the drag, and a container that stops showing a dragged item shall lose it."
- Changed **DD-COLLECTION-048**: "`CanTransfer` shall be true exactly when `TransfersPayload` is true, there is a location, and the location's collection is neither read-only nor fixed-size…"
- Done: DD-COLLECTION-048 (read-only and fixed-size locations), DD-COLLECTION-054 (read-only sources); DD-DROP-040 (built-in targets don't transfer a Move out of an unchangeable collection); DD-COLLECTION-055 and 056 (reorders use `Move`, `MovedWithinCollection`), with their decisions.
- Decisions: reword "The library does not select the dropped items" to cover only drops into another control.

**DD-TREE**: the same reselection and `:dragging` rules for nodes (DD-TREE-004 references DD-COLLECTION-005). Done: DD-TREE-013 (read-only locations don't transfer; sibling reorders use `Move`).

**DD-SESSION**
- Changed **DD-SESSION-001**: the session owns `:dragging` on the drag visual; the containers a collection drag names are kept up to date by the drag operation (DD-COLLECTION-005).

## Tasks

Each task first writes the listed tests and confirms they fail, then changes the code, updates the spec and cites the tests.

1. ~~**Read-only and fixed-size targets.**~~ Done.
2. ~~**Read-only sources.**~~ Done.
3. ~~**Reorders use `Move`.**~~ Done.
4. **`:dragging` follows items.**
   - `CollectionDragTests.ScrollingDuringADragMovesDraggingWithTheItems`
   - `CollectionDragTests.ADraggedItemRealizedDuringTheDragIsMarkedDragging`
   - `TreeDragTests.ExpandingANodeDuringADragMarksDraggedChildren`
5. **Reorders keep their selection.** Reselects after the `Move` (Avalonia deselects moved items either way).
   - `EndToEndTests.ReorderingAnItemKeepsItSelected`
   - `EndToEndTests.ReorderingASelectionKeepsItSelected`
   - `EndToEndTests.MovingToAnotherListSelectsNothingThere`
   - `EndToEndTests.ReorderingANodeKeepsItSelected`
6. **Manual check on the Win32 sample.** Reorder in Simple Collections and keep the selection; drag a multiple selection in a long list while auto-scrolling and watch only the dragged rows dim.
7. **Close.** Specs cite every test, this proposal is deleted.

## Open questions

None. The flag is `CollectionDropInfo.MovedWithinCollection` (settled 2026-11-26).
