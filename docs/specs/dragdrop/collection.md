---
id: DD-COLLECTION
title: Collection operations
package: MonacoLabs.DragDrop
namespaces:
  - MonacoLabs.DragDrop
sources:
  - MonacoLabs.DragDrop/Operations/CollectionDragOperation.cs
  - MonacoLabs.DragDrop/Operations/CollectionDropOperation.cs
  - MonacoLabs.DragDrop/Operations/CollectionDropOperation.props.cs
  - MonacoLabs.DragDrop/Info/CollectionDragInfo.cs
  - MonacoLabs.DragDrop/Info/CollectionDragItem.cs
  - MonacoLabs.DragDrop/Operations/DraggedItems.cs
  - MonacoLabs.DragDrop/Operations/ItemOrder.cs
  - MonacoLabs.DragDrop/Operations/ItemFlow.cs
  - MonacoLabs.DragDrop/Operations/DropMode.cs
  - MonacoLabs.DragDrop/Operations/OntoAction.cs
  - MonacoLabs.DragDrop/Info/CollectionDropInfo.cs
  - MonacoLabs.DragDrop/Info/CollectionDropLocation.cs
  - MonacoLabs.DragDrop/Info/DropTargetOffset.cs
  - MonacoLabs.DragDrop/Internals/CollectionRemoval.cs
  - MonacoLabs.DragDrop/Internals/CollectionReorder.cs
  - MonacoLabs.DragDrop/Internals/DraggedContainers.cs
  - MonacoLabs.DragDrop/Internals/CollectionIndexRebase.cs
  - MonacoLabs.DragDrop/Internals/RebasingDragItems.cs
  - MonacoLabs.DragDrop/Internals/TargetIndexMemo.cs
  - MonacoLabs.DragDrop/Internals/AutoScroll.cs
  - MonacoLabs.DragDrop/Internals/DisplayIndexMap.cs
  - MonacoLabs.DragDrop/Internals/ItemFlows.cs
  - MonacoLabs.DragDrop/Internals/NearestContainer.cs
types:
  - CollectionDragOperation
  - CollectionDropOperation
  - CollectionDragInfo
  - CollectionDragItem
  - DraggedItems
  - ItemOrder
  - ItemFlow
  - DropMode
  - OntoAction
  - CollectionDropInfo
  - CollectionDropLocation
  - DropTargetOffset
tests:
  - CollectionDragTests
  - CollectionDropTests
  - CollectionRemovalTests
  - CollectionReorderTests
  - CollectionIndexRebaseTests
  - AutoScrollStepTests
  - DisplayIndexMapTests
  - ItemFlowTests
  - EndToEndTests
  - AutoScrollTests
  - TreeDropTests
depends:
  - DD-DRAG
  - DD-DROP
  - DD-EFFECTS
  - DD-ADORNERS
---

# Collection operations

## Purpose

`CollectionDragOperation` and `CollectionDropOperation` move items between and within flat item controls (`ListBox`, `ItemsControl`). The drag side drags the pressed item container's item, or the whole selection when the pressed item is part of it, and remembers each item's collection and index. The drop side runs the DD-DROP flow and overrides its hover, feedback, location and transfer steps: it tracks the hovered container, computes where the items would land (`CollectionDropLocation`), beside an item or, by `DropMode`, onto it, draws an insertion line (DD-ADORNERS), auto-scrolls, and inserts on drop, or for a drop onto an item does what `OntoAction` says. The base then tells the drag side, which removes the originals. Tree operations (DD-TREE) derive from both and replace the hover zones and locations.

## Requirements

### Drag side

- **DD-COLLECTION-001** — The collection drag operation shall handle pointer events with tunneling routing, so presses reach it before `ListBoxItem` handles them for selection.
  - Tests: `CollectionDragTests.PressesOnAListBoxItemReachTheOperation`, `CollectionDragTests.ByDefaultTheSourceTunnelsAndIgnoresHandledPresses`
- **DD-COLLECTION-002** — When attached to an `ItemsControl`, the drag operation shall track only presses inside an item container of that control.
  - Tests: `CollectionDragTests.PressesOutsideAnItemContainerAreNotTracked`
- **DD-COLLECTION-003** — When a press is inside an item container, the dragged payloads shall be items of the attached control (DD-COLLECTION-041, DD-COLLECTION-042), whatever `Payload` says.
  - Tests: `CollectionDragTests.ThePayloadIsThePressedItemWhateverPayloadAndSelectionSay`
- **DD-COLLECTION-041** — When the pressed item is selected, `DraggedItems` is `SelectedItems` and the attached control is a `ListBox` with more than one selected item, the drag shall carry every selected item, in index order.
  - Tests: `CollectionDragTests.DraggingASelectedItemCarriesTheWholeSelectionInIndexOrder`, `EndToEndTests.MovingASelectionWithinOneListKeepsItsOrder`
- **DD-COLLECTION-042** — Otherwise the drag shall carry only the pressed container's item.
  - Tests: `CollectionDragTests.DraggingAnUnselectedItemCarriesOnlyIt`, `CollectionDragTests.DraggedItemsPressedItemCarriesOnlyThePressedItem`, `CollectionDragTests.ThePayloadIsThePressedItemWhateverPayloadAndSelectionSay`
- **DD-COLLECTION-043** — Selected items without a realized container shall be carried, with their index from the selection mapped into their collection (DD-COLLECTION-049) and no container.
  - Tests: `CollectionDragTests.SelectedItemsScrolledOutOfViewAreCarried`, `EndToEndTests.MovingASelectionOutOfAFilteredListRemovesEveryOriginal`
- **DD-COLLECTION-004** — When a press is not inside an item container (the operation is attached to a non-items control), the drag operation shall resolve the payload as DD-DRAG-016 does.
  - Tests: `CollectionDragTests.OnAControlThatIsNotAnItemsControlThePayloadResolvesAsUsual`
- **DD-COLLECTION-005** — The drag visual (DD-SESSION) shall be the pressed item container when there is one, and the attached control otherwise. While the drag runs, every container that shows a dragged item shall also have `:dragging`, including containers realized or recycled into showing one during the drag, and a container cleared to show another item shall lose it; it shall be removed from all of them when an accepted drop begins (DD-COLLECTION-060) or the drag ends, whichever comes first. Dragged items are identified by the index they had in their items control when the drag started, rebased (DD-COLLECTION-059) by the change notifications of that control's items.
  - Tests: `CollectionDragTests.TheDragVisualIsThePressedContainer`, `CollectionDragTests.OnAControlThatIsNotAnItemsControlTheDragVisualIsTheControl`, `CollectionDragTests.EveryRealizedDraggedContainerIsDragging`, `CollectionDragTests.ScrollingDuringADragMovesDraggingWithTheItems`, `CollectionDragTests.ADraggedItemRealizedDuringTheDragIsMarkedDragging`, `TreeDragTests.ScrollingAVirtualizedTreeDuringADragMovesDraggingWithTheNodes`, `CollectionDragTests.ARowInsertedAboveDuringADragKeepsDraggingOnTheDraggedRows`, `CollectionDragTests.DraggingEndsWhenTheDropBegins`
- **DD-COLLECTION-006** — The drag's `CollectionDragInfo` shall carry the pressed container and, per payload and in payload order, a `CollectionDragItem` with the item, its collection (`SourceCollection`), its index in that collection (DD-COLLECTION-049) and its container when realized.
  - Tests: `CollectionDragTests.TheDragInfoCarriesTheItemItsCollectionIndexAndContainer`, `CollectionDragTests.DraggingASelectedItemCarriesTheWholeSelectionInIndexOrder`, `CollectionDragTests.ADragFromAFilteredViewRecordsCollectionIndexes`
- **DD-COLLECTION-059** — From the start of the platform drag until the drop begins (or, without a drop, until the platform drag returns), the drag operation shall rebase the index of every `CollectionDragItem` in the `CollectionDragInfo` it created whose collection implements `INotifyCollectionChanged`: shift it by the items inserted at or before it and removed before it, follow it when it is moved, and forget it (null) when it is removed or replaced, when the collection resets, or when a change doesn't give its position. Indexes in collections that don't notify, and in a `CollectionDragInfo` built by app code, stay as recorded.
  - Tests: `CollectionIndexRebaseTests.AnIndexFollowsTheChangeOrIsForgotten`, `CollectionIndexRebaseTests.RebasingMatchesWhereTheItemEndsUp`, `CollectionDragTests.InsertingAboveDuringADragKeepsTheRecordedIndexesExact`, `CollectionDragTests.RemovingADraggedItemDuringTheDragForgetsItsIndex`, `CollectionDragTests.ACollectionThatDoesNotNotifyKeepsItsIndexes`, `EndToEndTests.MovingFromALiveFeedRemovesTheDraggedRows`, `EndToEndTests.ReorderingInALiveFeedStillMovesTheRows`
- **DD-COLLECTION-060** — When an accepted in-process drop begins, before its transfer, the drop operation shall stop the rebasing of DD-COLLECTION-059 and end the `:dragging` tracking of DD-COLLECTION-005, so the transfer, the command and the drag side's removal read indexes as they were when the drop began and pay nothing per change.
  - Tests: `EndToEndTests.ACommandThatInsertsAboveTheOriginalRemovesTheOriginal`, `TreeDragTests.TheSourceCollectionIsTheParentsItemsSource`, `CollectionDragTests.DraggingEndsWhenTheDropBegins`
