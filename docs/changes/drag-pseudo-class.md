# A window pseudo-class per kind of drag

## Why

While any drag runs, its source's window has `:dragactive` (DD-SESSION-027). Every drag operation sets the same pseudo-class, so a style can't tell a message drag from a worker drag. For UI that is itself a drop target, that's fine: `:dropavailable` (DD-DROP-042) is set only on targets the running drag is meant for, and the Simple list page's trash uses it. Other UI isn't a drop target, and it has no hook:

- a hint bar, "Drop a message on a folder to file it; hold Ctrl to copy", that should show only while messages are dragged;
- panes that should dim while a drag they can't take part in runs, without becoming drop targets just to receive `:dropavailable`;
- the source list itself, which might show "Dragging from Inbox" in its header.

Today each needs a view-model flag fed by an `IsDragging` binding (DD-DRAG-032), plus a style or converter on that flag: view-model state for a purely visual concern. The drag-in-progress proposal noted this and kept a per-operation pseudo-class as a candidate (drag-in-progress, 2026-11-28).

### Value

- **Drag-specific UI in styles alone.** `Window:drag-app-message Border.mail-hint { IsVisible: True }`, with no view-model property, binding or converter, consistent with the library's "styling hooks rather than hard-coded visuals" goal (ARCHITECTURE §1).
- **Scales with the number of drag kinds.** A page with three kinds of drag gets three pseudo-classes instead of three `IsDragging` bindings and three view-model flags.
- **Works for UI outside the source control's subtree.** `IsDragging` binds only where the operation is declared; a window pseudo-class reaches any element in the window through a style, such as a status bar or a toolbar.
- **Small and additive.** No new API: the ids already name the kinds of drag, and the pseudo-classes are set and cleared in the same place as `:dragactive`.

## What

**A pseudo-class per interaction id.** While a drag runs, the drag session adds `:drag-` plus each of the drag operation's `InteractionIds` to the source's top level, along with `:dragactive`, and removes them when the drag ends, whatever its outcome. Characters a pseudo-class can't hold (anything but letters, digits, `-` and `_`) become `-`, so `app:message` gives `:drag-app-message` and `platform:text` gives `:drag-platform-text`. Nothing is validated, and ids keep their current form.

**Sample:** a hint beside the Drop onto page's Inbox title, "Drop onto a folder to file", shows only under `Window:drag-app-message`.

**What does not change:** `:dragactive` is still set for every drag, and `:dropavailable` is still the hook for drop targets. Drags from other applications set no pseudo-class (DD-SESSION, "Drags from other applications don't set `:dragactive`").

## Decisions

- **Derived from the interaction ids.** Changed during implementation: the first version added an app-named `WindowPseudoClass` property. The ids already name the kinds of drag, so there's no second name to keep in step, and one pseudo-class per id lets a style mean "any drag that carries text". Rejected: `WindowPseudoClass` (grouping is a selector list); requiring pseudo-class-compatible ids such as `app-message` (a prefix is needed anyway, and a mutable `IList<string>` can't be validated when set).
- **`:drag-` plus the id, with what a pseudo-class can't hold as `-`.** Reason: replacing rather than validating keeps every id usable, and the prefix keeps ids clear of `:selected`, `:dragging` and the like. Rejected: the bare id.
- **On the window only, like `:dragactive`.** Reason: the same lifetime and scope as an existing, tested pseudo-class, and a window-level selector reaches anything in it. Rejected: also setting them on the attached control.

## Spec changes

**DD-SESSION** (drag-session.md): DD-SESSION-035 (the pseudo-classes), DD-SESSION-036 (the manual check), edge cases (several ids, collisions, external drags, telling drags apart) and the decisions above.

**DD-DROP** (drop-target.md): the `:dropavailable` decision points UI that isn't a drop target to DD-SESSION-035; DD-DROP-043 covers an availability check that fails the drag.

**DD-DRAG** (drag-source.md): named in its Purpose.

## Tasks

1. Set and clear the pseudo-classes in `DragSession` (`DragDropIds.WindowPseudoClass`). Tests: `DragSessionTests.TheWindowHasAPseudoClassPerInteractionIdWhileTheDragRuns`, `DragSessionTests.TheInteractionIdPseudoClassesAreRemovedAfterAFailedDrag`, `DragDropIdsTests.AnInteractionIdsPseudoClassReplacesWhatAPseudoClassCantHoldWithHyphens`.
2. Sample: the Drop onto page's hint.
3. Manual check on Win32 (DD-SESSION-036).
4. Update DD-SESSION, DD-DROP, DD-DRAG, ARCHITECTURE and `CLAUDE.md`.

## Open questions

- None.

Found during implementation: an `IsDropTargetFor` that throws in the availability check at drag start left the registry holding the drag, so `:dropavailable` stayed on the targets already checked and on targets attached later. `DropTargetRegistry.BeginDrag` now ends the drag before rethrowing (DD-DROP-043, `DropTargetTests.AvailabilityEndsWhenAnAvailabilityCheckFailsTheDrag`).
