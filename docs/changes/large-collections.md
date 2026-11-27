# Large collections: map selections in one pass, resolve once, follow live collections, cache per hover

## Why

The Large Collection sample page (2026-11-26) and a headless Release benchmark showed where the library's cost grows with the size of a list. Lists bound directly to their collection skip index mapping and were fine. Filtered and sorted views (DD-COLLECTION-049, 050) were not:

- **Dragging a selection out of a filtered or sorted view scales with selection × collection.** Each selected row's display index is mapped by `DisplayIndexMap.ToCollectionIndex`, which scans the view up to the row and then the collection, so a drag start costs one full scan per row. It also happens twice, because `ResolvePayloads` and `CreateMetadata` each resolve the dragged items. Measured per resolution: 100 rows in 100k took 14 ms, 1,000 in 100k took 146 ms, 100 in 1M took 118 ms and 1,000 in 1M took 482 ms. On the sample page (Debug, 1M rows), dragging 1,000 random rows took about a second to start, and 10,000 had not started after more than 30 seconds. Ctrl+A on a large filtered list freezes the app.
- **Each hover over a filtered view scans the collection.** `ResolveTargetIndex` runs on every DragOver, even when the pointer stays on the same row: 0.46 ms at 100k and 2.8 ms at 1M (Release, near the end of the view), and about 7 ms per hover at 1M in the sample's Debug build.
- **Each hover re-reads every payload from the drag data.** `WouldDoSomething` calls `TryGetPayloads`, which reads one data transfer item per payload: 1.6 ms for 1,000 payloads, 3.7 ms for 10,000 and 5.8 ms for 100,000, on every DragOver.

- **A collection that changes during a drag makes every recorded index stale.** The library assumes collections don't change during a drag, and checks each recorded index before trusting it (DD-COLLECTION-008, 055), so a live feed (rows arriving at the top while the user drags) never removes or moves the wrong item. But each stale index then falls back to its own scan of the collection (DD-COLLECTION-009), so a large drag from a live feed pays selection × collection again, at drop time; a `Move` reorder falls back to insert and remove; and `:dragging` (DD-COLLECTION-005) and a per-hover memo would point at the wrong rows.

Drops themselves were cheap where nothing needed mapping: about 400 rows dropped into the 1M list took about 8 ms.

## What

**A selection is mapped in one pass.** When a drag from a filtered or sorted view carries several items, their display indexes are mapped together: the view is read once up to the last requested row, and the collection once, matching equal items by occurrence exactly as DD-COLLECTION-050 does for one index. A drag start then costs one scan of each, whatever the selection's size. The overridable drag-side hook becomes a batch hook, `ResolveSourceIndexes(IList collection, IReadOnlyList<int> displayIndexes)`, replacing `ResolveSourceIndex`; a pressed-item drag calls it with one index.

**A drag start resolves its items once.** `ResolvePayloads` and `CreateMetadata` share one resolution of the dragged items for the same press, so the mapping and the selection walk run once.

**Recorded indexes follow the collection while the drag runs.** Mapping at drag start happens in one UI-thread call, so it always sees the view and the collection in step; only the time between drag start and drop can make an index stale. For every source collection that implements `INotifyCollectionChanged`, the drag operation listens for the drag's duration and rebases the recorded indexes of `CollectionDragInfo.Items`: an insert at or before an original shifts it up, a removal before it shifts it down, removing or replacing the original itself forgets its index, a move is a removal then an insert, and a Reset forgets every index. The display indexes behind `:dragging` follow the attached control's items the same way for rows that aren't realized. Collections that don't notify keep today's behavior: the index is checked before it's trusted. Removal's fallback for forgotten or stale indexes finds every such original in one pass over the collection instead of one pass each.

**A hover maps each row once.** The drop operation remembers what `ResolveTargetIndex` returned for each display index during a hover and reuses it while the pointer stays on, or returns to, that row. The memory is cleared when the hover ends, after a drop, whenever the target collection or the control's items report a change, and, for collections that don't notify, when the count of either changes.

**Payloads are read from the drag data once per drag.** The base `TryGetPayloads` keeps the values it read from a drag's data transfer and reuses them for later events of the same drag. Overrides of `TryGetPayloads` still run on every call, so payload transforms keep working.

**What does not change:** the mapping rules (DD-COLLECTION-049, 050), which items a drag carries, when `ResolveTargetIndex` is consulted for a new row, the drop flow's order, the check of every index before it's trusted, and the per-item inserts and removals through `IList`.