- **DD-COLLECTION-058** — A drag start shall resolve its dragged items, and map their indexes (DD-COLLECTION-057), once for both its payloads and its metadata.
  - Tests: `CollectionDragTests.ADragStartResolvesItsItemsOnce`

### Drag-side completion

- **DD-COLLECTION-007** — When a drop completes with effect Move, the drag operation shall remove every original that has a collection from that collection (except as DD-COLLECTION-054 and 056 say), whatever kind of target received the drop.
  - Tests: `CollectionRemovalTests.AMoveToAnotherListRemovesThePressedIndex`, `CollectionRemovalTests.AMoveOntoATargetWithoutACollectionRemovesThePressedIndex`, `CollectionRemovalTests.SeveralOriginalsMovedToAnotherListAreAllRemoved`, `CollectionRemovalTests.OriginalsFromSeveralCollectionsAreEachRemovedFromTheirOwn`, `EndToEndTests.MovingAListItemOntoASingleValueTargetRemovesItFromTheList`, `EndToEndTests.MovingASelectionToAnotherListRemovesEveryOriginal`
- **DD-COLLECTION-008** — The drag operation shall remove each original at its recorded index, shifted by the number of items the drop inserted when it inserted them into the same collection at or before that index (and not shifted after a replace, `CollectionDropInfo.IsReplace`), when the index holds an item equal to the original that no other original has claimed.
  - Tests: `CollectionRemovalTests.AMoveWithinOneListRemovesTheOriginalAfterTheInsertionShiftsIt`, `CollectionRemovalTests.AnAppendWithinOneListRemovesThePressedIndex`, `CollectionRemovalTests.MovingOneOfTwoEqualItemsRemovesThatOne`, `CollectionRemovalTests.SeveralOriginalsMovedWithinOneListAreRemovedAfterTheInsertionShiftsThem`, `CollectionDropTests.ItemsCanBeReorderedWithinOneList`, `EndToEndTests.MovingASelectionWithinOneListKeepsItsOrder`, `CollectionRemovalTests.AReplaceShiftsNoIndexAndItsEqualitySearchSkipsTheReplacement`, `EndToEndTests.ReplacingWithinOneListRemovesTheOriginalNotTheReplacement`
- **DD-COLLECTION-009** — When an original's index is unknown or no longer holds an equal unclaimed item, the drag operation shall remove the first unclaimed item equal to it outside the range the drop inserted or replaced (the count from the target index, or the last items when the drop appended). Every original whose index holds its item is claimed first; the others then take the equal items in collection order, in the order of the originals, found in one pass over the collection.
  - Tests: `CollectionRemovalTests.WithoutAPressedIndexTheMoveRemovesThePayloadByEquality`, `CollectionRemovalTests.AStalePressedIndexFallsBackToTheFirstEqualItem`, `CollectionRemovalTests.TheEqualitySearchSkipsTheItemTheDropInserted`, `CollectionRemovalTests.WithoutAPressedIndexAnAppendRemovesTheOriginalNotTheAppendedItem`, `CollectionRemovalTests.StaleIndexesOfSeveralOriginalsFallBackToTheirFirstEqualItems`, `CollectionRemovalTests.EqualOriginalsRemoveOneItemEach`, `CollectionRemovalTests.WithoutIndexesTheEqualitySearchSkipsEveryInsertedItem`, `CollectionRemovalTests.TheEqualityFallbackReadsTheCollectionOnce`, `CollectionRemovalTests.AReplaceShiftsNoIndexAndItsEqualitySearchSkipsTheReplacement`
- **DD-COLLECTION-083** — When `SwapOnDrop` is true and a Move of one item completes with a `CollectionDropInfo` whose `IsReplace` is true, the drag operation shall set the original's index, chosen as in DD-COLLECTION-008 and 009, to the drop's `ReplacedPayload` instead of removing the original, so within one list the two items exchange places and between lists they trade. Otherwise a replace removes the original as any other Move does, and the replaced item leaves both lists.
  - Tests: `EndToEndTests.SwappingWithinOneListExchangesTheItems`, `EndToEndTests.SwappingBetweenListsTradesTheItems`, `EndToEndTests.ReplacingWithoutSwapRemovesTheOriginalAndDropsTheReplacedItem`
- **DD-COLLECTION-044** — The drag operation shall choose the item to remove for every original before removing any, and remove them through `RemoveOriginals` (DD-COLLECTION-062).
  - Tests: `CollectionRemovalTests.SeveralOriginalsMovedWithinOneListAreRemovedAfterTheInsertionShiftsThem`, `CollectionRemovalTests.EqualOriginalsRemoveOneItemEach`
- **DD-COLLECTION-062** — When the drag operation removes moved originals, after a drop or a drop outside, it shall call `RemoveOriginals` once per source collection with the distinct picked indexes in ascending order, each holding its original when called. It shall not call it for a collection with no index picked, for a read-only or fixed-size collection (DD-COLLECTION-054), or when it removes nothing (DD-COLLECTION-056).
  - Tests: `CollectionDragTests.MovingASelectionRemovesItThroughOneCallPerCollection`, `CollectionDragTests.TheRemovalCallGetsAscendingIndexesThatHoldTheOriginals`, `CollectionDragTests.ADropOutsideRemovesThroughTheRemovalCall`, `CollectionDragTests.AMoveOutOfAnUnchangeableCollectionNeverCallsTheRemovalCall`, `CollectionDragTests.AReorderWithMoveNeverCallsTheRemovalCall`, `TreeDragTests.MovingNodesFromTwoParentsCallsTheRemovalCallOncePerParent`
- **DD-COLLECTION-063** — By default, `RemoveOriginals` shall remove each index with `RemoveAt`, from the highest down.
  - Tests: `CollectionDragTests.ByDefaultTheRemovalCallRemovesFromTheHighestIndex`
- **DD-COLLECTION-010** — When the effect is not Move, the drag operation shall remove nothing, and it shall never remove an original without a collection.
  - Tests: `CollectionDragTests.OnlyAMoveWithASourceCollectionRemovesTheOriginal`
- **DD-COLLECTION-011** — When the drag is dropped outside any target with `RemoveOnDropOutside` (DD-SESSION), the drag operation shall remove every original: at its recorded index if that index still holds an equal unclaimed item, and otherwise the first equal unclaimed item.
  - Tests: `CollectionRemovalTests.ADropOutsideRemovesThePressedIndexWhenItHoldsThePayload`, `CollectionRemovalTests.ADropOutsideRemovesByEqualityWhenThePressedIndexDoesNotHoldThePayload`, `CollectionRemovalTests.ADropOutsideRemovesEveryOriginal`, `EndToEndTests.DroppingAListItemWhereNothingAcceptsItRemovesItWithRemoveOnDropOutside`
- **DD-COLLECTION-054** — The drag operation shall never remove an original from a read-only or fixed-size collection, after a drop or a drop outside; it shall log a Warning under the log area `DragDrop` for each such collection instead.
  - Tests: `CollectionDragTests.AMoveNeverRemovesFromAnUnchangeableCollectionAndLogsAWarning`, `CollectionRemovalTests.UnchangeableCollectionsAreNeverRemovedFrom`
- **DD-COLLECTION-056** — When the drop info is a `CollectionDropInfo` whose `MovedWithinCollection` is true (DD-COLLECTION-055), the drag operation shall remove nothing.
  - Tests: `CollectionDropTests.ReorderingAnObservableCollectionMovesTheItem`, `CollectionDropTests.DroppingAnItemWhereItIsChangesNothing`, `EndToEndTests.ReorderingAListItemMovesIt`
- **DD-COLLECTION-065** — When a Move drop completes in the control the drag started from, and that control is a `ListBox` (or a `TreeView`, DD-TREE-024), the drag operation shall, after any removal, select every dragged item that was selected when the drag started, where the drop info says the items landed (`TargetIndex`, less the originals removed before it from the same collection). It shall select nothing when the drop info has no target collection or index, or when the items there aren't the dragged items in order. Selected items it didn't drag stay as the removal or move leaves them, and a drop into another control selects nothing.
  - Tests: `EndToEndTests.ReorderingAnItemKeepsItSelected`, `EndToEndTests.ReorderingASelectionKeepsItSelected`, `EndToEndTests.MovingToAnotherListSelectsNothingThere`, `EndToEndTests.SwappingWithinOneListExchangesTheItems`
- **DD-COLLECTION-066** — In the sample, reordering an item or a multiple selection within the Simple Collections list shall leave the moved items selected, and dragging a multiple selection through a long list while it auto-scrolls shall dim only the dragged rows.
  - Tests: manual — real OLE drags on `DragDropSample/SimpleCollectionPage` and a long list in the sample. Checked on Win32 2026-11-27.

### Drop side: flow

