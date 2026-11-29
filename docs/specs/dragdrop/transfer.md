---
id: DD-TRANSFER
title: Formats and the data transfer
package: MonacoLabs.DragDrop
namespaces:
  - MonacoLabs.DragDrop
sources:
  - MonacoLabs.DragDrop/DragDropFormats.cs
  - MonacoLabs.DragDrop/Info/DragInfo.cs
  - MonacoLabs.DragDrop/Info/DropInfo.cs
  - MonacoLabs.DragDrop/Info/DropEventArgs.cs
types:
  - DragInfo
  - DropInfo
  - DropEventArgs
tests:
  - FormatTests
  - DropTargetTests
  - CollectionDropTests
  - EndToEndTests
depends:
  - DD-WIRING
---

# Formats and the data transfer

## Purpose

Defines what a drag carries and how a drop target recognizes it. Formats name what a drag carries: a drag source offers its payloads in one or more (`Formats`), a drop target accepts some (`AcceptedFormats`), and each payload travels once per format in an in-process `DataTransfer`, one item per payload, together with a `DragInfo`. A drag carries one payload, or several when it drags a selection (DD-COLLECTION, DD-TREE). `DropInfo` goes back to the drag source on drop, and `DropEventArgs` goes to the target's `PayloadCommand`. The drag side builds the transfer (DD-DRAG), and the drop side reads it (DD-DROP). The platform ids are in DD-PLATFORM.

## Requirements

### Formats

- **DD-TRANSFER-001** (inherited) — When `Formats` is not set on a drag operation, or `AcceptedFormats` on a drop operation, it shall be the single format `app:default`.
  - Tests: `FormatTests.DragOperationsDefaultToTheAppDefaultFormat`, `FormatTests.DropOperationsAcceptTheAppDefaultFormatByDefault`
- **DD-TRANSFER-002** — A drop target shall accept a drag when any one of its `AcceptedFormats` is present in the drag's data, regardless of the other formats the drag offers.
  - Tests: `EndToEndTests.AnyOneSharedFormatIsEnough`, `DropTargetTests.ADragCarryingOneOfTheTargetsAcceptedFormatsIsMeantForIt`
- **DD-TRANSFER-003** — When `Formats` or `AcceptedFormats` is set from XAML as a comma-separated string, each format shall be one entry.
  - Tests: `EndToEndTests.CommaSeparatedFormatsFromXamlAreSeparateEntries`

### Data transfer layout

- **DD-TRANSFER-004** — For each payload and each non-platform format in the drag's `Formats`, the data transfer shall hold the payload under an in-process data format named by that format, in that payload's item.
  - Tests: `EndToEndTests.TheDragsDataHoldsThePayloadUnderEachFormatAndTheDragInfoInOneItem`, `EndToEndTests.SeveralPayloadsTravelOneItemEachInOrderWithTheDragInfoOnTheFirst`
- **DD-TRANSFER-005** — The data transfer shall hold the drag's `DragInfo` under the in-process format `app:dragmetadata`.
  - Tests: `EndToEndTests.TheDragsDataHoldsThePayloadUnderEachFormatAndTheDragInfoInOneItem`
- **DD-TRANSFER-006** — The data transfer shall hold one item per payload, in payload order, with the drag's `DragInfo` on the first.
  - Tests: `EndToEndTests.TheDragsDataHoldsThePayloadUnderEachFormatAndTheDragInfoInOneItem`, `EndToEndTests.SeveralPayloadsTravelOneItemEachInOrderWithTheDragInfoOnTheFirst`
- **DD-TRANSFER-007** — When a drop target reads the payloads, it shall take them, in item order, from the first of its own non-platform formats that has an in-process value, in the order of its `AcceptedFormats`.
  - Tests: `EndToEndTests.TheTargetReadsThePayloadOfItsFirstAcceptedFormatThatHasOne`

### DragInfo

- **DD-TRANSFER-008** — `DragInfo` shall carry the drag operation that created it, the press position relative to the drag source's attached control, a copy of the drag's formats, the id of the pointer that pressed, and the payloads resolved when the drag started, in order (`Payloads`), with `Payload` the first of them.
  - Tests: `EndToEndTests.TheDragInfoDescribesTheDragWithACopyOfItsFormats`, `EndToEndTests.SeveralPayloadsTravelOneItemEachInOrderWithTheDragInfoOnTheFirst`
- **DD-TRANSFER-009** — `DragInfo.Formats` shall be a copy, so later changes to the operation's `Formats` do not change it.
  - Tests: `EndToEndTests.TheDragInfoDescribesTheDragWithACopyOfItsFormats`
