# Swaps with fixed slots

## Why

Inventory screens, hotbars, equipment slots, seating charts and dashboards with a fixed set of widget slots share one shape: a fixed number of places, each holding one thing or nothing, where dropping onto an occupied place trades the two. The library has every piece of that (replace onto items, DD-COLLECTION-081; `SwapOnDrop` on lists, single values and slots; slot operations, DD-SURFACE) except where the pieces meet:

1. **Fixed-size lists are command-only.** A hotbar is naturally an array (`ItemViewModel?[8]`). Transfers need a changeable collection (DD-COLLECTION-048), so an array can't take a replace even though its indexer supports one (Edge cases: "a fixed-size list such as an array of slots is command-only, although its indexer could replace"). Moving out of one is never completed by the built-in targets either (DD-DROP-040), and the drag side never touches it (DD-COLLECTION-054). An app has to write the swap in commands on both sides.
2. **A list can't swap with a single value or a slot.** The drag side of a list swaps only when a *collection* target replaced an item (DD-COLLECTION-083). Drag a sword from the inventory list onto the "equipped weapon" slot and the old weapon is discarded instead of going back into the list. `IsReplace` moved to `DropInfo` before 0.7 so that this could be fixed later without a break (DD-TRANSFER, "Every target reports a replace"); the single-value and slot targets already set it.

Prompted by two backlog candidates: replace into fixed-size lists, and `SwapOnDrop` from a list onto a single-value target.

### Value

- **Game and editor UIs without glue code.** A hotbar bound to an array, an inventory list and an equipped slot then trade items through `OntoAction="Replace"` and `SwapOnDrop`, the same settings that already work between `ObservableCollection`s.
- **Swaps work between every kind of place.** Lists, single values and slots already *report* a replace the same way; the list's drag side becomes the last one to *honor* it, so any source with `SwapOnDrop` swaps with any target that replaced something.
- **Fixed-size means fixed size.** Moving out of an array empties the slot instead of being refused, which is what a hotbar user expects and what the library can do safely without changing the array's length.

## What

**Replace into fixed-size lists.** A flat list target in `OntoAction="Replace"` may replace an item of a fixed-size, writable collection such as an array. Read-only collections, such as a `ReadOnlyCollection<T>`, stay excluded. Inserts into it, and drops between its items, stay refused as today: its size can't change.

**Moving out of a fixed-size list.** On a Move whose original sits in a fixed-size, writable collection, the drag side sets the original's index to the drop's `ReplacedPayload` when `SwapOnDrop` is set and the target replaced something, and otherwise to null (an empty slot), instead of logging a Warning and leaving the original (DD-COLLECTION-054). The built-in targets then transfer such a Move rather than refusing it (DD-DROP-040), since the source can complete it. Read-only collections keep today's behavior.

**List to single value or slot.** The collection drag side swaps on any `DropInfo` whose `IsReplace` is true, not only on a `CollectionDropInfo`: with `SwapOnDrop` and a Move of one item, the replaced value takes the original's place in the list.

**Sample:** a loadout section on the Drop onto page: an 8-slot hotbar (a horizontal `ListBox` in `Onto` mode with `Replace`), an inventory list, and an equipped slot (`ItemDropOperation`). Items move and swap between all three, and dragging a hotbar item onto empty inventory space leaves its slot empty. The hotbar is bound to a `SlotCollection<T>`, a fixed-size list that notifies: changed during implementation, because an array raises no change notifications, so a `ListBox` bound to one never shows a swap. The library treats both the same. The sample allows only Move; Copy onto an item is covered by DD-COLLECTION-081's tests.

**What does not change:** inserts into fixed-size lists, read-only collections, swaps between two changeable lists, and the slot operations' own swap (DD-SURFACE-004).

## Decisions

- **Fixed-size isn't read-only.** `IList.IsFixedSize` without `IsReadOnly` means the indexer works, and replacing keeps the size. Reason: arrays are the natural backing for slots, and DD-COLLECTION-048 grouped the two flags only because both break `Insert`. Rejected: requiring an `ObservableCollection` of nullable slots (works, but makes apps model fixed slots as a resizable list).
- **Emptying a fixed slot writes null.** Reason: the slot keeps its position, and null is how the library already represents an empty single value and an empty slot. Value-type elements (`int[]`) have no null; see Open questions.
- **The drag side reads `DropInfo.IsReplace`.** Reason: every target kind reports a replace the same way now, so the list's drag side no longer needs to know what kind of target it dropped on (DD-COLLECTION, "The drag side removes the payload": the source doesn't depend on the target's type).
- **A swap with nothing removes from a list that can shrink.** Added during implementation: swapping onto an empty single value or slot would otherwise put null into an inventory list. A fixed-size list gets the null, which empties the slot.

## Spec changes

**DD-COLLECTION** (collection.md):

- Changed DD-COLLECTION-048: `CanTransfer` is also true over an item in `OntoAction` `Replace` when the location's collection is fixed-size but not read-only.
- Changed DD-COLLECTION-054: removal still never changes a read-only collection, but for a fixed-size, writable one it writes null at the picked index instead of removing, and doesn't log.
- Changed DD-COLLECTION-083: "completes with a `DropInfo` whose `IsReplace` is true", any target kind.
- Added DD-COLLECTION-089, the manual check.
- Edge cases: the fixed-size line is replaced by the new behavior; value-type lists; swapping with an empty place.

**DD-DROP** (drop-target.md): changed DD-DROP-040 to exclude only read-only collections.

**DD-ITEM**, **DD-SURFACE**: no requirement changes; their Decisions note that a list now swaps with them.

## Tasks

1. Collection drag side: swap on `DropInfo.IsReplace`.
   Tests (`EndToEndTests`): `SwappingAListItemOntoASingleValueTradesThem`, `SwappingAListItemOntoAnOccupiedSlotTradesThem`, `MovingAListItemOntoAnEmptySingleValueRemovesIt`.
2. Fixed-size lists: `CanTransfer` for replaces, removal writing null, DD-DROP-040.
   Tests (`CollectionDropTests`, `CollectionRemovalTests`, `EndToEndTests`): `AFixedSizeListTakesAReplace`, `AFixedSizeListStillRefusesInserts`, `MovingOutOfAFixedSizeListEmptiesTheSlot`, `SwappingWithinAFixedSizeListExchangesTheItems`, `AReadOnlyListIsStillNeverChanged`, plus one for value-type arrays as the open question settles.
3. Sample: the loadout section.
4. Manual check on Win32: every pairing of hotbar, inventory and equipped slot, with and without an occupied target; Ctrl-copy into the hotbar.
5. Update DD-COLLECTION, DD-DROP, DD-ITEM, DD-SURFACE and `CLAUDE.md` (collection operations).

## Open questions

- None. Value-type lists keep today's behavior (no transfer of a Move, a Warning), and the sample is on the Drop onto page.