- **DD-COLLECTION-067** — When `ItemFlow` is `Auto` and the control's items panel is a `StackPanel` or `VirtualizingStackPanel`, the drop operation's flow shall be `Horizontal` for a horizontal orientation and `Vertical` otherwise.
  - Tests: `ItemFlowTests.AnOrientedPanelDecidesTheFlow`, `ItemFlowTests.AutoUsesThePanel`, `CollectionDropTests.TheFlowPropertyOverridesTheInferredFlow`
- **DD-COLLECTION-068** — When `ItemFlow` is `Auto` and the items panel is a `WrapPanel`, the flow shall be `HorizontalWrap` for a horizontal orientation and `VerticalWrap` otherwise.
  - Tests: `ItemFlowTests.AnOrientedPanelDecidesTheFlow`
- **DD-COLLECTION-069** — When `ItemFlow` is `Auto` and the items panel is a `UniformGrid`, the flow shall be `HorizontalWrap`.
  - Tests: `ItemFlowTests.AUniformGridFlowsInHorizontalLines`
- **DD-COLLECTION-070** — When `ItemFlow` is `Auto` and the items panel is any other panel, or the control has no realized items panel, the flow shall be `Vertical`.
  - Tests: `ItemFlowTests.AnyOtherPanelFlowsVertically`
- **DD-COLLECTION-071** — When `ItemFlow` is set to anything but `Auto`, the drop operation shall use it as the flow instead of inferring one.
  - Tests: `ItemFlowTests.ASetFlowWinsOverThePanel`, `CollectionDropTests.TheFlowPropertyOverridesTheInferredFlow`
- **DD-COLLECTION-073** — In the sample, reordering in the filmstrip, photo grid and home screen, dropping in the gaps between items, moving items between the three, and auto-scrolling the filmstrip sideways shall insert where the insertion line shows, left to right and right to left.
  - Tests: manual — real OLE drags on `DragDropSample/LayoutsPage`. Checked on Win32 2026-11-28.

### Drop side: hover

- **DD-COLLECTION-012** — The collection drop operation shall allow self-drops, so items can be reordered within one control.
  - Tests: `CollectionDropTests.ItemsCanBeReorderedWithinOneList`
- **DD-COLLECTION-013** — While a drag meant for the target is over it, the drop operation shall find the hovered item container: the topmost logical ancestor of the event source below the attached control, or none when that is part of the attached control's own template.
  - Tests: `CollectionDropTests.TheHoveredContainerIsTheItemContainerUnderThePointer`
- **DD-COLLECTION-014** — While an item container is hovered and `DropMode` is `Insert`, the drop operation shall set the offset to `BeforeTarget` when the pointer is in the first half of the container's insertion target along the flow's line direction, and `AfterTarget` otherwise: the top half for a `Vertical` or `VerticalWrap` flow, and for a `Horizontal` or `HorizontalWrap` flow the left half left to right, or the right half when the control's `FlowDirection` is `RightToLeft`.
  - Tests: `CollectionDropTests.TheTopHalfOfAContainerIsBeforeItAndTheBottomHalfAfterIt`, `CollectionDropTests.AHorizontalListSplitsItemsLeftAndRight`, `CollectionDropTests.RightToLeftMirrorsTheZones`, `CollectionDropTests.AWrappingListSplitsItemsAlongTheLine`
- **DD-COLLECTION-015** — While the pointer is over the items panel but no item container is under it, the drop operation shall treat the realized container nearest the pointer as hovered, nearest along the flow's lines among the containers of the nearest line (every container sharing one line in a `Vertical` or `Horizontal` flow), and decide the offset against it (DD-COLLECTION-014), unless that offset is `AfterTarget` and the container holds the last item. Otherwise no container shall be hovered and the offset shall be `AfterTarget`.
  - Tests: `CollectionDropTests.TheGapBetweenTwoItemsInsertsBetweenThem`, `CollectionDropTests.TheGapBetweenLinesUsesTheNearestLine`, `CollectionDropTests.PastTheLastItemAppends`, `CollectionDropTests.WithoutAHoveredContainerTheDropAppendsAfterTheItems`
- **DD-COLLECTION-074** — While an item container is hovered and `DropMode` is `InsertOrOnto`, the offset shall be `BeforeTarget` in the first quarter of its insertion target along the flow's line direction (oriented as in DD-COLLECTION-014), `AfterTarget` in the last quarter and `OnTarget` in between.
  - Tests: `CollectionDropTests.InsertOrOntoSplitsItemsIntoQuarters`
- **DD-COLLECTION-075** — While an item container is hovered and `DropMode` is `Onto`, the offset shall be `OnTarget` anywhere over it.
  - Tests: `CollectionDropTests.OntoModeMakesTheWholeItemOnto`
- **DD-COLLECTION-076** — When the container comes from a gap (DD-COLLECTION-015) and its offset would be `OnTarget`, the offset shall be decided by halves as in DD-COLLECTION-014 instead, so only an item under the pointer takes a drop onto it.
  - Tests: `CollectionDropTests.TheGapsBetweenItemsStillInsertInOntoModes`
- **DD-COLLECTION-016** — While an item container is hovered, the drop operation shall set `:dropover` on it, plus `:dropbefore`, `:dropafter` or `:dropinside` for the `BeforeTarget`, `AfterTarget` or `OnTarget` offset, and the physical side of a before or after offset: `:droptop` or `:dropbottom` in a `Vertical` or `VerticalWrap` flow, `:dropleft` or `:dropright` in a `Horizontal` or `HorizontalWrap` flow, by the container's `FlowDirection`. It shall set them only while the drop is valid.
  - Tests: `CollectionDropTests.TheHoveredContainerHasTheDropPseudoClassesOnlyWhileTheDropIsValid`, `CollectionDropTests.HorizontalFlowsSetBeforeAfterAndPhysicalClasses`, `TreeDropTests.ANodeWithAListOfChildrenHasBeforeInsideAndAfterZones`, `TreeDropTests.ANodeWithoutAListOfChildrenHasBeforeAndAfterHalves`, `CollectionDropTests.InsertOrOntoSplitsItemsIntoQuarters`, `CollectionDropTests.OntoModeMakesTheWholeItemOnto`
- **DD-COLLECTION-017** — When the hovered container changes or the drag ends, the drop operation shall clear those pseudo-classes from the previous container.
  - Tests: `CollectionDropTests.MovingToAnotherContainerClearsThePreviousOne`, `CollectionDropTests.ADropClearsTheHoverAndTheAdorners`
- **DD-COLLECTION-018** — While an item container is hovered, the drop operation shall retarget its single `ItemDropAdorner` to the container's insertion target and update it with the flow, the offset and the validity.
  - Tests: `CollectionDropTests.TheInsertionAdornerFollowsTheHoveredContainer`, `CollectionDropTests.HorizontalFlowsSetBeforeAfterAndPhysicalClasses`
- **DD-COLLECTION-019** — When attached with no `ItemDropAdorner`, the drop operation shall create a `DropInsertionAdorner`.
  - Tests: `CollectionDropTests.AttachingWithoutAnItemAdornerCreatesAnInsertionAdorner`
- **DD-COLLECTION-020** — The drop operation shall resolve its hover, location and auto-scroll on both DragEnter and DragOver, as steps of the DD-DROP flow.
  - Tests: `CollectionDropTests.EnterAndOverBothRunTheHoverAndAreHandledOnlyWhenValid`, `AutoScrollTests.HoveringNearAnEdgeScrollsTheListTowardsIt`

### Drop side: location and validation

- **DD-COLLECTION-021** — The drop location's collection shall be `TargetCollection` when it is set, and otherwise the attached control's `ItemsSource` when that is an `IList`; with neither, there shall be no location.
  - Tests: `CollectionDropTests.TheLocationIsInTheTargetCollection`, `CollectionDropTests.WithoutATargetCollectionNothingIsInsertedAndTheLocationIsInTheItemsSource`, `CollectionDropTests.WithoutAnyListThereIsNoLocation`
- **DD-COLLECTION-022** — While an item container at index *i* is hovered, the location's index shall be the mapping (DD-COLLECTION-049) of *i* for `BeforeTarget` and `OnTarget` and of *i* + 1 for `AfterTarget`; while none is hovered, the index shall be null, meaning append. For `OnTarget`, the location's `Item` shall be the hovered container's item; otherwise it shall be null.
  - Tests: `CollectionDropTests.TheLocationIndexIsTheContainersIndexOrTheNextOne`, `CollectionDropTests.WithoutAHoveredContainerTheDropAppendsAfterTheItems`, `CollectionDropTests.PastTheLastItemAppends`, `CollectionDropTests.ADropOnAFilteredViewInsertsBeforeTheShownItemInTheCollection`, `CollectionDropTests.ADropAfterTheLastShownItemInsertsAfterItInTheCollection`, `CollectionDropTests.AnOntoLocationCarriesTheHoveredItemAndItsIndex`, `CollectionDropTests.AnInsertLocationHasNoItem`
- **DD-COLLECTION-077** — While the offset is `OnTarget`, the drop operation shall reject a drag that carries the hovered item, before `CanDropAtLocation` and with no message: one whose `CollectionDragInfo` records an item at the location's collection and index, or, for a drag that records none, one with a payload that is the hovered item's instance.
  - Tests: `CollectionDropTests.DroppingAnItemOntoItselfIsRejected`
