# Changelog

All notable changes to the MonacoLabs.DragDrop package are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the package uses
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Fixed

- Files dropped onto an app in the browser were refused while hovering, because browsers hide a drag's data until the drop. A platform drag whose data can't be read yet is now accepted while hovering when the target has a `PayloadCommand`, and checked in full on the drop; `CanDrop` overrides can test for it with the new `IsPlatformDataPending`.

## [0.7.0-preview1] - 2026-12-01

The first public preview, for .NET 10 and Avalonia 12.2. The API may change before 1.0; the
[guide](https://github.com/stevemonaco/MonacoLabs.DragDrop/blob/main/GUIDE.md) covers all of it.

### Operations

- Drag and drop operations attached to controls in XAML (`DragDrop.DragOperation`, `DragDrop.DropOperation`) and bound to view models.
- Single values (`ItemDragOperation` / `ItemDropOperation`) with TwoWay `Payload` and `PayloadTarget`, and `SwapOnDrop`.
- Flat lists (`CollectionDragOperation` / `CollectionDropOperation`): reorder with `Move`, move between lists, multi-selection drags in list order, filtered and sorted views mapped to their underlying collection, `ItemOrder="Sorted"`, fixed-size and read-only collections, and a `RemoveOriginals` hook for batch removal from large lists.
- Horizontal, wrapping and grid item flows inferred from the items panel, drops in the gaps between items, and right-to-left lists.
- Drops onto items (`DropMode`, `OntoAction`): handed to a command, or replacing the item, with swaps.
- Trees (`TreeDragOperation` / `TreeDropOperation`): before, after and inside zones, hover-to-expand, and no drops into a dragged node's own subtree.
- Surfaces that draw their own content: slot operations (`SlotDragOperation` / `SlotDropOperation`) for cells, and placement previews (`ResolvePlacement`) for free positioning.
- Files and text to and from other applications (`platform:files`, `platform:text`), never moved out of their source.

### View models and validation

- `PayloadCommand` with `DropEventArgs`, `DragStartedCommand` and `DragEndedCommand`, each with a parameter converter that turns the library's arguments into the view model's own types, and a bindable `IsDragging`.
- Validation by overriding `CanDrop` and returning `Reject(message)`, shown on the target and bindable through `ErrorMessage`.
- Formats (`Formats`, `AcceptedFormats`) that decide which targets each drag is meant for.
- Effects from the modifier keys (Ctrl or Option copies, Shift moves), `AllowedEffects`, and a `CreateCopy` hook.

### Feedback and styling

- A snapshot or templated drag preview (`DragPreviewTemplate`, `DragPreviewGrabPoint`, `CreateDragPreview`) with a count badge for several payloads.
- Drop highlight, insertion line and region adorners with built-in control themes, replaceable per target.
- Pseudo-classes for styling: `:dropover`, `:dropavailable`, `:dropbefore` / `:dropafter` / `:dropinside` and their screen sides, `:dragging`, `:dragactive` and `:drag-<format>` on the window, and the preview's `:nodrop` / `:copy` / `:remove` / `:multiple`.
- Auto-scroll near a list's edges, drag handles, ignored press sources, and `RemoveOnDropOutside`.

### Platforms

- Trim- and NativeAOT-compatible (`IsAotCompatible`), checked by real drags compiled with NativeAOT in CI.
- Tested on Windows, and in the browser through Avalonia's in-process drag; Linux and macOS haven't been checked with real drags.

[Unreleased]: https://github.com/stevemonaco/MonacoLabs.DragDrop/compare/v0.7.0-preview1...HEAD
[0.7.0-preview1]: https://github.com/stevemonaco/MonacoLabs.DragDrop/releases/tag/v0.7.0-preview1
