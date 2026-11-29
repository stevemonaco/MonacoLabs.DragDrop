# Backlog

The single list of work not done in MonacoLabs.DragDrop: known bugs, gaps, checks, candidates and undecided questions. Each line is tagged with the spec it belongs to.
Small items are taken straight from here and fixed with their spec updated. Larger ones become a change proposal in `docs/changes/` first (see [docs/changes/README.md](changes/README.md)).
When an item is closed, its line is deleted.
In progress elsewhere: see the proposals listed in [changes/README.md](changes/README.md).

## Bugs and gaps

- [DD-ADORNERS] Add pixel tests for the `OnTarget` outline (DD-ADORNERS-014) and device-pixel alignment at render scaling above 1 (016). They need exact pixel comparisons and a way to render headless windows at other scalings.
- [DD-ADORNERS] Test the region adorner (and so a slot target's outline) on a right-to-left target; the adorner layer mirrors the adorner with its target, which nothing checks for a region placed by margin.
- [DD-COLLECTION] On a `DataGrid` or an `ItemsRepeater`, which aren't `ItemsControl`s, `CollectionDragOperation` falls back to `Payload` or the control's `DataContext`, so dragging a grid row drags the grid's view model: silently wrong rather than unsupported. Supporting them is the candidate below; until then, the collection spec could say so.

## Docs and hygiene

- [DD-COLLECTION] Report Avalonia's stale container upstream (repro: select item 2 of `["a", "b", "c"]` in a `ListBox`, then `Insert(0, "c")`; it shows `c, c, a, b, c`; introduced by Avalonia #22002, commit `4142052f9`, first released in 12.2.0), and remove DD-COLLECTION-047's `AutoScrollToSelectedItem` workaround once a fixed Avalonia ships. Its two tests should keep passing without it.
- [DD-COLLECTION] Report Avalonia's large-selection costs upstream: after a source Reset, `InternalSelectionModel.SyncFromSelectedItems` re-selects each previously selected item with `IndexOf` over the source (10,000 selected in a 1M-item `ListBox` took 12.7 s), and `SelectionModel.Clear()` on a scattered selection is quadratic (10,000 took 0.5 s, 30,000 took 3.6 s). A selection model replaced on a `ListBox` also keeps following its source. Then drop the Large Collection sample's selection swap in `TimedCollectionDragOperation.RemoveOriginals` if it's no longer needed.
- [DD-SESSION] Report Avalonia's high-DPI `Image` crop upstream (repro: show a `RenderTargetBitmap` of 150×75 pixels at 144 DPI in a 100×50 `Image`; only its top-left 100×50 pixels are drawn, stretched), and let `VisualSnapshot` return the render target directly once a fixed Avalonia ships. `TheSnapshotShowsTheWholeVisualAtItsSizeAtAnyScaling` should keep passing.
- [Sample] With twelve pages, the sample's tab strip wraps to a second line at the default window width; shorter titles or another navigation would keep it on one.
- [DD-EFFECTS] Add a macOS leg to CI, so the Option-copy modifier (DD-EFFECTS-005) runs through `OperatingSystem.IsMacOS()` rather than only through the resolver's macOS parameter.

## Manual and platform checks

- [DD-ADORNERS] Check the vertical insertion line (DD-ADORNERS-013) at 150% on Win32 from a zoomed screenshot: it should be 3 solid device pixels with no faded edge, as DD-ADORNERS-021 found for the horizontal line.
- [DD-EFFECTS] Check the Option-copy modifier and the Explorer-style effects on macOS. Nothing has been run on macOS, and Linux only runs the headless tests in CI.

## Candidates

- Animating the preview back to its source on cancel.
- [DD-SESSION] A styled `DragPreviewAnchor` choosing where the pointer holds a template preview (center, top-left, the press's absolute point) instead of the press's relative point (DD-SESSION-024). Adding it wouldn't break the default (custom-drag-preview, 2026-11-28).
- [DD-SESSION] A public `ForContent` overload taking a relative grab point, so a `CreateDragPreview` override can place content it can't measure yet the way a template preview is placed (DD-SESSION-024); today the relative placement is internal.
- [DD-DRAG] `DragStartedCommand` / `DragEndedCommand` on drag operations, for view models that want the drag's details without code-behind; today they bind `IsDragging` or handle the `DragStarted` / `DragEnded` events (drag-in-progress, 2026-11-28).
- [DD-SESSION] Let a drag operation name a pseudo-class its window gets while that drag runs (e.g. `ActivePseudoClass=":draggingguids"`), for UI meant for one kind of drag that isn't a drop target. `:dragactive` is the same for every drag, and drop targets already style `:dropavailable` (drag-in-progress, 2026-11-28).
- [DD-COLLECTION] Have the drag's own `CollectionDragInfo.Items` list (`RebasingDragItems`) also implement `IList<T>` as read-only, so LINQ's positional fast paths (`ElementAt`, `Last`, `Count()`) index it in app code as they did when it was a `List<T>`.
- [DD-COLLECTION] Bulk inserts and bulk reorders: dropping or reordering thousands of rows in the middle of a large collection is one `Insert` or `Move` each. The drop side's hooks report the landing index and count to the drag side, so a batch version needs its own design (bulk-removal, 2026-11-27).
- [DD-COLLECTION] Replace into fixed-size lists: an array of slots supports `collection[index] = payload`, but transfers require a changeable collection (DD-COLLECTION-048), so a fixed-size list is command-only even in `Replace` mode. Allowing replaces (and swaps within it) there would suit hotbars and equipment slots backed by arrays.
- [DD-COLLECTION, DD-ITEM] `SwapOnDrop` from a list onto a single-value target: `IsReplace` lives on `CollectionDropInfo`, so a list's drag side can't tell a single-value target replaced a value (its `ReplacedPayload` is null for an empty slot). Moving the flag to `DropInfo` would let the slot's old value take the list item's place.
- [DD-COLLECTION] Onto drops into a `Sorted` list: a sorted target hovers no container (DD-COLLECTION-051), so an alphabetical folder list can't take drops onto its folders.
- [DD-COLLECTION] `DataGrid` and `ItemsRepeater` support, set aside 2026-11-28 (the items-hosts proposal; git history keeps it). The plan was an internal items host that gathers what the collection operations ask of their control (containers, indexes, selection, lifecycle, flow, auto-scroll), with built-in hosts for today's controls, plus satellite packages `MonacoLabs.DragDrop.DataGrid` and `MonacoLabs.DragDrop.ItemsRepeater` with their own spec folders. `Avalonia.Controls.DataGrid` 12.1.2 and `Avalonia.Controls.ItemsRepeater` 12.0.0 are MIT and need only Avalonia 12.1.0 and 12.0.0. Questions it left open: sorted `DataGridCollectionView`s (detect them as `ItemOrder="Sorted"`, or have the app bind it), grouped grids (reject drops), repeater selection (the pressed item only), and where the satellites' tests live.
- [DD-TREE] Outline only the node a drop goes into, as DD-COLLECTION-086 does for flat lists; trees still show the target-wide highlight over drops into a node.
- [DD-WIRING] A template or factory property so a drag or drop operation can be declared once in a style and created per styled control (see DD-WIRING, "Operations are not shareable through styles").