- **DD-COLLECTION-023** — The drop operation shall evaluate `CanDropAtLocation` before `CanDrop`, inside the same validation (DD-DROP-007), and reject the drop when either is false, so overrides of `CanDrop` cannot skip the structural check and a message passed to `Reject` by either reaches `ErrorMessage`.
  - Tests: `TreeDropTests.DroppingANodeIntoItselfShowsTheSelfDropMessage`, `CollectionDropTests.TheStructuralCheckRunsFirstAndItsMessageWins`
- ~~**DD-COLLECTION-024**~~ — Removed by api-design: see the decision "No logical-descendant check".
- **DD-COLLECTION-037** — The drop operation shall validate drags over the attached control's own surface like drags over its content.
  - Tests: `CollectionDropTests.ADragOverTheTargetsOwnSurfaceIsAccepted`

### Drop side: dropping

- **DD-COLLECTION-025** — When an in-process drag is dropped and accepted, `CanTransfer` is true and DD-COLLECTION-055 does not apply, the drop operation's transfer step shall insert every payload, consecutively and in order, at the location's index, or append them when the index is null, and report (DD-DROP-015) a `CollectionDropInfo` carrying the target collection, the index the first payload actually landed at, the number of payloads (`TargetCount`), the hovered container and the location's parent.
  - Tests: `CollectionDropTests.AnAcceptedDropInsertsThenCompletesWithWhereItLanded`, `CollectionDropTests.SeveralPayloadsAreInsertedTogetherInOrder`
- **DD-COLLECTION-064** — A drop shall read each entry of `CollectionDragInfo.Items` a fixed number of times, whatever the number of payloads.
  - Tests: `CollectionDropTests.ADropReadsEachDraggedItemAFixedNumberOfTimes`
- **DD-COLLECTION-055** — When such a drop has effect Move, every payload's recorded origin is in the location's collection at a distinct index that still holds an item equal to the payload, and that collection's type has a public instance `Move(int, int)` method, the transfer step shall instead move the items with that method so they land consecutively, in payload order, where DD-COLLECTION-025 would have inserted them, calling it only with differing indexes, and report a `CollectionDropInfo` as DD-COLLECTION-025 does, with `MovedWithinCollection` true and the index the first payload landed at.
  - Tests: `CollectionReorderTests.ThePlannedMovesPutTheItemsConsecutivelyInPayloadOrderAtTheInsertionIndex`, `CollectionReorderTests.MoveIsFoundOnCollectionsWithAPublicMoveMethod`, `CollectionReorderTests.TheFoundMoveMovesTheItem`, `CollectionDropTests.ReorderingAnObservableCollectionMovesTheItem`, `CollectionDropTests.ReorderingASelectionMovesEachItemOnce`, `CollectionDropTests.DroppingAnItemWhereItIsChangesNothing`, `CollectionDropTests.ACollectionWithoutMoveStillInsertsAndRemoves`, `CollectionDropTests.AStaleOriginIndexFallsBackToInsertAndRemove`, `EndToEndTests.ReorderingAListItemMovesIt`, `EndToEndTests.ReorderingANodeAmongItsSiblingsMovesIt`
- **DD-COLLECTION-026** — `TransfersPayload` shall be true exactly when `TargetCollection` is set, unless a subclass overrides it.
  - Tests: `CollectionDropTests.AnAcceptedDropInsertsThenCompletesWithWhereItLanded`, `CollectionDropTests.WithoutATargetCollectionNothingIsInsertedAndTheLocationIsInTheItemsSource`, `CollectionDropTests.ASubclassCanTransferWithoutATargetCollection`
- **DD-COLLECTION-048** — `CanTransfer` (DD-DROP-038) shall be true exactly when `TransfersPayload` is true, there is a location, the location's collection is neither read-only nor fixed-size, DD-DROP-040 does not apply, and DD-COLLECTION-079 does not apply, so a target that doesn't transfer accepts a drag only where its `PayloadCommand` can execute the hovered offset and location.
  - Tests: `CollectionDropTests.ACommandOnlyListShowsNoneWhereItsCommandCannotExecuteTheLocation`, `CollectionDropTests.ADropThatNeitherTransfersNorRunsACommandShowsAndReportsNone`, `CollectionDropTests.AReadOnlyTargetCollectionIsInvalidWithoutACommand`, `CollectionDropTests.AFixedSizeTargetCollectionIsInvalidWithoutACommand`, `CollectionDropTests.AReadOnlyTargetCollectionRunsTheCommandInstead`, `TreeDropTests.ANodeWithReadOnlyChildrenIsInvalidWithoutACommand`
- ~~**DD-COLLECTION-027**~~ — Removed by drop-side-redesign: completing after a command-only drop is DD-DROP-029, for every target.
- **DD-COLLECTION-040** — When an accepted in-process drop transfers nothing but `PayloadCommand` ran, the `DropInfo` passed to `DropCompleted` (DD-DROP-029) shall be a `CollectionDropInfo` whose target collection and index are the location's, and whose count is the number of payloads, or zero for a drop onto an item.
  - Tests: `CollectionDropTests.ACommandOnlyTargetCompletesAMove`, `EndToEndTests.ReorderingThroughACommandRemovesTheOriginal`, `CollectionDropTests.AnOntoCommandDropTransfersNothingAndRunsTheCommand`, `EndToEndTests.MovingOntoAnItemAboveTheOriginalRemovesTheOriginalItself`
- **DD-COLLECTION-079** — When the offset is `OnTarget` over a flat list's item (a location with an index) and `OntoAction` is `Command`, `CanTransfer` shall be false, so the drop transfers nothing, is valid only where `PayloadCommand` can execute, and completes through DD-DROP-029: a Move removes the originals.
  - Tests: `CollectionDropTests.AnOntoCommandDropTransfersNothingAndRunsTheCommand`, `CollectionDropTests.AnOntoDropWithoutACommandIsInvalid`, `EndToEndTests.MovingOntoAnItemThroughACommandRemovesTheOriginal`
- **DD-COLLECTION-081** — When such a drop is accepted with `OntoAction` `Replace` and `CanTransfer` is true, the transfer step shall set the item at the location's index to the payload (or its copy on a Copy drop) and report a `CollectionDropInfo` whose `IsReplace` is true, `ReplacedPayload` is the item it replaced, index is the location's and count is 1. Every other transfer reports `IsReplace` false.
  - Tests: `CollectionDropTests.AReplaceDropReplacesTheItemAndReportsIt`, `CollectionDropTests.AnInsertIsNotAReplace`, `EndToEndTests.CopyingOntoAnItemReplacesItAndKeepsTheOriginal`
- **DD-COLLECTION-082** — While the offset is `OnTarget` over a flat list's item and `OntoAction` is `Replace`, the drop operation shall reject a drag that carries more than one payload, before `CanDropAtLocation` and with no message; the zones that insert still accept it.
  - Tests: `CollectionDropTests.ReplaceRejectsSeveralPayloadsOverAnItem`
- **DD-COLLECTION-084** — When a drop's change notifications cleared the hovered container (a replace recycles it), the drop info's `HoveredControl` shall be the attached control and its `TargetContainer` null.
  - Tests: `CollectionDropTests.AReplaceDropReplacesTheItemAndReportsIt`, `EndToEndTests.SwappingWithinOneListExchangesTheItems`
- ~~**DD-COLLECTION-038**~~ — Removed by drop-side-redesign: reporting None for a drop that does nothing is DD-DROP-029, for every target.
- **DD-COLLECTION-028** — After an accepted in-process drop, the drop operation shall run `PayloadCommand` with the payloads, the hovered offset and the location, whether or not it transferred.
  - Tests: `CollectionDropTests.ATransferringDropAlsoRunsTheCommandWithThePayloadOffsetAndLocation`, `CollectionDropTests.ACommandOnlyTargetCompletesAMove`
- **DD-COLLECTION-029** — When platform data is dropped and accepted, the drop operation shall run `PayloadCommand` with the platform items, the hovered offset and the location (from `ItemsSource` when there is no `TargetCollection`), and shall insert nothing.
  - Tests: `CollectionDropTests.APlatformDropRunsTheCommandAtTheItemsSourceLocationAndInsertsNothing`
- **DD-COLLECTION-030** — A Copy drop shall insert the value `CreateCopy` returns for each payload (DD-DROP-026), which by default is the reference the source holds; any other effect shall insert the payloads.
  - Tests: `CollectionDropTests.ACopyDropInsertsTheCreatedCopy`, `CollectionDropTests.ACopyDropCopiesEachPayload`, `CollectionDropTests.AMoveDropIgnoresCreateCopy`, `EndToEndTests.CopyingWithAnOverriddenCreateCopyLeavesTheSourceUnchanged`
- **DD-COLLECTION-031** — After a drop, or when a drag leaves or stops being meant for the target, the drop operation shall clear the hovered container, its pseudo-classes, the location, auto-scrolling, `:dropover` and both adorners.
  - Tests: `CollectionDropTests.ADropClearsTheHoverAndTheAdorners`, `CollectionDropTests.ALeaveClearsTheHoverAndTheAdorners`, `CollectionDropTests.ADragThatStopsBeingMeantForTheTargetClearsTheHover`, `AutoScrollTests.LeavingStopsTheScrolling`