- **DD-TRANSFER-017** — `DragInfo.GrabOffset` shall be the press point relative to the drag visual (DD-DRAG `ResolveDragVisual`; a collection's pressed container), or to the drag source's attached control when there is no drag visual. The base `DoDragDrop` sets it before the drag runs.
  - Tests: `EndToEndTests.TheDropSeesWhereTheDraggedVisualWasGrabbed`, `DragSessionTests.WithoutADragVisualThePreviewUsesTheAttachedControlsLayer`

### DropInfo

- **DD-TRANSFER-010** — `DropInfo` shall carry the drop's `DragEventArgs`, the hovered control, the pointer position relative to the drop target's attached control and whether the payload took the place of the target's value (`IsReplace`: true for a single-value target, a slot target that transferred and a collection replace, DD-COLLECTION-081), with that value in `ReplacedPayload`.
  - Tests: `EndToEndTests.TheDropInfoDescribesTheDrop`, `SurfaceTests.AMoveRemovesFromTheSourceSlot`, `SurfaceTests.ACommandOnlySurfaceReceivesTheSlot`, `CollectionDropTests.AReplaceDropReplacesTheItemAndReportsIt`, `CollectionDropTests.AnInsertIsNotAReplace`

### DropEventArgs

- **DD-TRANSFER-011** — `DropEventArgs.Target` shall be the drop event's source element, and `TargetContext` shall be that element's `DataContext`, or null when the source is not a `StyledElement`.
  - Tests: `EndToEndTests.TheCommandSeesTheElementDroppedOnAndItsContext`
- **DD-TRANSFER-012** — `DropEventArgs.Items` shall hold every in-process payload of an in-process drop, in order (or their copies on a Copy drop, DD-DROP-026), or the dropped files or text for a platform drop (DD-PLATFORM).
  - Tests: `DropTargetTests.ACopyDropAssignsTheCreatedCopy`, `CollectionDropTests.ACopyDropInsertsTheCreatedCopy`, `CollectionDropTests.AMoveDropIgnoresCreateCopy`, `CollectionDropTests.SeveralPayloadsAreInsertedTogetherInOrder`, `CollectionDropTests.ACopyDropCopiesEachPayload`
- **DD-TRANSFER-013** — `DropEventArgs.Offset` shall be `OnTarget` for single-value targets, and the hovered offset for collection and tree targets (DD-COLLECTION).
  - Tests: `EndToEndTests.ASingleValueTargetDropsOnTargetWithNoLocation`, `CollectionDropTests.ATransferringDropAlsoRunsTheCommandWithThePayloadOffsetAndLocation`
- **DD-TRANSFER-014** — `DropEventArgs.Location` shall be the insertion point for collection and tree targets, and null for single-value targets.
  - Tests: `EndToEndTests.ASingleValueTargetDropsOnTargetWithNoLocation`, `CollectionDropTests.ATransferringDropAlsoRunsTheCommandWithThePayloadOffsetAndLocation`
- **DD-TRANSFER-015** — `DropEventArgs.Effect` shall be the effect computed on Drop (DD-EFFECTS-009), which for a platform drop is Copy or Link (DD-PLATFORM).
  - Tests: `DropTargetTests.DropEventArgsCarriesTheDropEffect`
- **DD-TRANSFER-016** — `DropEventArgs.Position` shall be the pointer position relative to the drop target's attached control, at the drop or, for `CanExecute` while hovering, at that event.
  - Tests: `DropTargetTests.DropEventArgsCarriesThePointerPositionInTheTarget`
- **DD-TRANSFER-018** — `DropEventArgs.GrabOffset` shall be the drag's `DragInfo.GrabOffset`, so the dropped object's top-left in the target is `Position - GrabOffset`, and zero for a drag without a `DragInfo` (from another application).
  - Tests: `EndToEndTests.TheDropSeesWhereTheDraggedVisualWasGrabbed`
- **DD-TRANSFER-019** — `DropEventArgs.Slot` shall be the hovered slot on a slot target (DD-SURFACE), and null on other targets.
  - Tests: `SurfaceTests.ACommandOnlySurfaceReceivesTheSlot`

## Invariants

- Every drag started by this library carries `app:dragmetadata`, so `TryGetDragInfo` succeeds for any in-process drag.
- A drag carries one or more payloads, and its data transfer holds one item per payload.

## Edge cases

- Two formats carrying the same payload is the normal case. A target that accepts several of them reads the payloads once (DD-TRANSFER-007).
- `GrabOffset` is zero until the base `DoDragDrop` sets it: in `DragStarted` handlers, and for the whole drag when an override of `DoDragDrop` doesn't call the base.
- Formats are case-sensitive strings. The `app:` and `platform:` prefixes are conventions, except the two exact platform formats, which map to the platform's data formats.
- A drag from another instance of the same app is not in-process: Avalonia's in-process formats do not cross process boundaries, so only its platform formats are visible.

## Threading and lifetime

- `DragInfo` and `DropInfo` hold references to controls and event args. They live as long as whoever keeps them. The library keeps neither after the drop returns.
- Data formats are created once per format and reused, so DragOver does not allocate them (`FormatTests.TheDataFormatForAFormatIsCreatedOnce`).

## Platform behavior

- In-process formats never reach the OS. Only the platform formats (DD-PLATFORM) produce data other applications can read.
- Avalonia's Windows and X11 backends offer other applications a single item for every format except files, which is why platform text is carried once, on the first item (DD-DRAG-018), while files go one per item. In-process drops on Win32 receive the original `DataTransfer`, so every item reaches the target.

## Decisions

- **Every target reports a replace.** `IsReplace` is on `DropInfo`, not only on `CollectionDropInfo`, and single-value and slot targets set it. Reason: a drag side that swaps (`SwapOnDrop`) needs to know whether the target replaced a value, and `ReplacedPayload` alone can't tell an empty slot from no replace; the flag was moved before the first release, while moving it broke nobody. A list's drag side now swaps with every kind of target through it (DD-COLLECTION-083). Rejected: keeping it on `CollectionDropInfo`, so a list's drag side could never swap with a single-value or slot target.
- **They're called formats, offered and accepted.** Agreed 2026-11-29. A drag operation's `Formats` are what it offers, a drop operation's `AcceptedFormats` what it takes. Reason: each one is the data format the payload is stored under, the platform ones are real data formats, and two names say which side offers and which accepts. Rejected: `InteractionIds` on both sides (vague, and a drop operation's XAML didn't say it filters), `Kinds`/`AcceptedKinds` (hides that platform entries are data formats), `Types` (clashes with .NET types), `Groups` and `Contexts` (suggest symmetric membership).
- **Formats select targets, not payload types.** One drag can offer several formats, and each target accepts some of them. Reason: a source shared by several targets (the ListBox page's worker pool feeding three teams) needs to be told apart by the targets without a type check on the payload. Rejected: matching on payload type, which cannot distinguish two targets that both take `WorkerViewModel`.
- **`DropEventArgs` carries the effect.** Reason: a command that inserts the payload itself must know whether the source keeps its item (Copy) or loses it (Move), for example to clone on Copy. Rejected: leaving commands to recompute it from the modifier keys, which duplicates DD-EFFECTS and cannot see the source's allowed effects.
- **The payload is stored once per format.** Reason: `DataTransfer` looks up by data format, and a target only knows its own formats. Rejected: one shared data format plus a format list, which would make every target parse the list.
- **One `DataTransfer` item per payload.** Reason: it is how Avalonia and the platforms represent multi-item drags, so several files reach other applications as several files. Rejected: one item holding a list, which other applications cannot read and which breaks `TryGetPayload<T>` for every existing override. Building the data for 100,000 payloads took 60 ms, once per drag (large-collections, 2026-11-26), so the cost doesn't justify a different shape.
- **The grab offset travels with the drag.** Agreed 2026-11-29 (custom-surfaces). `DragInfo` and `DropEventArgs` carry `GrabOffset`, measured from the drag visual. Reason: placing a dropped object where it was let go needs the point it was held by as well as the pointer, or it jumps so its corner is under the pointer; the drag source already computed it for the preview. It's a property of `DropEventArgs`, not a constructor parameter, so existing constructions keep compiling. It's set by the base `DoDragDrop`, where the drag visual is resolved, so `ResolveDragVisual` still runs once per drag; `DragStarted` handlers, which run before it, see zero. Rejected: measuring from the attached control (`DragOrigin` already is, and a list row's own corner is what a placement needs); a name other than `GrabOffset`, which `CreateDragPreview`'s parameter already uses.
- **`Payload` stays, as the first payload.** `DragInfo.Payload` and `TryGetPayload<T>` read the first of `Payloads`. Reason: single-item code and `CanDrop` overrides keep working unchanged. Rejected: removing them, which breaks every override for the common single-item case.

## Non-goals

- Serializing payloads across processes.

## Open items

- None.
