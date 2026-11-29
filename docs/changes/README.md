# Change proposals

New work starts here. A change proposal is a short file, `docs/changes/<name>.md` (kebab-case), describing one change to the library: a new feature, a behavior change or a fix that needs design. It exists while the change is being agreed and built. When the change lands, its content lives in the specs (`docs/specs/`) and the file is deleted; git history keeps it.

Small fixes that need no design skip the proposal: take the item from [`docs/BACKLOG.md`](../BACKLOG.md) and update the affected spec with the fix.

## Current proposals

| Proposal | Depends on |
|---|---|
| [drag-lifecycle-commands.md](drag-lifecycle-commands.md): `DragStartedCommand` / `DragEndedCommand` on drag operations, the Simple list status line reporting outcomes | — |
| [preview-grab-point.md](preview-grab-point.md): `DragPreviewGrabPoint` and a `RelativePoint` overload of `DragPreviewAdorner.ForContent`, so previews are held at the center or a corner | — |
| [drag-pseudo-class.md](drag-pseudo-class.md): `WindowPseudoClass`, a window pseudo-class per kind of drag, a hint bar on the Drop onto page | — |
| [fixed-slot-swaps.md](fixed-slot-swaps.md): replaces into fixed-size lists, emptying fixed slots on a Move, list swaps with single values and slots, a loadout sample | — |
| [styled-operations.md](styled-operations.md): operations declared in styles and control themes, starting with a probe of Avalonia's `<Template>` setters | — |

Suggested order: drag-lifecycle-commands (before the 0.7 preview), then preview-grab-point, drag-pseudo-class, fixed-slot-swaps, styled-operations.

## Format

```markdown
# <Title>

## Why

What problem it solves, for whom, and what prompted it (a backlog item, a bug, a request).

## What

The change, in a few paragraphs: the behavior after it lands, and what does not change.

## Decisions

Each choice the change makes: the decision, the reason, and the alternatives rejected. These move into the governing spec's Decisions section when the change lands.

## Spec changes

Per spec id: requirements added (draft wording, no ids yet), requirements changed (by id, new wording), requirements struck (by id, with the reason). A new feature names its new spec file.

## Tasks

The ordered work items, each with its tests. Manual checks on the sample are listed as tasks.

## Open questions

What must be settled before or during the work. Empty before implementation starts.
```

## Lifecycle

1. **Draft** the proposal and settle its open questions.
2. **Implement** it. Each task updates its spec as it goes: requirements, their `Tests:` lines, and the Decisions section.
3. **Close**: when the tests are green and the specs say what the code does, delete the proposal and remove the backlog lines it resolved. Anything left undone goes back into the backlog.