- **DD-COLLECTION-039** — When detached, the collection drop operation shall clear its hovered container's pseudo-classes and hide its insertion adorner.
  - Tests: `CollectionDropTests.DetachingMidDragClearsTheHoveredContainer`
- **DD-COLLECTION-047** — While an accepted drop transfers, reports to the drag source and runs `PayloadCommand`, a drop operation attached to a `SelectingItemsControl` shall hold its `AutoScrollToSelectedItem` false, then restore the value it had before.
  - Tests: `CollectionDropTests.InsertingBeforeTheSelectedItemKeepsTheContainersInStep`, `CollectionDropTests.ADropLeavesAutoScrollToSelectedItemAsItWas`

### Filtered and sorted lists

- **DD-COLLECTION-049** — Whenever the drag or drop operation reads an index from the attached control (a hovered, pressed or selected item), it shall map that display index into the collection it applies to: unchanged when that collection is the `ItemsSource` of the items control showing the item, and otherwise through `ResolveSourceIndexes` (drag) or `ResolveTargetIndex` (drop).
  - Tests: `CollectionDropTests.AListBoundToItsTargetKeepsDisplayIndexes`, `CollectionDropTests.ADropOnAFilteredViewInsertsBeforeTheShownItemInTheCollection`, `CollectionDragTests.ADragFromAFilteredViewRecordsCollectionIndexes`, `EndToEndTests.ReorderingWithinAFilteredListRemovesTheOriginalNotTheCopy`, `EndToEndTests.MovingASelectionOutOfAFilteredListRemovesEveryOriginal`
- **DD-COLLECTION-050** — By default, display index *i* below the view's count shall map to the collection index of the item shown at *i*, matched by occurrence among equal items (the *k*-th equal item shown maps to the *k*-th equal item in the collection); *i* equal to the view's count shall map to one past the last shown item's index; an empty view, an index outside the view, or an item the collection does not contain shall map to null (append on the drop side, removal by equality on the drag side).
  - Tests: `DisplayIndexMapTests.AViewOfTheWholeCollectionMapsEachIndexToItself`, `DisplayIndexMapTests.AShownItemMapsToItsIndexInTheCollection`, `DisplayIndexMapTests.ThePositionAfterTheLastShownItemMapsJustAfterItInTheCollection`, `DisplayIndexMapTests.AnEmptyViewMapsToNull`, `DisplayIndexMapTests.AShownItemTheCollectionDoesNotContainMapsToNull`, `DisplayIndexMapTests.EqualItemsAreMatchedByOccurrence`, `DisplayIndexMapTests.AnIndexOutsideTheViewMapsToNull`, `CollectionDropTests.ADropAfterTheLastShownItemInsertsAfterItInTheCollection`
- **DD-COLLECTION-057** — The drag operation shall map the display indexes of all dragged items that share a collection in one call of `ResolveSourceIndexes`, whose default gives each index the result DD-COLLECTION-050 gives it alone, reading each requested item once, the view at most up to the last requested position once, and the collection at most once.
  - Tests: `DisplayIndexMapTests.ABatchMapsEachIndexAsItWouldAlone`, `DisplayIndexMapTests.ABatchReadsTheViewAndTheCollectionOnce`, `CollectionDragTests.ASelectionFromAFilteredViewIsMappedInOneCall`, `CollectionDragTests.ADragFromAFilteredViewRecordsCollectionIndexes`
- **DD-COLLECTION-061** — During a hover, the drop operation shall call `ResolveTargetIndex` at most once per display index, reusing its result until the hover ends, the drop completes, the target collection or the control's items report a change, or, for those that don't notify, their count changes.
  - Tests: `CollectionDropTests.HoveringOneRowMapsItOnce`, `CollectionDropTests.ReturningToARowReusesItsMapping`, `CollectionDropTests.ANewHoverMapsAgain`, `CollectionDropTests.AChangeToTheCollectionDuringAHoverMapsAgain`, `CollectionDropTests.AChangeToTheShownItemsDuringAHoverMapsAgain`, `CollectionDropTests.ACountChangeInACollectionThatDoesNotNotifyMapsAgain`
- **DD-COLLECTION-051** — When `ItemOrder` is `Sorted`, the drop operation shall track no hovered container, so it shows its drop adorner but no insertion adorner, sets no drop pseudo-classes on containers and uses a null location index; and it shall not be meant for drags from its own control.
  - Tests: `CollectionDropTests.ASortedTargetAppendsAndShowsNoInsertionLine`, `CollectionDropTests.ASortedTargetIsNotMeantForItsOwnDrags`
- **DD-COLLECTION-053** — On the sample's Filtered & Sorted page, with a filter on, reordering within the backlog, moving and Ctrl-copying tasks to the sprint and back, and dragging a multiple selection out of the filtered view shall land and remove the items the underlying order shows; with Sort by priority on, drops shall append and re-sort with no insertion line, and reordering within the backlog shall be refused.
  - Tests: manual — real OLE drags on `DragDropSample/FilteredCollectionPage`. Checked on Win32 2026-11-26.

### Auto-scroll

- **DD-COLLECTION-032** — While a drag meant for the target is within `AutoScrollMargin` of an edge of the scroll viewer (the attached control itself, or its first descendant `ScrollViewer`, looked up once per hover), the drop operation shall scroll that viewer towards the edge on a 16 ms timer.
  - Tests: `AutoScrollTests.HoveringNearAnEdgeScrollsTheListTowardsIt`, `AutoScrollTests.AnAttachedScrollViewerScrollsItself`, `AutoScrollTests.OutsideTheMarginsTheListDoesNotScroll`, `AutoScrollTests.AScrollViewerReplacedBetweenDragsIsTheOneScrolled`, `AutoScrollTests.AnOperationMovedToAnotherControlScrollsThatControlsViewer`
- **DD-COLLECTION-033** — The scroll step shall grow linearly from 0 at the margin's inner edge to 14 DIPs per tick at the viewer's edge, per axis.
  - Tests: `AutoScrollStepTests.TheStepGrowsLinearlyFromTheMarginsInnerEdgeToTheViewersEdge`
- **DD-COLLECTION-034** — The effective margin shall be at most a third of the viewer's extent on that axis, so small viewers keep a middle zone that does not scroll.
  - Tests: `AutoScrollStepTests.TheMarginIsAtMostAThirdOfTheExtent`
- **DD-COLLECTION-035** — When `AutoScrollMargin` is zero or less, the drop operation shall not auto-scroll.
  - Tests: `AutoScrollStepTests.AMarginOfZeroOrLessNeverScrolls`, `AutoScrollTests.AMarginOfZeroOrLessNeverScrolls`

### Defaults

- **DD-COLLECTION-036** (inherited) — When `AutoScrollMargin` is not set, the margin shall be 28 DIPs.
  - Tests: `AutoScrollTests.TheMarginDefaultsTo28Dips`
- **DD-COLLECTION-045** (inherited) — When `DraggedItems` is not set, it shall be `SelectedItems`.
  - Tests: `CollectionDragTests.DraggedItemsDefaultsToSelectedItems`
- **DD-COLLECTION-085** (inherited) — When `SwapOnDrop` is not set on a collection drag operation, it shall be false.
  - Tests: `CollectionDragTests.CollectionSwapOnDropDefaultsToFalse`
- **DD-COLLECTION-046** (inherited) — When `HandledEventsToo` is not set on a collection drag operation, it shall be false, so an ancestor that marks a tunneling press or move handled keeps the gesture.
  - Tests: `CollectionDragTests.ByDefaultTheSourceTunnelsAndIgnoresHandledPresses`, `CollectionDragTests.AnAncestorThatHandlesTunnelingPressesKeepsTheGesture`
- **DD-COLLECTION-052** (inherited) — When `ItemOrder` is not set, it shall be `Positional`.
  - Tests: `CollectionDropTests.ItemOrderDefaultsToPositional`
- **DD-COLLECTION-072** (inherited) — When `ItemFlow` is not set, it shall be `Auto`.
  - Tests: `CollectionDropTests.ItemFlowDefaultsToAuto`
- **DD-COLLECTION-078** (inherited) — When `DropMode` is not set, it shall be `Insert`.
  - Tests: `CollectionDropTests.DropModeDefaultsToInsert`
- **DD-COLLECTION-080** (inherited) — When `OntoAction` is not set, it shall be `Command`.
  - Tests: `CollectionDropTests.OntoActionDefaultsToCommand`

## Invariants

- At most one item container carries the drop pseudo-classes from a given drop operation at a time.
- The auto-scroll timer runs only while a drag meant for the target is over it.
- `DropCompleted` is called only after the payloads have been inserted.
- The payloads of a collection drag and its `CollectionDragInfo.Items` are in the same order, one entry each.

## Edge cases

