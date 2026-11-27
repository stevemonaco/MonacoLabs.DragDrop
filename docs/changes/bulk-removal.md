# Bulk removal: let the app remove a drag's originals in one call

## Why

Moving many rows out of a large collection is still slow after large-collections. The drag side removes each original with its own `IList.RemoveAt`, from the highest index down (DD-COLLECTION-008, 009), and each call shifts every item after it and raises its own notification. Removing *k* originals from a collection of *n* therefore costs O(*k* · *n*), and every observer of the collection pays per item too:

- 100,000 random rows removed from a 1M `ObservableCollection` with `RemoveAt` took 3.7 s (headless Release, 2026-11-27). A `ListBox` showing the collection added almost nothing.
- On the sample's Large Collection page, the filtered view follows each removal in its own lists, which roughly doubles that, and a Debug build is slower again. Moving about 100k rows to Picked stays a multi-second freeze, after the `:dragging` fix (large-collections task 6) removed the ten-minute one.

The library can't do better through `IList`, which has no range or batch removal, and `ObservableCollection<T>` has none either. The app usually can: it owns the collection's type, and it knows whether one Reset, a DynamicData `SourceList.RemoveMany` or a compaction pass suits its observers.

## What

**Removal goes through one overridable call per collection.** After a Move, and after a drop outside with `RemoveOnDropOutside`, `CollectionDragOperation` still picks the index of every original exactly as today (recorded index, shifted past a same-collection insert, or else the first equal unclaimed item, DD-COLLECTION-008, 009). It then calls a new protected virtual hook once per source collection with every index it picked:

```csharp
protected virtual void RemoveOriginals(IList collection, IReadOnlyList<int> indexes)
```

The indexes are distinct, in ascending order, and valid in `collection` when the hook is called. The default removes them with `RemoveAt` from the highest down, so behavior doesn't change unless a subclass overrides it. An override can remove them however its collection allows: compact the backing list in one pass and raise one Reset, call `RemoveRange` for contiguous runs, or hand the items to a `SourceList`. `TreeDragOperation` inherits the hook, and calls it once per parent collection.

**What does not change:** which items are removed and how their indexes are picked, when removal happens (inside `DropCompleted`, after the transfer; after `DoDragDropAsync` for a drop outside), the skip of read-only and fixed-size collections (DD-COLLECTION-054, the hook isn't called for them), same-collection reorders with `Move` (DD-COLLECTION-056, which remove nothing), and the drop side's per-item inserts and moves.

**The sample shows it.** `BulkObservableCollection<T>` gets a removal of many indexes in one pass with one Reset, and the Large Collection page's drag operations override `RemoveOriginals` to use it, behind a "Bulk removal" toggle so the timings can be compared with the default on the same drag.

## Decisions

- **A protected virtual hook, not detection.** Reason: it matches the library's other extension points for collection work (`ResolveSourceIndexes`, `ResolveTargetIndex`, `TransferPayloadIndexed`), costs nothing for apps that don't need it, and leaves the choice of notification to the app, which knows its observers. Rejected: detecting a public `RemoveRange(int, int)` by reflection, as `Move` is detected (it only helps contiguous runs, a random selection gains nothing, `ObservableCollection<T>` has none, and it changes the notifications observers receive without the app asking); an interface the collection implements (the earlier decisions rejected interfaces for mappings, and it needs the app to own the collection's type anyway, which an override doesn't).
- **One call per collection, with the picked indexes.** Reason: the picking (exact indexes first, equality fallback in one pass, the shift past a same-collection insert) is the part that must stay consistent across apps, and indexes are what a batch removal needs. An override that wants the items reads `collection[index]` before removing. Rejected: passing the originals and letting the override pick (every override would repeat DD-COLLECTION-008, 009); one call for every collection at once (a drag from a tree touches several parents, each with its own type).
- **Ascending indexes.** Reason: a compaction pass and a run-length grouping both walk forwards; the default reverses them, which costs nothing. Rejected: descending, the `RemoveAt` order, which only the default wants.
- **The default stays one `RemoveAt` per index.** Reason: it's the only removal every `IList` supports, and its one Remove notification per item is what observers that update incrementally (the sample's filtered view, `ListBox` selection) handle best for small drags. Large drags are the app's call.
- **A Reset is the app's trade-off.** An override that raises one Reset makes observers rebuild: a `ListBox` loses its selection and re-realizes its containers, and an incremental view rebuilds. The sample's view rebuilds 1M rows in tens of milliseconds, far less than per-item removal, but the right threshold depends on the app, so the library doesn't pick one.
- **Not in this proposal: bulk inserts and bulk reorders** (settled 2026-11-27). Dropping thousands of rows into the middle of a large collection (one `Insert` each) and reordering thousands within one (one `Move` each) are O(*k* · *n*) for the same reason. Reason: moving rows out of a large list is the case that hurt, inserts at the end (Picked) are already cheap, and the drop side's hooks (`TransferPayloadIndexed`, the reorder planner) report the landing index and count to the drag side, so a batch version changes what `Transfer` reports and needs its own design. Left for a later proposal.
- **No command, only the hook** (settled 2026-11-27). Reason: the other collection hooks are protected virtuals, and no app needs a bindable alternative yet. Rejected for now: a `RemoveOriginalsCommand` an MVVM app could bind instead of subclassing, which could also complete removals from a read-only view over a collection the app owns; it can be added when an app needs one.