The sample's Large Collection page gets a "Live feed" toggle that inserts a row at the top of the collection several times a second, to drag from and into a changing list.

## Decisions

- **Map by item, not by index, in one pass.** The batch groups the requested rows by item (hashing by `Equals`/`GetHashCode`), counts each requested item's occurrences while reading the view, then reads the collection once to find each occurrence. Reason: it keeps the occurrence rule exact for repeated values (the sample's Guids) at O(view + collection) cost. Rejected: a full display-to-collection index map per drag (allocates for every row, not just the dragged ones); sorting requests by display index and merging (still needs the occurrence counts, so no simpler).
- **Equal items must hash equally.** The batch looks items up by `GetHashCode`, so a type that overrides `Equals` without `GetHashCode` (which the compiler warns about) may map differently from the single-index rule. Reason: hashing is what makes one pass possible.
- **Replace `ResolveSourceIndex` with a batch hook** (settled 2026-11-26). Reason: a per-item hook forces per-item cost on views that could answer for a whole selection, and keeping both means two hooks a subclass must override consistently. The package is pre-1.0 (`PublicAPI.Shipped.txt` is empty), so the break is acceptable. Rejected: keeping the per-item hook and detecting overrides (reflection on every drag); keeping both hooks.
- **Rebase indexes from change notifications rather than re-mapping at drop.** Reason: a notification says exactly how positions moved, so following it costs O(dragged items) per change and keeps indexes exact, duplicates included; re-mapping at drop would need the view and collection to still agree on which equal item was dragged, which a live feed breaks. Rejected: re-mapping every original by equality at drop (picks the first equal item, not the dragged one); snapshotting the collection at drag start (O(collection) memory per drag).
- **`CollectionDragInfo.Items` reflects the current indexes.** The list the drag operation creates is updated in place as the collection changes, so `PayloadCommand` and `DropCompleted` see indexes valid at drop time. A `CollectionDragInfo` built by app code with its own list is left alone. Reason: an index that was valid at drag start is useless to a command running after the collection changed. Rejected: a separate internal index store (the drop side's `Move` check and commands would read stale indexes).
- **Forgotten indexes fall back to equality, as stale ones do today.** Removing or replacing an original during the drag forgets its index; at drop, removal looks for an equal item and removes nothing if there is none. Reason: the item the user dragged is gone, and removing an equal stranger would be wrong only for repeated values, which DD-COLLECTION-009 already accepts.
- **The drop side keeps its per-index hook and memoizes its results.** `ResolveTargetIndex` maps one row at a time by nature, and remembering its answers per hover helps overrides too. Reason: crossing rows is the only time a new answer is needed. Rejected: building the whole map when a hover starts (a hitch on enter for large lists); making the single mapping faster (still O(collection) per row change).
- **The memo listens for changes where it can.** It's cleared by any change notification from the target collection or the control's items, and otherwise by a count change. Reason: a live feed changes positions under the pointer; a changed count is the cheap signal left for collections that don't notify. The existing decision "collections don't change during a drag" is narrowed to collections that don't notify.
- **Cache the raw values, not the typed result.** The base `TryGetPayloads` caches the object list read from the data transfer, keyed by the data transfer instance; the type check and cast still run per call. Reason: the reads are the expensive part, and overrides that transform payloads keep running. Rejected: caching in the drop flow, which would freeze an override's result for the whole drag.
- **Not changed: one-at-a-time inserts and removals.** `IList` has no range operations, so moving thousands of rows into or out of a large collection stays bound by per-item shifting and notifications. Rejected: range operations through reflection (no common signature; `ObservableCollection` has none).
- **Not changed: one data transfer item per payload.** Building the data for 100,000 payloads took 60 ms, once per drag, and the item per payload is what lets other targets read each payload (DD-DRAG).
- **Not changed: the reorder planner's O(moved²) bookkeeping.** 10,000 moved items took 73 ms to plan, far less than the 10,000 `Move` calls it plans on a large collection.

## Spec changes

**DD-COLLECTION**
- Added: "When a drag from a view that is not the collection itself carries several items, the drag operation shall map their display indexes in one call of `ResolveSourceIndexes`, whose default reads the view and the collection once each and gives the same result as mapping each index alone (DD-COLLECTION-050)."
- Changed **DD-COLLECTION-049**: names `ResolveSourceIndexes` instead of `ResolveSourceIndex`.
- Added: "A drag start shall resolve its dragged items once, for both its payloads and its metadata."
- Added: "While a drag runs, the drag operation shall rebase the recorded index of every original whose collection implements `INotifyCollectionChanged`: shift it by the items inserted at or before it and removed before it, and forget it when the original itself is removed or replaced or the collection resets."
- Changed **DD-COLLECTION-005**: the display indexes of unrealized dragged rows follow the attached control's items the same way.
- Changed **DD-COLLECTION-009**: the equality fallback finds every original that needs it in one pass over the collection.
- Added: "During a hover, the drop operation shall call `ResolveTargetIndex` at most once per display index, reusing its result until the hover ends, the drop completes, the target collection or the control's items report a change, or, for those that don't notify, their count changes."
- Decisions: add the decisions above; update "Overridable mappings" for the batch hook; narrow "collections don't change during a drag" (collection-fixes' "Track dragged items by display index") to collections that don't notify.

**DD-DROP**
- Added: "The base `TryGetPayloads` shall read a drag's payloads from its data transfer at most once per drag and target, and run its type check on every call."

**DD-TREE**: `TreeDragOperation` overrides `ResolveSourceIndexes` (display indexes unchanged).

## Tasks

Each task first writes the listed tests and confirms they fail, then changes the code, updates the spec and cites the tests. Cost is tested by counting work (reads of the view and the collection, data transfer reads, hook calls), not by timing.

1. **Map a selection in one pass.** `DisplayIndexMap.ToCollectionIndexes`, the `ResolveSourceIndexes` hook (and the tree's override), `PublicAPI.Unshipped.txt`.
   - `DisplayIndexMapTests.ABatchMapsEachIndexAsItWouldAlone` (theory: identity, filtered, sorted, repeated values, the position after the last row, items the collection lacks, indexes outside the view)
   - `DisplayIndexMapTests.ABatchReadsTheViewAndTheCollectionOnce`
   - `CollectionDragTests.ASelectionFromAFilteredViewIsMappedInOneCall`
   - `CollectionDragTests.ADragFromAFilteredViewRecordsCollectionIndexes` (existing, still passes)
2. **Resolve once per drag start.**
   - `CollectionDragTests.ADragStartResolvesItsItemsOnce`
3. **Follow live collections.** Rebase recorded indexes and unrealized `:dragging` indexes; removal's fallback in one pass; the sample's Live feed toggle.
   - `CollectionIndexRebaseTests` (theory: inserts and removals before, at and after an original, moves, replacements, resets)
   - `CollectionDragTests.InsertingAboveDuringADragKeepsTheRecordedIndexesExact`
   - `CollectionDragTests.RemovingADraggedItemDuringTheDragForgetsItsIndex`
   - `CollectionDragTests.ACollectionThatDoesNotNotifyKeepsItsIndexes`
   - `CollectionDragTests.ARowInsertedAboveDuringADragKeepsDraggingOnTheDraggedRows`
   - `CollectionRemovalTests.TheEqualityFallbackReadsTheCollectionOnce`
   - `EndToEndTests.MovingFromALiveFeedRemovesTheDraggedRows`
   - `EndToEndTests.ReorderingInALiveFeedStillMovesTheRows`
4. **Map each hovered row once.**
   - `CollectionDropTests.HoveringOneRowMapsItOnce`
   - `CollectionDropTests.ReturningToARowReusesItsMapping`
   - `CollectionDropTests.ANewHoverMapsAgain`
   - `CollectionDropTests.AChangeToTheCollectionDuringAHoverMapsAgain`
   - `CollectionDropTests.ACountChangeInACollectionThatDoesNotNotifyMapsAgain`
5. **Read payloads once per drag.**
   - `DropTargetTests.PayloadsAreReadFromTheDragDataOncePerDrag`
   - `DropTargetTests.TryGetPayloadsOverridesStillRunOnEveryEvaluation`
6. **Manual check on the Large Collection page** (1M rows, filter "otter", Debug build): select 1,000 and 10,000 random rows and drag; Ctrl+A on the filtered view and drag; hover across rows; repeat with Live feed on. Record drag start, hover average and max, drop and removal in this proposal before closing. Removing tens of thousands of rows from a 1M list is expected to stay slow (one `RemoveAt` and notification each, see Decisions); if it's unusable, it becomes a follow-up proposal.
7. **Close.** Specs cite every test, this proposal is deleted.

## Open questions

None.
