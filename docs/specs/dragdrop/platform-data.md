---
id: DD-PLATFORM
title: Platform files and text
package: MonacoLabs.DragDrop
namespaces:
  - MonacoLabs.DragDrop
sources:
  - MonacoLabs.DragDrop/PlatformFormats.cs
  - MonacoLabs.DragDrop/DragDropFormats.cs
types:
  - PlatformFormats
tests:
  - FormatTests
  - PlatformDropTests
depends:
  - DD-TRANSFER
---

# Platform files and text

## Purpose

`PlatformFormats` names the two formats that map to platform data formats, so drags can exchange files and text with other applications. On a drag operation they add platform data next to the in-process payload (DD-DRAG-018, DD-DRAG-019); on a drop operation they accept that data from any source, this app included. The drop-side handling is in DD-DROP-016 and the collection variant in DD-COLLECTION; the effect rule is DD-EFFECTS-007.

## Requirements

- **DD-PLATFORM-001** — `PlatformFormats.Files` (`platform:files`) shall map to the platform file format, and `PlatformFormats.Text` (`platform:text`) to the platform text format; every other id shall map to an in-process format.
  - Tests: `FormatTests.TheFilesFormatMapsToThePlatformFileDataFormat`, `FormatTests.TheTextFormatMapsToThePlatformTextDataFormat`, `FormatTests.OtherFormatsMapToAnInProcessDataFormat`
- **DD-PLATFORM-002** — A drop target listing a platform id shall accept that platform data from any source, including other applications and drags from this app that offer the same platform format, while its `PayloadCommand` can execute it (DD-DROP-038), since a platform drop does nothing else.
  - Tests: `PlatformDropTests.ATargetAcceptingThePlatformTextFormatTakesTextFromAnotherApp`, `PlatformDropTests.ADragFromThisAppOfferingOnlyAPlatformFormatTheTargetAcceptsIsAPlatformDrop`, `PlatformDropTests.APlatformDropWithoutACommandThatCanExecuteShowsNone`
- **DD-PLATFORM-003** — A drop shall be a platform drop when the drag carries no in-process payload for the target's non-platform accepted formats.
  - Tests: `PlatformDropTests.ADragFromThisAppOfferingOnlyAPlatformFormatTheTargetAcceptsIsAPlatformDrop`, `PlatformDropTests.AMatchingInProcessFormatMakesTheDropInProcess`
- **DD-PLATFORM-004** — When a platform drop carries files and the target lists `platform:files`, `DropEventArgs.Items` shall hold the dropped `IStorageItem`s; otherwise, when it carries text and the target lists `platform:text`, `Items` shall hold that one string.
  - Tests: `PlatformDropTests.APlatformDropOfFilesPassesTheStorageItems`, `PlatformDropTests.APlatformDropOfTextPassesTheTextAsTheOnlyItem`, `PlatformDropTests.ADragOfSeveralFilesFromThisAppPassesEveryFile`
- **DD-PLATFORM-005** — A platform drop shall never transfer (never change an item target's `PayloadTarget` or insert into a collection target's `TargetCollection`), never call `DropCompleted` and always set `DropEventArgs.IsPlatformDrop`.
  - Tests: `PlatformDropTests.APlatformDropLeavesPayloadTargetAndNeverCompletesTheDrag`
- **DD-PLATFORM-006** — When a drag carries both files and text and the target accepts both formats, `Items` shall hold the files.
  - Tests: `PlatformDropTests.FilesWinOverTextWhenTheTargetListsBoth`
- **DD-PLATFORM-007** — When a drag lists a platform id but `ResolvePlatformText` or `ResolvePlatformFile` returns null, the drag shall carry no data for that id.
  - Tests: `PlatformDropTests.APlatformFormatWhoseResolverReturnsNullCarriesNoData`
- **DD-PLATFORM-012** — While a platform drag hovers and offers files or text the target accepts that can't be read yet (`IsPlatformDataPending`), the drag shall be valid when `PayloadCommand` is set, without calling `CanExecute`. The drop shall read the data and validate it as DD-DROP-038 says, reporting None when it still can't be read.
  - Tests: `PlatformDropTests.FilesThatCannotBeReadUntilTheDropAreAcceptedWhileHoveringAndPassedOnTheDrop`, `PlatformDropTests.PendingPlatformDataWithoutACommandShowsNone`, `PlatformDropTests.PlatformDataStillUnreadableOnTheDropReportsNone`
- **DD-PLATFORM-008** — Dragging a file from Explorer onto the Desktop page's file list shall add it, and Explorer shall keep the original.
  - Tests: manual — real OLE drag from Explorer onto `samples/DragDropSample/DesktopPage`. Checked on Win32 2026-11-25.
- **DD-PLATFORM-009** — Dragging a snippet from the Desktop page into another application's text field (Notepad, a browser) shall insert its text.
  - Tests: manual — real OLE drag from `samples/DragDropSample/DesktopPage` into another app. Checked on Win32 2026-11-25.
- **DD-PLATFORM-010** — Dragging several selected files from the Desktop page into Explorer shall copy every one of them, and the list shall keep them.
  - Tests: manual — real OLE drag from `samples/DragDropSample/DesktopPage` into Explorer. Checked on Win32 2026-11-25.
- **DD-PLATFORM-011** — Dragging several selected snippets from the Desktop page into another application's text field shall insert their texts, one per line.
  - Tests: manual — real OLE drag from `samples/DragDropSample/DesktopPage` into another app. Checked on Win32 2026-11-25.

## Invariants

- No platform drop removes anything from a source, in this app or another.

## Edge cases

- A drag from this app that advertises both an in-process id and `platform:text` is an in-process drop for a target listing the in-process id, and a platform drop for a target listing only `platform:text`.
- With the default `ResolvePlatformText`, a payload without a `ToString()` override offers its type name as text.
- A target can accept a platform format together with in-process formats; the in-process payload wins whenever one matches.

## Threading and lifetime

- Platform data is read on the UI thread during the drop. `IStorageItem`s keep whatever handles the platform gives them; the library does not dispose them.

## Platform behavior

- Format support follows Avalonia's platform backends. The sample is only checked on Win32 (DD-PLATFORM-008, 009).
- Browser (Avalonia 12.2): the backend has no platform drag source, so a drag's platform formats never leave the page. Drops onto the page arrive through HTML drag events, whose data is hidden until the drop (DD-PLATFORM-012). The backend reads text synchronously through `DataTransferItem.getAsString`, whose callback always runs later, so dropped text arrives as an empty string.

## Decisions

- **Platform data goes to `PayloadCommand`, not the transfer target.** Reason: files and text rarely have the payload's type, so they need a view-model decision (copy the file, create an item from the text). Assigning them to a typed `PayloadTarget` would fail or silently store the wrong type.
- **Unreadable platform data is checked on the drop, not refused while hovering** (agreed 2026-12-01). Reason: browsers expose only a drag's formats until the drop, and a hover reported as None makes the browser skip the drop entirely, so no file could be dropped onto an Avalonia browser app. Pending is decided per event (not a Drop, no in-process payload, an accepted platform format present but unreadable), so platforms that expose the data while hovering keep the full check. Rejected: calling `CanExecute` with empty `Items` while pending (commands that check their items would refuse every hover).
- **Platform formats are plain formats.** Reason: one mechanism selects both in-process and platform data, so a source opts into exporting text the same way it opts into any other format. Rejected: separate `ExportsText`/`AcceptsFiles` flags.

## Non-goals

- Formats beyond files and text (images, HTML, custom clipboard formats).
- Producing virtual files for in-memory payloads.

## Open items

- None.
