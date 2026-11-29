# A window pseudo-class per kind of drag

## Why

While any drag runs, its source's window has `:dragactive` (DD-SESSION-027). Every drag operation sets the same pseudo-class, so a style can't tell a message drag from a worker drag. For UI that is itself a drop target, that's fine: `:dropavailable` (DD-DROP-042) is set only on targets the running drag is meant for, and the Simple list page's trash uses it. Other UI isn't a drop target, and it has no hook:

- a hint bar, "Drop a message on a folder to file it; hold Ctrl to copy", that should show only while messages are dragged;
- panes that should dim while a drag they can't take part in runs, without becoming drop targets just to receive `:dropavailable`;
- the source list itself, which might show "Dragging from Inbox" in its header.

Today each needs a view-model flag fed by an `IsDragging` binding (DD-DRAG-032), plus a style or converter on that flag: view-model state for a purely visual concern. The drag-in-progress proposal noted this and kept a per-operation pseudo-class as a candidate (drag-in-progress, 2026-11-28).

### Value

- **Drag-specific UI in styles alone.** `Window:draggingmail Border.mail-hint { IsVisible: True }`, with no view-model property, binding or converter, consistent with the library's "styling hooks rather than hard-coded visuals" goal (ARCHITECTURE §1).
- **Scales with the number of drag kinds.** A page with three kinds of drag gets three pseudo-classes instead of three `IsDragging` bindings and three view-model flags.
- **Works for UI outside the source control's subtree.** `IsDragging` binds only where the operation is declared; a window pseudo-class reaches any element in the window through a style, such as a status bar or a toolbar.
- **Small and additive.** One string property, set and cleared in the same place as `:dragactive`.

## What

**`WindowPseudoClass`**: a string property on `DragOperationBase`, null by default. When it is set, the drag session adds that pseudo-class to the source's top level along with `:dragactive` while a drag from this operation runs, and removes it when the drag ends, whatever its outcome. It must start with `:`; setting it to anything else throws `ArgumentException`. Several operations may share a pseudo-class, such as every operation that drags messages.

**Sample:** the Drop onto page's mail list sets `WindowPseudoClass=":draggingmail"`, and a hint bar above the folders shows only under `Window:draggingmail`.

**What does not change:** `:dragactive` is still set for every drag, and `:dropavailable` is still the hook for drop targets. Drags from other applications set no pseudo-class (DD-SESSION, "Drags from other applications don't set `:dragactive`").

## Decisions

- **Named by the app, not derived from interaction ids.** Reason: ids such as `app:meals` and `platform:files` contain characters a pseudo-class can't, one drag can carry several ids, and the app knows what the UI calls the drag. Rejected: `:drag-<id>` pseudo-classes generated per interaction id.
- **On the window only, like `:dragactive`.** Reason: the same lifetime and scope as an existing, tested pseudo-class, and a window-level selector reaches anything in it. Rejected: also setting it on the attached control (`:dragging` already marks the drag visual, and `IsDragging` covers the control).
- **Validated when set.** Reason: `PseudoClasses.Set` would accept a name without `:` that no selector can match, and the mistake would show up only as a style that never applies.

## Spec changes

**DD-SESSION** (drag-session.md):

- Added: "While a drag from an operation whose `WindowPseudoClass` is set runs, the source's top level shall have that pseudo-class, and it shall be removed when the drag ends, whatever its outcome."
- Added: "Setting `WindowPseudoClass` to a value that doesn't start with `:` shall throw `ArgumentException`."
- Added (inherited): "When `WindowPseudoClass` is not set, it shall be null."
- Edge cases: the `:dragactive` note on telling drags apart now points to `WindowPseudoClass` as well as `:dropavailable`.

**DD-DRAG** (drag-source.md): the property, owned by the drag source, named in its Purpose.

## Tasks

1. Add `WindowPseudoClass` to `DragOperationBase.props.cs` with validation, pass it to `DragSession`, and set and clear it with `:dragactive`. Update `PublicAPI.Unshipped.txt`.
   Tests (`DragSessionTests`): `AWindowPseudoClassIsSetOnlyWhileItsDragRuns`, `AWindowPseudoClassIsRemovedAfterAFailedDrag`, `AWindowPseudoClassWithoutAColonThrows`, `TheWindowPseudoClassDefaultsToNull`.
2. Sample: the Drop onto page's hint bar.
3. Manual check on Win32: the hint shows only while messages are dragged, not while ranks are, and disappears after a drop, a cancel and a drop outside.
4. Update DD-SESSION, DD-DRAG and `CLAUDE.md` (the pseudo-class list).

## Open questions

- **Name.** `WindowPseudoClass` says where it goes. `ActivePseudoClass` (the backlog's name) says when, and `DragPseudoClass` is shortest. Recommended: `WindowPseudoClass`.