- Dropping an item before or after itself leaves the list unchanged: a collection with `Move` sees no change at all (DD-COLLECTION-055), and any other gets a duplicate next to the item, then loses the original (DD-COLLECTION-008). Dropping a selection inside itself gathers it at the location, in index order.
- Avalonia's `VirtualizingStackPanel` handles a `Move` notification as a removal plus an insertion, so a moved item's container is cleared and recycled just as after `Add` and `Remove`; `Move` gives observers one notification per item, not a kept container.
- In a sorted view with equal items, the occurrence rule (DD-COLLECTION-050) picks one of the equal items in the collection, not necessarily the one shown; equal items are interchangeable by `Equals`, so removal and insertion still land next to an equal item.
- A view whose items are not the collection's instances (a projection to view models) maps every index to null: drops append, and moves find nothing to remove unless the payloads are equal to the collection's items.
- Only a `ListBox` exposes its selection model, so other selecting controls drag the pressed item even with several items selected.
- The selection is read when the drag starts, after the press has updated it: a plain press on an unselected item makes it the only selection (DD-DRAG-009), so it drags alone, and a Ctrl-press adds it to the selection, which then drags as a whole.
- A drop into another control doesn't change selection: the target doesn't select the dropped items, and the source keeps whatever selection survives the removal. Only a reorder within one control reselects (DD-COLLECTION-065).
- An item container (or insertion target) whose own `FlowDirection` differs from its list's is mirrored relative to it, so its horizontal zones follow its own direction rather than the list's.
- A reorder within a `ListBox` that shows a filtered or sorted view reselects each dragged item at the first position the view shows an equal item, so with repeated equal values it can select another equal row.
- Gaps resolve among realized containers only. Under virtualization they cover the viewport, so the pointer is always beside one; past the realized range the panel is scrolled out of view.
- Lines are told apart by each container's bounds across the flow. Panels that give every container in a line the line's full height (`WrapPanel`, `UniformGrid`) group them exactly; a custom wrapping panel that aligns shorter items within a line can make a gap beside a short item resolve to a taller neighbor.
- With `ItemOrder` `Sorted` no container is hovered (DD-COLLECTION-051), so `DropMode` has no effect and nothing is dropped onto.
- A replace needs a changeable collection like any transfer (DD-COLLECTION-048), so a fixed-size list such as an array of slots is command-only, although its indexer could replace.
- Swapping onto a null item (an empty slot) puts null in the original's place, which moves the item and leaves its slot empty.
- `SwapOnDrop` puts the replaced item into the source without validating it against the source's interaction ids or `CanDrop`.
- A pointer over the attached control but outside its items panel (its padding, a header in its template) hovers nothing and appends.
- The scroll viewer is looked up when a hover starts and kept until it ends, so a control re-templated in the middle of a hover keeps scrolling the old viewer until the drag leaves.
- DD-COLLECTION-047 covers only what runs inside the drop handler. A `PayloadCommand` that inserts after an `await`, or app code that inserts before the selected item at any other time, still hits the Avalonia bug it works around.

## Threading and lifetime

- UI thread only. The auto-scroll `DispatcherTimer` is created on first use, stopped when the drag ends and never disposed; it holds the operation through its callback while running.

## Platform behavior

- No platform-specific behavior beyond DD-DROP.

## Decisions

