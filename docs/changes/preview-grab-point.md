# Where the pointer holds a preview

## Why

A template preview keeps the pointer at the same *relative* point as the press in the drag visual (DD-SESSION-024). That works when the preview is shaped like the item. It reads poorly when it isn't, which is the usual reason to build a preview in the first place:

- A wide list row previewed as a small card: a press near the row's right end holds the card by its right edge, and a press near the middle of a tall row holds a short card by its middle. Where the pointer lands on the card depends on where the row was pressed, not on what suits the card.
- A preview built in code (`CreateDragPreview` with `DragPreviewAdorner.ForContent`) must give an *absolute* grab offset, but its content isn't laid out yet, so it can't compute "the center" or "a fraction of the width". The relative placement that template previews use is internal (`ForContentAtRelativePoint`).

Both of the sample's code-built previews work around this today:

- `ListBoxPage/WorkerDragOperation` builds a summary card and holds it at a fixed `(16, 12)`, with a comment that "the card's size isn't known until it's laid out".
- `ImageEditorPage/SampleDragOperation` holds an image at its center by computing the center from the bitmap's pixel size, which works only because it knows that size up front.

Prompted by two backlog candidates from custom-drag-preview (2026-11-28): a styled `DragPreviewAnchor`, and a public relative-grab `ForContent`.

### Value

- **Previews that feel held on purpose.** A card held at its center or by a corner moves the same way whichever part of the row was pressed. That is how drag previews behave in file managers and boards.
- **Settable in XAML.** One property on the drag operation, next to `DragPreviewTemplate`, with no subclass. The Drop onto page's mail card gets it in one attribute.
- **Code previews without guesswork.** `CreateDragPreview` overrides can say "center" or "top-left with a 12-pixel inset" without knowing the content's size, which removes the magic numbers in the sample and in apps.
- **No behavior change by default.** Unset, previews are placed exactly as today.

## What

**`DragPreviewGrabPoint`**: a styled `RelativePoint?` on `DragOperationBase`. Null (the default) keeps DD-SESSION-024: the press's relative point in the drag visual. Set, it is the point of the preview kept under the pointer, either relative to the preview's laid-out size (`50%,50%` is the center, `0%,0%` the top-left corner) or absolute in DIPs (`12,12`). It applies to the previews the default `CreateDragPreview` builds: template previews and snapshots. A snapshot is the drag visual's own size, so null and the press point coincide there, but `50%,50%` centers a snapshot too.

**`DragPreviewAdorner.ForContent(Control content, RelativePoint grabPoint, int payloadCount = 1)`**: a public overload beside the existing `Point` one. A relative point is resolved once the content is laid out, as template previews are now; an absolute one behaves like the `Point` overload. The internal `ForContentAtRelativePoint` becomes this overload.

**Sample:**
- `WorkerDragOperation` holds its card at its center (`RelativePoint.Center`), and the comment and the `(16, 12)` go.
- `SampleDragOperation` uses `RelativePoint.Center` instead of computing it from the bitmap.
- The Drop onto page's mail card sets `DragPreviewGrabPoint="50%,50%"`.

**What does not change:** `DragInfo.GrabOffset` and `DropEventArgs.GrabOffset` stay the press point in the drag visual, because they describe where the *object* was grabbed for placement (`Position - GrabOffset`), not where the floating preview is held. Placement previews (`ResolvePlacement`) are unaffected. Region previews (`ForRegion`, slot drags) keep the press point within the slot.

## Decisions

- **A `RelativePoint`, not an enum.** Avalonia's `RelativePoint` already expresses "a fraction of the size" and "DIPs from the top-left", parses from XAML (`50%,50%`, `12,12`) and is familiar from `RenderTransformOrigin`. Reason: an enum (`Center`, `TopLeft`, ...) covers a few fixed choices and needs another property for insets. Rejected: the `DragPreviewAnchor` enum from the backlog line.
- **Null means "follow the press".** Reason: the current behavior isn't a fixed point, so it needs a value of its own, and null keeps every existing app unchanged. Rejected: a sentinel `RelativePoint`.
- **One property for template and snapshot previews.** Reason: the setting describes the drag operation's preview, whatever builds it. A custom `CreateDragPreview` reads the property if it wants to honor it.
- **An overload, not a new name.** `ForContent(content, RelativePoint)` beside `ForContent(content, Point)`. Reason: same factory, same result, and the parameter type says which kind of point it is. Rejected: making `ForContentAtRelativePoint` public under that name.

## Spec changes

**DD-SESSION** (drag-session.md):

- Changed DD-SESSION-024: "When `DragPreviewGrabPoint` is null, a template preview shall keep the pointer at the same point of its laid-out size, as a fraction of it, as the press was in the drag visual, or at its center when there is no drag visual with a size of at least 1×1 DIP."
- Added: "When `DragPreviewGrabPoint` is set, the default preview, template or snapshot, shall keep that point under the pointer: a relative point as a fraction of the preview's laid-out size, an absolute one in DIPs from its top-left corner."
- Added: "`DragPreviewAdorner.ForContent` with a `RelativePoint` shall keep that point of the content under the pointer, resolving a relative point against the content's laid-out size, and otherwise create the same preview as DD-SESSION-019."
- Added (inherited): "When `DragPreviewGrabPoint` is not set, it shall be null."
- Decisions: the four above.

## Tasks

1. Add `DragPreviewGrabPointProperty` / `DragPreviewGrabPoint` to `DragOperationBase.props.cs`, and the `RelativePoint` overload of `ForContent`, replacing `ForContentAtRelativePoint`. Update `PublicAPI.Unshipped.txt`.
2. Apply the property in `DragOperationBase.CreateDragPreview` for both branches.
   Tests (`DragSessionTests`): `ByDefaultATemplatePreviewIsHeldAtThePresssRelativePoint` (existing behavior, kept), `AGrabPointHoldsATemplatePreviewThere`, `ARelativeGrabPointIsAFractionOfThePreviewsSize`, `AnAbsoluteGrabPointIsInDips`, `AGrabPointAlsoPlacesASnapshot`, `ForContentWithARelativePointResolvesItOnceLaidOut`, `TheGrabPointDefaultsToNull`.
3. Sample: `WorkerDragOperation`, `SampleDragOperation` and the Drop onto page's mail card, as above.
4. Manual check on Win32: the worker card, the mail card and an image sample each stay centered under the pointer whichever part of the source was pressed, and placement previews on the Image editor page still land where they did.
5. Update DD-SESSION and `CLAUDE.md` (the preview description under `RemoveOnDropOutside`).

## Open questions

- **Name.** `DragPreviewGrabPoint` pairs with `GrabOffset`, but the two mean different things here: one is where the preview is held, the other where the object was pressed. `DragPreviewOrigin` and `DragPreviewHoldPoint` are the alternatives. Recommended: `DragPreviewGrabPoint`, with the summary saying it affects only the floating preview.