## Spec changes

**DD-COLLECTION**
- Done: DD-COLLECTION-062 (one call per collection), DD-COLLECTION-063 (the default), DD-COLLECTION-044 (removes through the hook), with the decisions above condensed into three.

**DD-TREE**
- Done: DD-TREE-023 (one call per parent collection).

## Tasks

Each task first writes the listed tests and confirms they fail, then changes the code, updates the spec and cites the tests.

1. ~~**The hook.**~~ Done: DD-COLLECTION-062, 063, 044 (removes through the hook), DD-TREE-023, and the decisions "Removal goes through a protected hook, not detection", "The library picks, the hook removes" and "The default stays one `RemoveAt` per index, and a Reset is the app's trade-off". DD-COLLECTION-008 and 009 still describe which item each original removes, so they were left as they are.
2. ~~**The sample.**~~ Done: `BulkObservableCollection<T>.RemoveAt(IReadOnlyList<int>)` compacts in one pass and raises one Reset; `TimedCollectionDragOperation.BulkRemoval` makes its `RemoveOriginals` override use it for the Rows collection; the Large Collection page's "Bulk removal" toggle binds it. Moves out of Picked still remove per item (it's a plain `ObservableCollection`).
3. ~~**Manual check on the Large Collection page**~~ Done 2026-11-27: after the fixes below, drops of tens of thousands of rows are much faster with Bulk removal on and off; a contiguous ~25k rows removed in well under a second with it on. (1M rows, Debug build): move 1,000, 10,000 and 100,000 random rows to Picked, unfiltered and with the filter "otter", with Bulk removal off and on; record removal and view updates here.
   - 2026-11-27: 73k rows moved with Bulk removal on removed in 42 ms (view 41.5 ms), but the drop was still slow. A headless Release run of the real page (1M rows, "otter", 31,445 rows dragged) found two more costs. The drop side read `CollectionDragInfo.Items` with `ElementAtOrDefault`, which enumerates a list that only implements `IReadOnlyList` (`RebasingDragItems`, since large-collections task 3), so inserting n payloads read n²/2 items: 877 ms of the 924 ms insert. It now indexes (DD-COLLECTION-064). The Rows `ListBox` restored its 31k-row selection after the Reset with an `IndexOf` each: 4.2 s. The sample now swaps in a fresh selection model first. After both: drop 83 ms (insert 33, removal 47, view 29), against 11.9 s with Bulk removal off.
4. **Close.** Specs cite every test, CLAUDE.md describes the hook, this proposal is deleted.

## Open questions

None.