- **The drag side removes the payload.** The drop side inserts and then calls `DropCompleted`, and the drag operation removes its original. Reason: only the source knows where the payload lives and whether it should go (a Copy source keeps it). Rejected: the drop side removing from `SourceCollection`, which would couple every target to every source type.
- **Removal checks the index before trusting it.** When a drop completes with Move, the drag side removes the item at the pressed index, shifted by one when the drop inserted into the same collection at or before it, if that index still holds an equal item. Otherwise it removes the first equal item that is not the one the drop just inserted: the one at the drop's target index, or the last item when the drop appended. Reason: the source no longer needs to know what kind of target received the drop, so single-value and command-only targets work, and a wrong index (a command that inserted somewhere else, a collection changed during the drag) degrades to an equality search instead of removing the wrong item. Equality is `Equals`, so boxed value payloads (the sample's Guids) match. Rejected: special-casing each drop-info type in `DropCompleted`, which repeats the bug for the next target kind; reference equality, which can never match a boxed value.
- **A command-only drop reports its location.** Every accepted in-process drop that did something reports back (DD-DROP, "Every accepted in-process drop that did something reports back"). With no transfer, the `CollectionDropInfo` carries the requested location (collection and index) as the target. Reason: the drag side's removal shifts the original's index by the insertion when both are in the same collection, and a command that inserts at the location needs that shift too.
- **The target performs a same-collection reorder.** A Move back into the collection every payload came from uses the collection's `Move` (DD-COLLECTION-055), and the drop info tells the source it has nothing to remove (DD-COLLECTION-056). Reason: observers (DynamicData pipelines, undo stacks, persisted orderings) see a reorder as moves rather than a copy and a deletion, and only the target knows the location; the source still knows nothing about the target's kind, it reads one flag. The split "the target inserts, the source removes" holds for every other drop. Rejected: the target reporting a requested move for the source to perform (the source would need the location and the move algorithm, and `DropCompleted` would no longer follow the transfer).
- **`Move` is found by its signature.** The library calls a public instance `Move(int, int)` through reflection, looked up once per collection type. Reason: `IList` has no move, and the common observable collections (`ObservableCollection<T>`, `AvaloniaList<T>`, DynamicData's) share that method but no interface. Rejected: `ObservableCollection<T>` only (misses the others); a public overridable hook (more API before a consumer needs it; easy to add later).
- **Reorders are all or nothing.** `Move` is used only when every payload's recorded origin is exact. Reason: a half-moved, half-inserted drop would need two reports at once, and these are exactly the conditions under which the moves are exact; anything else (a stale index, mixed origins, a transformed payload) inserts and removes as before.
- **Reorders bypass `TransferPayloadIndexed`.** A subclass that overrides the insert hooks sees them for every drop except same-collection reorders with `Move`. Reason: the hooks insert a single payload, which a move is not.
- **The reorder planner stays O(moved²).** Planning 10,000 moved items took 73 ms (large-collections, 2026-11-26), far less than the 10,000 `Move` calls it plans on a large collection. Rejected: a cleverer planner for no measurable gain.
- **The flow is inferred from the items panel, with an override.** Reason: every built-in panel states its flow, so most apps need no setting, and a custom panel can still declare one with `ItemFlow`. Rejected: a required property on every horizontal list (easy to forget, and a missed setting is the vertical-only bug this replaced).
- **`ItemFlow` names wrapping, not just an orientation.** Its values are `Auto`, `Vertical`, `Horizontal`, `HorizontalWrap` and `VerticalWrap`. Reason: a custom wrapping panel needs to say that it wraps. Rejected: an `InsertionOrientation` of `Vertical` or `Horizontal` with wrapping always inferred from the panel. The panel-to-flow mapping lives in one internal helper (`Internals/ItemFlows`), which items-hosts.md extends with `ItemsRepeater` layouts.
- **`UniformGrid` flows in horizontal lines.** Reason: it arranges its children row-major.
- **`Grid` and `Canvas` are not flows.** Items placed by row and column or by coordinates have no insertion order to show, so they fall back to vertical; they belong to custom surfaces (custom-surfaces.md).
- **Right-to-left zones come from Avalonia's mirroring.** The split reads the pointer in the insertion target's own coordinates, which Avalonia mirrors for a right-to-left control, so the first half is already on the right. Reason: reading `FlowDirection` as well would mirror twice. Rejected: comparing window coordinates and flipping by `FlowDirection`.
- **Gaps resolve to the nearest container.** In the spacing between items (`Spacing`, `ItemSpacing`, `LineSpacing`, container margins) nothing is hit, and the drop used to append. Reason: in a spaced layout such as a thumbnail grid the gap is most of where people aim, and appending at the end is never what they meant. The nearest line wins before the distance along it, so a pointer between two lines inserts in the closer one. Rejected: appending as before; widening each container's hit area (changes the app's layout and hit testing).
- **Neutral pseudo-classes alongside physical ones.** `:dropbefore` and `:dropafter` are set in every flow, next to `:droptop`/`:dropbottom` or `:dropleft`/`:dropright`. Reason: a style written for `:dropbefore` works in every flow and direction, a style that needs the side on screen has it, and `:droptop`/`:dropbottom` keep existing styles working. Rejected: only neutral classes (breaks existing styles); only physical ones (every style repeated per flow and direction).
- **`DropMode` names where the zones are.** `Insert`, `InsertOrOnto` and `Onto` say how a hovered item splits; what an onto drop does is a separate setting. Reason: it reads as the target's choice of zones, next to `ItemFlow` and `ItemOrder`. Rejected: `ItemDropMode` and `ItemZones` (settled 2026-11-28).
- **Mode and behavior are separate settings.** `DropMode` says where the onto zone is and `OntoAction` what an onto drop does. Reason: the two vary independently, and one enum would need every combination. Rejected: a single enum with combined values.
- **`Command` is the default onto behavior.** Reason: acting on an item (filing a message, adding a member) is domain logic the library can't guess; the library supplies the zone, the feedback, the item and the removal.
- **An onto drop reports a count of zero.** Its `CollectionDropInfo` keeps the item's index but a `TargetCount` of zero (DD-COLLECTION-040). Reason: nothing landed there, so removal must not shift a same-collection original past an insert that never happened; with repeated values that shift removed an equal item instead of the dragged one.
- **A replace is reported explicitly.** `CollectionDropInfo.IsReplace` says the payload took an item's place, with the item in `ReplacedPayload` and a `TargetCount` of 1. Reason: removal must neither shift past nor remove the payload in the replaced slot, and a null `ReplacedPayload` can't tell "replaced a null item" from "inserted". Rejected: overloading `TargetCount` (settled 2026-11-28).
- **Replace is single-payload.** Reason: replacing a run of items with a run of payloads has no obvious extent when the counts differ. A larger drag is rejected over items rather than replacing with its first payload, so nothing is dropped silently.
- **A Copy replace is allowed.** The original stays and the replaced item is discarded, as on single-value targets (settled 2026-11-28).
- **Swap lives on the drag side.** `CollectionDragOperation.SwapOnDrop` matches `ItemDragOperation.SwapOnDrop`, and only the source knows where the dragged item was; the target only reports what it replaced. It reuses removal's choice of the original's index, so a swap lands exactly where removal would have removed.
- **A recycled container isn't reported.** Replacing an item makes the panel recycle its container before the drag side sees the drop info, and the replacement's container isn't realized until the next layout (DD-COLLECTION-084). Reason: a detached container belongs to no items control, so the drag side couldn't tell the drop landed in its own control and reselect.
- **Only the item under the pointer takes a drop onto it.** A gap's nearest container (DD-COLLECTION-015) splits in halves even in `Onto` and `InsertOrOnto` (DD-COLLECTION-076). Reason: the gaps are where people aim to insert between items, and in `Onto` mode they are the only place left to insert.
- **The location carries the hovered item.** `CollectionDropLocation.Item` is the item an onto drop lands on, an init-only property so the record's constructor stays as it was. Reason: `DropEventArgs.TargetContext` is the data context of the element hit, which in a nested template may not be the item. Rejected: relying on `TargetContext`.
- **Flat onto differs from tree onto.** A flat `OnTarget` location points at the item, with its index; a tree's points into the node's children (DD-TREE-009). Reason: flat items have no children, and changing the tree's meaning would break every tree consumer.
- **A drop onto itself is rejected by its recorded origin.** DD-COLLECTION-077 compares the hovered slot with the drag's recorded collection and index, and falls back to the payload instance only for drags that record none. Reason: origins are exact for repeated values (the sample's Guids), where comparing by `Equals` would refuse every equal item. It has no message because the gesture does nothing, so there is nothing to explain.
- **Past the last item still appends.** When the nearest container holds the last item and the pointer is past it, no container is hovered and the location has no index. Reason: the result is the same place, and a filtered or sorted view maps "append" and "after the last shown item" differently (DD-COLLECTION-050), so the established append is kept rather than changed in passing.
- **Payloads come from the containers and the selection, not `Payload`.** Reason: `Payload` or `SelectedItem` can differ from the items being dragged, and each payload must match its `CollectionDragItem` index or the wrong item is removed.
- **Drag the selection only when the pressed item is in it.** Reason: pressing an unselected item already makes it the selection (DD-DRAG-009), and dragging a selection the pointer is not on would surprise. Matches Explorer.
- **What a drag carries is named by an enum.** `DraggedItems` is `SelectedItems` or `PressedItem`. Reason: the setting reads as the choice it makes, in code and XAML. Rejected: a `DragsSelection` bool, whose false value does not say that only the pressed item is dragged.
- **Keep the control's order.** Reason: a moved block should look the same in its new place; selection order depends on click history. Rejected: selection order; the pressed item first.
- **Flat lists drag unrealized selected items.** Reason: the selection model gives every selected index and item, so items scrolled out of view are part of the gesture the user made. Trees cannot do the same (DD-TREE, "Trees drag only shown nodes").
- **The library does not select items dropped into another control.** Reason: what the target's selection should be after a drop (the dropped items, unchanged, or cleared) is an app decision, and apps can do it from `PayloadCommand` or `DropCompleted`. Rejected: selecting the dropped items in the target.
- **A reorder within one control keeps its selection, restored explicitly.** After the removal, the drag side selects the dragged items that were selected at drag start, where the drop info says they landed (DD-COLLECTION-065). Reason: Avalonia's selection deselects an item that is removed or moved, whether the collection sees `Add` and `Remove` or `Move`, so every single-item reorder ended with nothing selected, although the press had just selected the item; the user's selection in that control is what they dragged, so keeping it isn't a choice about a target's selection. The positions come from `TargetIndex` and the removed indexes, not from equality, so repeated equal values select the dragged rows, and runs are selected in one batch update. Rejected: relying on `Move` (a probe showed Avalonia deselects moved items too); selecting by item equality in the source collection (selects the first equal row).
- **`:dragging` follows dragged items by display index.** The drag operation records each dragged item's items control and index there when the drag starts, watches that control's `ContainerPrepared` and `ContainerClearing` to keep `:dragging` on whichever containers show those items, and rebases every index it tracks, marked or not, from the control's items' change notifications (DD-COLLECTION-005). Reason: virtualization recycles container instances for other items, so marking instances once left the pseudo-class on the wrong rows after a scroll (auto-scroll does this). Indexes are exact for value payloads that repeat (the sample's Guids). Rebasing all indexes in one step, rather than following `ContainerIndexChanged` for realized containers, keeps them consistent whether the panel handles a change before or after the library. Rejected: matching containers by item equality, which marks every equal item. The session still marks the drag visual, because its preview snapshot must be taken first (DD-SESSION-003).
- **Recorded indexes follow live collections.** A drag rebases its recorded indexes from change notifications until the drop begins (DD-COLLECTION-059). Reason: a live feed inserting rows during a drag made every index stale, so removal and the `Move` reorder fell back to equality, which picks the wrong one of repeated values and scans the collection once per stale original; a notification says exactly how positions moved, so following it costs O(dragged items) per change and keeps indexes exact. Mapping at drag start runs in one UI-thread call, so it always sees the view and the collection in step. Rejected: re-mapping by equality at drop (picks the first equal item, not the dragged one); snapshotting the collection at drag start (O(collection) memory per drag).
- **`CollectionDragInfo.Items` shows the current indexes.** The list the drag operation creates is updated in place, so the drop side's `Move` check, `PayloadCommand` and `DropCompleted` see indexes valid when the drop began. A `CollectionDragInfo` built by app code with its own list is left alone. Rejected: a separate internal index store (the drop side and commands would read stale indexes).
- **Rebasing stops when the drop begins.** The drop's transfer, its command and the source's removal change the collections themselves, and removal already shifts indexes for a same-collection insert (DD-COLLECTION-008), so the drop side freezes the indexes before its transfer (DD-COLLECTION-060); a drop outside removes after rebasing has stopped too. Reason: following the drop's own changes would shift an index twice and remove the wrong one of repeated values. `:dragging` tracking ends there too: it rebases every tracked index on each change, so a drop removing 100,000 rows of a 1M list cost 5.7 ms per removal (about ten minutes) while it still listened, and the dragged rows are about to move or stay anyway.
- **Forgotten indexes fall back to equality.** Removing or replacing an original during the drag forgets its index; at drop, removal looks for an equal item and removes nothing when there is none. Reason: the dragged item is gone; removing an equal one matters only for repeated values, which DD-COLLECTION-009 already accepts.
- **Removal's fallback is one pass.** Exact indexes are claimed first, then every other original takes an equal item in one pass over the collection (DD-COLLECTION-009). Reason: a fallback per original scanned the collection once each. Claiming exact indexes first lets an exact index win over an earlier original's equality search, which the old interleaved order could take from it. Equal items must hash equally.
- **Removal goes through a protected hook, not detection.** `RemoveOriginals` gets each collection's picked indexes (DD-COLLECTION-062). Reason: `IList` has no batch removal, so a drag removing 100,000 rows of a 1M list paid one `RemoveAt` and notification each (3.7 s in Release), while the app owns the collection's type and knows whether one Reset, a `SourceList.RemoveMany` or a compaction pass suits its observers. It matches the other collection hooks (`ResolveSourceIndexes`, `ResolveTargetIndex`, `TransferPayloadIndexed`) and costs nothing for apps that don't override it. Rejected: detecting a public `RemoveRange(int, int)` by reflection as `Move` is (helps only contiguous runs, `ObservableCollection<T>` has none, and it changes notifications without the app asking); an interface the collection implements; a bindable command (no app needs one yet; it can be added later).
- **The library picks, the hook removes.** The picking (exact indexes first, the one-pass fallback, the shift past a same-collection insert) stays in the library, and the hook gets distinct indexes in ascending order, one call per collection. Reason: the picking must stay consistent across apps; a compaction pass and run-length grouping both walk forwards; a tree drag touches several parents, each with its own type. An override that wants the items reads `collection[index]` before removing. Rejected: passing the originals and letting the override pick (every override would repeat DD-COLLECTION-008, 009); descending order (only the default wants it).
- **The default stays one `RemoveAt` per index, and a Reset is the app's trade-off.** Reason: `RemoveAt` is the only removal every `IList` supports, and per-item Remove notifications are what incremental observers (filtered views, `ListBox` selection) handle best for small drags. An override raising one Reset makes observers rebuild (a `ListBox` loses its selection and re-realizes), which pays off only past a size the app knows. In Avalonia 12.2 a `ListBox` restores its selection after a Reset with one `IndexOf` over its items per selected item (10,000 selected in a 1M list took 12.7 s), and clearing a scattered selection is quadratic (30,000 took 3.7 s), so the sample gives the source list a fresh selection model, and detaches the old one, before the Reset (about 5 ms). Bulk inserts and reorders are not covered: the drop side's hooks report the landing index and count to the drag side, so a batch version needs its own design.
- **One insertion adorner is retargeted.** Reason: styles set on a custom `ItemDropAdorner` instance survive hover changes, and no adorner is created per container.
- **Unchangeable collections fail validation, not the drop.** A read-only or fixed-size location collection makes `CanTransfer` false (DD-COLLECTION-048), so the drag is valid only where `PayloadCommand` can execute it. Reason: `Insert` would throw `NotSupportedException`, which Win32 turns into a logged `COMException` after the user saw a valid insertion line; a drop that would throw is a drop that would do nothing, which DD-DROP-038 already rejects while hovering. An app that owns its collections (a DynamicData `SourceList` behind a read-only view) completes the drop in its command. Rejected: catching the exception at drop time.
- **Moves out of unchangeable sources never duplicate.** The drag side skips removal from read-only and fixed-size collections and logs a Warning (DD-COLLECTION-054), and the built-in targets don't transfer a Move whose originals sit in one (DD-DROP-040). Reason: removing would throw after the target already inserted, leaving the item in both places. Commands still run with `Effect = Move`, so an app that owns its collections completes the move itself; Ctrl still copies. Rejected: stripping Move from the allowed effects at drag start (a Move-only source could then drop nowhere, and DynamicData tree reorders would need a subclass); only skipping and logging (duplicates whenever the target transfers).
- **No message for an unchangeable target.** Reason: the other "would do nothing" rejections have none, and a read-only `TargetCollection` without a command is a developer error, not something to explain to the user.
- **Locations fall back to `ItemsSource`.** Reason: platform drops and command-only targets still need an insertion index to hand to `PayloadCommand`.
- **Structural checks run before `CanDrop`.** See DD-COLLECTION-023. Reason: consumers override `CanDrop` for domain validation and should not have to remember to call the base for structural correctness.
- **Respect handled events on collection drags.** Tunneling alone already reaches the operation before `ListBoxItem` selects, so `HandledEventsToo` (formerly true) only overrode an ancestor that marked a tunneling press or move handled: a pan-and-zoom canvas, a design surface or a custom gesture host that claimed the gesture. Reason: Avalonia's convention is that a handled event belongs to whoever handled it, every other drag source (DD-DRAG-003) follows it, and one default is easier to explain. An app that wants the list to drag anyway sets `HandledEventsToo` on the operation. Rejected: keeping it on and documenting why (it defends against no known control); removing the property (apps under a gesture-claiming ancestor still need the opt-in).
- **Work around Avalonia's stale container on drop.** In Avalonia 12.2, inserting an item before the selected item of a `ListBox`, while `AutoScrollToSelectedItem` is on and the panel is a `VirtualizingStackPanel` (the defaults), leaves a stale container: the list shows an extra row and wrong contents until it re-realizes. The insert shifts the selection anchor, and since Avalonia #22002 the auto-scroll that follows runs synchronously, before the panel has handled the insert (regressed between 12.1.6 and 12.2.0, still present on master nightlies on 2026-11-26). Pressing an item selects it, so dropping a copy before it hit this every time. The drop operation holds `AutoScrollToSelectedItem` false at animation priority for the drop's duration (DD-COLLECTION-047), which outranks local values and styles and leaves no value behind. Reason: every consumer with a `ListBox` target is affected, and turning off either setting avoids it. Rejected: fixing only the sample (consumers would still hit it); documenting it without a workaround. Remove once Avalonia fixes the bug (backlog).
- **Map display indexes through the shown neighbor.** A filtered or sorted control shows a collection derived from `TargetCollection` or `SourceCollection`, so its container indexes are positions in the view. The operations map them to the collection through the item shown at that position (DD-COLLECTION-049, 050). Reason: it needs nothing from the app, works with any derived collection that holds the same item instances (an `ObservableCollection` the app re-filters, DynamicData, `DataGridCollectionView`), and keeps relative order for filters. Avalonia 12 has no built-in filtered or sorted view to ask. Rejected: requiring an app-supplied mapping (every app would write the same code); inserting at the display index (the bug this fixed).
- **The identity case is detected by reference.** When the collection is the showing control's `ItemsSource`, indexes pass through unchanged. Reason: zero cost and zero behavior change for lists bound directly.
- **Equal items are matched by occurrence.** Reason: value payloads (the sample's Guids, strings) can repeat, and matching the *k*-th occurrence keeps the mapping exact for filters, which preserve order. Rejected: the first equal item, which collapses duplicates onto one index.
- **Indexes are always in their own collection.** `CollectionDragItem.Index`, `CollectionDropLocation.Index` and `CollectionDropInfo.TargetIndex` refer to the collection next to them. Reason: removal and commands then need no knowledge of views, and `CollectionRemoval` is unchanged. Rejected: carrying both a display index and a collection index (twice the surface, and commands would pick the wrong one).
- **Overridable mappings.** `ResolveTargetIndex` and `ResolveSourceIndexes` are protected virtuals. Reason: a view that knows its source indexes (a `DataGridCollectionView`) can answer directly and handle projections. Rejected: an interface the view must implement.
- **The drag side maps a selection in one batch.** `ResolveSourceIndexes` takes every display index of a collection at once and replaced the per-item `ResolveSourceIndex` (large-collections, 2026-11-26). Reason: mapping one row scans the collection, so a per-item hook made a drag start cost selection × collection (1,000 rows of a 1M list took about a second, 10,000 never started); a batch hook lets the default and app views answer for the whole selection. The package is pre-1.0, so the break was acceptable. Rejected: keeping the per-item hook and detecting overrides (reflection on every drag); keeping both hooks (two hooks to keep consistent). The drop side keeps a per-index hook, since a hover maps one row.
- **A hover maps each row once.** The drop operation remembers what `ResolveTargetIndex` returned for each display index during a hover (DD-COLLECTION-061). Reason: DragOver fires continuously while the pointer rests on a row, and each mapping scans the collection (2.8 ms at 1M rows in Release, about 7 ms in Debug); crossing rows is the only time a new answer is needed, and remembering helps overrides too. Rejected: building the whole map when a hover starts (a hitch on enter for large lists); making the single mapping faster (still O(collection) per row change).
- **The hover memo listens for changes where it can.** Any change notification from the target collection or the control's items clears it, and otherwise a change in either's count does. Reason: a live feed changes positions under the pointer; a changed count is the cheap signal left for collections that don't notify. A non-notifying collection changed in place without a count change keeps its stale answers until the hover ends.
- **Batch mapping groups requests by item.** The default reads each requested item, counts each one's occurrences while reading the view up to the last request, then reads the collection until every occurrence is found (DD-COLLECTION-057). Reason: it keeps the occurrence rule exact for repeated values at O(view + collection) cost: 10,000 rows of a 1M list map in about 30 ms. Equal items must hash equally, since the lookup goes through `GetHashCode`. Rejected: a full display-to-collection map per drag (allocates for every row, not just the dragged ones).
- **Sorted lists are declared, not detected.** `ItemOrder` says who orders the list (DD-COLLECTION-051). Reason: nothing in an `IList` says it is sorted, and an insertion line in a sorted list lies about where the item lands. Rejected: inferring from the view's type (works only for types the library knows). The name reads as what the list is; `InsertionMode` (`AtPosition`/`Append`), which reads as what the drop does, was the alternative.
- **Sorted targets refuse self-drops.** Reason: a self-drop in a sorted list inserts a copy and removes the original, a no-op that would still flash the item.
- **No logical-descendant check.** The former DD-COLLECTION-024 rejected drags whose event source was not a logical descendant of the attached control. Probing found that every source that reaches the target's handlers is one (item containers, template parts such as the empty area's `ScrollContentPresenter`), except the attached control itself: Avalonia's `IsLogicalAncestorOf` is false for the control, so a target whose own surface is hit (a `Border` with a background) rejected drags over it and accepted them over its child. Rejected: moving the check into `CanDropAtLocation`, which keeps that bug for a case nobody found.

## Non-goals

- Cloning payloads automatically on Copy. `CreateCopy` is the hook (DD-COLLECTION-030).
- `Grid` and `Canvas` items panels: items placed by row and column or by coordinates have no insertion order (see custom-surfaces.md).
- Filtered or sorted trees. Trees read every collection from the tree (DD-TREE), so `TreeDragOperation` keeps display indexes.
- Drag sources nested in another drag source's items (a `ListBox` inside an outer `ListBox`'s item). The outer collection operation tunnels first and starts the drag, so the inner list never drags its own items. Too niche to justify arbitrating between sources; a drag handle on the outer item (`RequiresDragHandle`) avoids it.

## Open items

- None.