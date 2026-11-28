# Telling the rest of the UI that a drag is in progress

## Why

Nothing outside the dragged element can tell that a drag is running. The drag source sets `:dragging` on its own visual (DD-SESSION-001) and raises `DragFailed` when a drag fails, and that is all. Apps commonly want to:

- show a trash zone or a "drop here" area only while something is being dragged;
- highlight every target that would accept the current drag before the pointer reaches it, and dim the rest;
- know in the view model that a drag started or ended (pause live updates, show a hint, log what happened).

Today that needs a subclass of every drag operation, plus app-wide plumbing. Prompted by the review of 2026-11-26.

## What

**Drag side.** `DragOperationBase` gains:
- `IsDragging`, a read-only bindable property, true from just before the platform drag starts until it ends. A view model binds it with `Mode=OneWayToSource`.
- `DragStarted` and `DragEnded` events. `DragEnded` carries the drag's `DragInfo`, the final effect, and whether it was dropped outside a target (DD-SESSION-011). `DragFailed` keeps firing for failures, and `DragEnded` follows it.

**Window.** While a drag started by this library runs, the source's window has a `:dragactive` pseudo-class, so any style can react: `Window:dragactive ListBoxItem:pointerover { Background: Transparent }`. It is the same for every drag, so UI for one kind of drag (a trash zone) styles its drop target's `:dropavailable` instead.

**Drop side: available targets.** While an in-process drag runs, every attached drop operation for which the drag is meant (DD-DROP's targeting: an interaction id matches, the payload count is acceptable, the self-drop rule) sets `:dropavailable` on its control, in any window of the app. A target the pointer is over still gets `:dropover` when the drop is valid, as today. Availability does not run `CanDrop`, which needs a hover position.

**What does not change:** hover feedback, validation and effects. Drags from other applications only become known when they enter a window (see open questions).

## Decisions

- **A bindable property and events, not commands.** Reason: `IsDragging` covers the common view-model need (show or hide something) with an ordinary binding, and events cover code that needs the details; neither forces an `ICommand` on view models. Rejected: `DragStartedCommand` / `DragEndedCommand` for now (a backlog candidate).
- **Availability is targeting only.** Reason: targeting depends only on the drag, so it is right for every target at once; validation can depend on the pointer position (collection locations, slots) and would light targets that then reject. Rejected: running `CanDrop` with no hover.
- **A registry of attached drop operations.** Available targets are found through an app-wide registry that `Attach` adds to and `Detach` removes from, holding operations weakly. Reason: drag events only reach the element under the pointer, so a target elsewhere can't learn about the drag from Avalonia. Rejected: walking the visual tree of every window at drag start (slow, and misses windows opened mid-drag).
- **The window's pseudo-class is `:dragactive`, a target's is `:dropavailable`.** Reason: `:dragging` on the window would match `Window:dragging ListBoxItem:dragging` ambiguously, since the dragged item has `:dragging` too; `:dropavailable` says the target would take the drag, next to `:dropover` for the one under the pointer. Rejected: `:dragging` on the window, `:dropcandidate`.
- **Drags from other applications are left out.** Reason: they become known only when they enter a window and leave without a reliable signal per window, so `:dragactive` and availability couldn't be cleared reliably. A later change could set `:dragactive` while an external drag is over a window.
- **Pseudo-classes for styling, properties for view models.** Reason: the library's styling hooks are pseudo-classes (ARCHITECTURE §1); view models can't observe pseudo-classes.

## Spec changes

**DD-DRAG**
- Added: `IsDragging` is true from just before the platform drag starts until it returns, whatever the outcome.
- Added: `DragStarted` is raised after the payloads resolve and before the platform drag starts; `DragEnded` after it returns, with the effect and the dropped-outside flag, and after `DragFailed` when the drag failed.

**DD-SESSION**
- Added: while a drag runs, the source's top level has `:dragactive`, removed when the drag ends.

**DD-DROP**
- Added: "While an in-process drag started by this library runs, a drop target for which the drag is meant (DD-DROP-004, 035) shall have `:dropavailable`, removed when the drag ends or the operation is detached."
- Targeting must be callable from the drag's data alone, without a `DragEventArgs`: an internal refactor of `IsDropTargetFor`'s logic, behavior unchanged.

**DD-WIRING**: attaching registers the drop operation for availability and detaching unregisters it; the registry does not keep operations alive.

ARCHITECTURE §5 and CLAUDE.md: the new pseudo-classes in the styling hooks list.

## Tasks

Each task first writes the listed tests and confirms they fail, then changes the code, updates the spec and cites the tests.

1. ~~**Drag-side state and events.**~~ Done: DD-DRAG-032 to 035, the decisions "A bindable property and events, not commands" and "`DragEnded` follows `DragFailed`", and edge cases (a `DoDragDrop` override that skips the base reports None; handler exceptions). New `DragStartedEventArgs` and `DragEndedEventArgs` (`DragInfo`, `Effect`, `DroppedOutsideTarget`). A platform failure is now caught where the drag runs, not only in the moved handler, so `DragEnded` can follow `DragFailed`; the base `DoDragDrop` records the effect and the drop outside for it.
2. ~~**Window pseudo-class.**~~ Done: DD-SESSION-027, the decisions on the name and on drags from other applications, an edge case (only the source's window), and the invariant. The session sets `:dragactive` whether or not it shows a preview or tracks drops.
3. ~~**Available targets.**~~ Done: DD-DROP-042, 043, 044 and DD-WIRING-013, the decisions on targeting only, the registry, the name, external drags and pseudo-classes versus properties, and edge cases (the stand-in event, availability fixed at drag start). Added `ATargetAttachedDuringTheDragIsAvailable` and `WiringTests.AnAttachedDropOperationIsNotKeptAliveByTheLibrary`. Rather than refactoring `IsDropTargetFor` to work without a `DragEventArgs`, each target runs it on a stand-in DragEnter event built from the drag's data, so overrides of `IsDropTargetFor`, `CanGetPayload` and `TryGetPayloads` decide availability the same way they decide hovering. `TargetsWithoutAMatchingIdAreNotAvailable` and the not-kept-alive test passed before the change, as guards.
4. ~~**Sample.**~~ Done. Simple Collection: a trash in a bottom bar of fixed height (so showing it doesn't move the lists), hidden until its own `:dropavailable` rather than `Window:dragactive`, which is the same for every drag in the window (DD-DROP-045, the decision "UI for one kind of drag styles `:dropavailable`", the DD-SESSION edge case, and a backlog candidate for a window pseudo-class named by the drag operation; `AHiddenTargetCanShowItselfThroughAvailabilityAndTakeTheDrop` passed before any change, as a guard), with a `TrashDropOperation` (an empty `DropOperationBase` subclass, so command-only) whose `DeleteCommand` executes only for a Move and counts the deleted items; the drag side removes them. The status line beside it reads `IsDraggingFromInbox` / `IsDraggingFromArchive`, bound from each list's `IsDragging` with `OneWayToSource`, and the deleted count. ListBox: the three team lists (`ListBox.team`) get the accent fill and border while `:dropavailable`; every worker drag carries all three ids, so all three light up.
5. **Manual check on the Win32 sample.** Pick items up on both pages; the trash appears and disappears, teams light up, and both reset after a drop, a cancel and a drop outside.
6. **Close.** Names settled, specs cite every test, this proposal is deleted.

## Open questions

None. Settled 2026-11-28: the names are `:dragactive` and `:dropavailable`; drags from other applications are left out; no commands for now (a backlog candidate at the close).
