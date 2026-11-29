---
id: DD-SESSION
title: Drag session, preview and drops outside targets
package: MonacoLabs.DragDrop
namespaces:
  - MonacoLabs.DragDrop
sources:
  - MonacoLabs.DragDrop/Internals/DragSession.cs
  - MonacoLabs.DragDrop/Internals/DragPlacements.cs
  - MonacoLabs.DragDrop/Adorners/DragPreviewAdorner.cs
  - MonacoLabs.DragDrop/Internals/VisualSnapshot.cs
types:
  - DragPreviewAdorner
tests:
  - DragSessionTests
  - CollectionDragTests
depends:
  - DD-DRAG
---

# Drag session, preview and drops outside targets

## Purpose

One internal `DragSession` exists per drag, created by the drag source (DD-DRAG) just before the platform drag starts and disposed after it returns. It owns the source-side visuals: the `:dragactive` pseudo-class on the source's window, the `:dragging` pseudo-class on the drag visual (a collection drag source keeps it on the other dragged containers itself, DD-COLLECTION-005), and the `DragPreviewAdorner` snapshot that follows the pointer within the source's window. A `DragPreviewAdorner` can also show content built for the drag (`ForContent`), either by the drag source's `CreateDragPreview` override or from its `DragPreviewTemplate`, or a snapshot of one region of the drag visual (`ForRegion`), such as a cell of a control that draws its own content. It also listens to the window's own drag events so that, with `RemoveOnDropOutside`, a drop on part of the window that is not a drop target can remove the payload.

## Requirements

### Dragging pseudo-class

- **DD-SESSION-001** — While a drag runs, the drag visual shall have the `:dragging` pseudo-class, and it shall be removed when the drag ends, whatever its outcome. The containers of the other items a collection drag carries are the drag operation's (DD-COLLECTION-005).
  - Tests: `DragSessionTests.TheDragVisualIsDraggingUntilTheDragEndsWhateverTheOutcome`
- **DD-SESSION-027** — While a drag runs, the source's top level shall have the `:dragactive` pseudo-class, whether or not a preview is shown or drops outside are tracked, and it shall be removed when the drag ends, whatever its outcome.
  - Tests: `DragSessionTests.TheWindowIsDragActiveWhileADragRuns`
- **DD-SESSION-035** — While a drag runs, the source's top level shall also have, for each of the drag operation's `Formats`, the pseudo-class `:drag-` followed by the format with every character other than a letter, digit, `-` or `_` replaced by `-` (`app:message` gives `:drag-app-message`), and they shall be removed when the drag ends, whatever its outcome, a failed drag included.
  - Tests: `DragSessionTests.TheWindowHasAPseudoClassPerFormatWhileTheDragRuns`, `DragSessionTests.TheFormatPseudoClassesAreRemovedAfterAFailedDrag`, `DragDropFormatsTests.AFormatsPseudoClassReplacesWhatAPseudoClassCantHoldWithHyphens`
- **DD-SESSION-036** — On the Drop onto page, the hint beside the Inbox title shall show only while inbox or folder messages are dragged, not while ranks or candidates are, and shall disappear after a drop, a cancel and a drop outside the window.
  - Tests: manual — Win32, `samples/DragDropSample/DropOntoPage` (`:is(TopLevel):drag-app-message`). Checked 2026-11-29.

### Preview

- **DD-SESSION-002** — When `ShowDragPreview` is true, the session shall add the preview the drag source's `CreateDragPreview` returns, when it isn't null, to the adorner layer of the drag visual, or of the attached control when there is no drag visual.
  - Tests: `DragSessionTests.ThePreviewIsAddedToTheSourcesAdornerLayerWhenShown`, `DragSessionTests.TheSessionShowsThePreviewCreateDragPreviewReturns`, `DragSessionTests.ANullPreviewShowsNone`, `DragSessionTests.WithoutADragVisualThePreviewUsesTheAttachedControlsLayer`
- **DD-SESSION-021** — By default, `CreateDragPreview` shall return a template preview when `DragPreviewTemplate` is set and builds content, and otherwise a snapshot of the drag visual when there is one with a size of at least 1×1 DIP, and null otherwise.
  - Tests: `DragSessionTests.ThePreviewIsAddedToTheSourcesAdornerLayerWhenShown`, `DragSessionTests.AVisualWithoutSizeHasNoPreview`, `DragSessionTests.ATemplateWinsOverTheSnapshot`
- **DD-SESSION-023** — A template preview shall be a content preview (DD-SESSION-019) of what `DragPreviewTemplate` builds for the drag's first payload (`DragInfo.Payload`), with that payload as the content's `DataContext` and the badge for every payload the drag carries.
  - Tests: `DragSessionTests.ATemplatePreviewShowsTheFirstPayloadThroughTheTemplate`
- **DD-SESSION-024** — When `DragPreviewGrabPoint` is null, a template preview shall keep the pointer at the same point of its laid-out size, as a fraction of it, as the press was in the drag visual, or at its center when there is no drag visual with a size of at least 1×1 DIP.
  - Tests: `DragSessionTests.ATemplatePreviewKeepsThePressesRelativePoint`, `DragSessionTests.WithoutADragVisualATemplatePreviewIsCentered`
- **DD-SESSION-031** — When `DragPreviewGrabPoint` is set, the default preview, template or snapshot, shall keep that point under the pointer: a relative point as a fraction of the preview's laid-out size, an absolute one in DIPs from its top-left corner. The drag's `GrabOffset` (DD-TRANSFER-017) stays the press point.
  - Tests: `DragSessionTests.ARelativeGrabPointHoldsATemplatePreviewAtThatFractionOfItsSize`, `DragSessionTests.AnAbsoluteGrabPointHoldsATemplatePreviewThatManyDipsFromItsTopLeft`, `DragSessionTests.AGrabPointAlsoPlacesASnapshot`
- **DD-SESSION-022** — When `ShowDragPreview` is false, the drag source shall not call `CreateDragPreview`.
  - Tests: `DragSessionTests.WithoutShowDragPreviewCreateDragPreviewIsNotCalled`
- **DD-SESSION-003** — The drag source shall call `CreateDragPreview` with the drag info, the drag visual and the press point relative to it (or to the attached control when there is no drag visual, the drag's `GrabOffset`, DD-TRANSFER-017) before `:dragging` is applied, so a snapshot shows the visual's normal look.
  - Tests: `DragSessionTests.TheSnapshotShowsTheVisualsNormalLook`, `DragSessionTests.CreateDragPreviewRunsBeforeTheVisualIsDragging`, `DragSessionTests.TheSessionShowsThePreviewCreateDragPreviewReturns`, `DragSessionTests.WithoutADragVisualThePreviewUsesTheAttachedControlsLayer`
- **DD-SESSION-004** — The snapshot shall be rendered at the window's render scaling, and keep the visual's corner radius when the visual is a `Border` or a templated control.
  - Tests: `DragSessionTests.TheSnapshotUsesTheRenderScalingAndKeepsABordersCornerRadius`, `DragSessionTests.TheSnapshotKeepsATemplatedControlsCornerRadius`
- **DD-SESSION-018** — At any render scaling, the preview shall show the whole snapshot at the drag visual's size in DIPs.
  - Tests: `DragSessionTests.TheSnapshotShowsTheWholeVisualAtItsSizeAtAnyScaling`
- **DD-SESSION-005** — The preview shall paint the nearest ancestor's opaque background behind the snapshot (a solid brush with full alpha and opacity, or any non-solid brush), so transparent drag visuals stay legible.
  - Tests: `DragSessionTests.ATransparentVisualShowsTheNearestOpaqueBackgroundBehindIt`, `DragSessionTests.ANonSolidBackgroundCountsAsOpaque`
- **DD-SESSION-006** — The preview shall be hidden until the drag first enters or moves over the source's window, then follow the pointer with its grab point under it (the press point, unless DD-SESSION-024 or 031 say otherwise), except where a target places it (DD-SESSION-029).
  - Tests: `DragSessionTests.ThePreviewIsHiddenUntilTheDragReachesTheWindowThenFollowsThePointer`
- **DD-SESSION-007** — When the drag leaves the window or is dropped, the preview shall be hidden; when the drag ends, it shall be removed from the adorner layer.
  - Tests: `DragSessionTests.ThePreviewHidesWhenTheDragLeavesTheWindow`, `DragSessionTests.ThePreviewHidesOnDropAndLeavesTheLayer`, `DragSessionTests.EndingTheDragDisposesThePreview`
- **DD-SESSION-015** — When the drag ends, the session shall dispose the preview, releasing its snapshot bitmap or its content (DD-SESSION-020).
  - Tests: `DragSessionTests.EndingTheDragDisposesThePreview`
- **DD-SESSION-008** — While the pointer is over the window, the preview shall have `:nodrop` when the current effect is None, `:copy` when it is Copy and the drop would not remove the payload, and `:remove` when dropping there would remove the payload.
  - Tests: `DragSessionTests.ThePreviewShowsWhetherTheDropWouldCopyOrRemove`, `DragSessionTests.ThePreviewShowsNoDropWhereNothingAcceptsTheDrag`

- **DD-SESSION-016** — When a drag carries more than one payload, the preview shall have the `:multiple` pseudo-class, report the count in `PayloadCount`, and show it in a badge over its top-right corner.
  - Tests: `DragSessionTests.APreviewOfSeveralPayloadsShowsTheirCount`
- **DD-SESSION-019** — `DragPreviewAdorner.ForContent` shall create a preview whose child is the given control (inside a panel with the count badge when the drag carries several payloads), with no backdrop and no copied corner radius, and otherwise with the placement, pseudo-classes, badge and defaults of a snapshot preview (DD-SESSION-006, 008, 014, 016 and 017).
  - Tests: `DragSessionTests.AContentPreviewShowsItsContentWithTheStatesAndBadgeOfASnapshot`, `DragSessionTests.AContentPreviewPaintsNoBackdropAndKeepsNoCornerRadius`
- **DD-SESSION-032** — A content preview shall keep the `RelativePoint` given to `ForContent` under the pointer: an absolute one in DIPs from the content's top-left corner, a relative one as a fraction of the content's laid-out size, placed again whenever that size changes.
  - Tests: `DragSessionTests.AContentPreviewShowsItsContentWithTheStatesAndBadgeOfASnapshot`, `DragSessionTests.AContentPreviewResolvesARelativeGrabPointOnceLaidOut`
- **DD-SESSION-020** — Disposing a content preview shall remove its content from the preview without disposing it, so the same control can show in a later preview.
  - Tests: `DragSessionTests.DisposingAContentPreviewReleasesItsContentForReuse`
- **DD-SESSION-028** — `DragPreviewAdorner.ForRegion` shall create a snapshot preview of only the part of the source inside the given rectangle, at the window's render scaling and at that part's size in DIPs, placed so the press keeps the point of the region it had in the source; it shall return null when that part is smaller than 1×1 DIP. Otherwise it behaves as a snapshot preview (DD-SESSION-005, 006, 008, 016), with no copied corner radius.
  - Tests: `DragSessionTests.APreviewCanShowARegionOfTheDragVisual`
- **DD-SESSION-029** — On a DragEnter or DragOver for which the drop target under the pointer offers a placement (DD-DROP-048), the preview shall show with its top-left at that placement instead of at the pointer; on the next event no target places, it shall follow the pointer again.
  - Tests: `DragSessionTests.ATargetsPlacementPreviewReplacesTheFloatingPreview`, `DragSessionTests.LeavingTheTargetRestoresTheFloatingPreview`
- **DD-SESSION-030** — On the Image editor sample, dragging a sample image or the floating layer over the canvas shall show the preview snapped to the 8 px grid and kept inside the canvas, and the drop shall land the image where the preview showed it; pasted images and image files dropped from Explorer shall become the layer, and Apply shall draw it into the picture.
  - Tests: manual — Win32, `samples/DragDropSample/ImageEditorPage`. Checked 2026-11-29.
- **DD-SESSION-026** — Dragging one or several inbox messages shall show their template card, and dragging one or several workers their code-built summary, each following the pointer at its grab point with the count badge, dimmed over targets that reject the drag, and leaving the drop adorners under it visible.
  - Tests: manual — Win32, `samples/DragDropSample/DropOntoPage` (inbox and folder messages, `DragPreviewTemplate`) and `samples/DragDropSample/ListBoxPage` (`WorkerDragOperation`). Checked 2026-11-28.
- **DD-SESSION-033** — Dragging an inbox or folder message, one or several workers, or an Image editor sample image shall hold its preview by its center whichever part of the source was pressed, and a placement preview on the Image editor canvas shall still land where the drop puts the image.
  - Tests: manual — Win32, `samples/DragDropSample/DropOntoPage` (`DragPreviewGrabPoint="50%,50%"`), `samples/DragDropSample/ListBoxPage` (`WorkerDragOperation`) and `samples/DragDropSample/ImageEditorPage` (`SampleDragOperation`). Checked 2026-11-29.

### Watching the window

- **DD-SESSION-009** — When a preview is shown or `RemoveOnDropOutside` is true, and the window does not already set `AllowDrop`, the session shall set it for the drag's duration and clear it afterwards.
  - Tests: `DragSessionTests.TheSessionAllowsDropsOnTheWindowOnlyForTheDrag`, `DragSessionTests.AWindowThatAlreadyAllowsDropsKeepsIt`
- **DD-SESSION-010** — While the pointer is over a part of the window where no element below the window sets `AllowDrop` explicitly and no handler has marked the drag event handled, the session shall report effect None, or, when `RemoveOnDropOutside` is true, Move if allowed, else Copy, else Link. This holds whether the session or the app set the window's `AllowDrop`.
  - Tests: `DragSessionTests.WhereNothingAllowsDropsTheSessionReportsNoneOrTheRemoveEffect`, `DragSessionTests.OverAnElementThatAllowsDropsTheSessionLeavesTheEffectAlone`, `DragSessionTests.AWindowThatAllowsDropsItselfStillHasAreasOutsideAnyTarget`, `DragSessionTests.AnAreaWhoseDragEventsTheAppHandlesIsNotOutsideAnyTarget`
- **DD-SESSION-011** — When the drag is dropped on such a part of the window and `RemoveOnDropOutside` is true, the session shall report the drop as outside any target (DD-DRAG-021).
  - Tests: `DragSessionTests.ADropWhereNothingAllowsDropsIsOutsideAnyTargetWithRemoveOnDropOutside`, `DragSessionTests.ADropOnATargetIsNotOutside`, `DragSessionTests.AWindowThatAllowsDropsItselfStillHasAreasOutsideAnyTarget`, `DragSessionTests.AnAreaWhoseDragEventsTheAppHandlesIsNotOutsideAnyTarget`
- **DD-SESSION-012** — Drops outside the window and canceled drags shall never count as outside any target.
  - Tests: `DragSessionTests.ACanceledDragOrADropOutsideTheWindowIsNeverOutsideAnyTarget`
- **DD-SESSION-013** — Dropping an order slot's item on the window background shall clear the slot, and dropping it on the desktop or pressing Esc shall not.
  - Tests: manual — Win32, `samples/DragDropSample/SingleItemPage` (slots use `RemoveOnDropOutside`); repeat for the Desktop page's file list. Checked 2026-11-25.

### Preview defaults

- **DD-SESSION-014** (inherited) — The preview shall not be hit-testable, shall have opacity 0.6, a `0 8 20 0 #40000000` box shadow and the highest z-index in its layer.
  - Tests: `DragSessionTests.ThePreviewIsPassiveTranslucentShadowedAndOnTop`
- **DD-SESSION-017** (inherited) — The count badge shall be 20 DIPs tall with fully rounded ends, the accent color (DD-ADORNERS-019) as its fill and white 12 DIP semibold text, and overhang the preview's corner by 8 DIPs.
  - Tests: `DragSessionTests.APreviewOfSeveralPayloadsShowsTheirCount`
- **DD-SESSION-025** (inherited) — When `DragPreviewTemplate` is not set, it shall be null.
  - Tests: `DragSessionTests.DragPreviewTemplateDefaultsToNull`
- **DD-SESSION-034** (inherited) — When `DragPreviewGrabPoint` is not set, it shall be null.
  - Tests: `DragSessionTests.DragPreviewGrabPointDefaultsToNull`

## Invariants

- After the drag ends, the drag visual has no `:dragging`, its window has no `:dragactive`, the preview is out of the adorner layer, the window handlers are removed and the window's `AllowDrop` is as it was.

## Edge cases

- When the app sets `AllowDrop` on the window to accept drops there, its window handlers must mark the DragEnter, DragOver and Drop events handled. Otherwise the session treats the area as outside any target (DD-SESSION-010): it overrides the app's effect, and with `RemoveOnDropOutside` a drop there removes the payload.
- A drag visual with no adorner layer (not in a visual tree with one) gets no preview, but still gets `:dragging`. A preview `CreateDragPreview` built for it is disposed unshown, which releases a content preview's content.
- An override of `CreateDragPreview` that returns the same `DragPreviewAdorner` instance for every drag gets it disposed after the first; build a new adorner per drag, wrapping a reused control if wanted (DD-SESSION-020).
- The preview lives only in the source window. Over other windows and other applications, only the platform cursor shows.
- `:dragactive` is set on the source's window only: another window of the app the drag crosses doesn't get it. A drag from another application never sets it.
- `:dragactive` doesn't say which drag runs: every drag operation in the window sets the same pseudo-class. UI meant for one kind of drag styles its drop target's `:dropavailable` when it is one, such as a trash zone (DD-DROP-042, 045), and otherwise the window's pseudo-class for that drag's format (DD-SESSION-035), such as a hint bar under `Window:drag-app-message`. Several formats make a selector list: `Window:drag-app-message, Window:drag-app-draft`.
- A drag sets one pseudo-class per format, so a drag offering `app:message` and `platform:text` sets both `:drag-app-message` and `:drag-platform-text`. The formats are read when the drag starts; changing them mid-drag takes effect on the next drag.
- Formats that differ only in the replaced characters share a pseudo-class: `app:message` and `app-message` both give `:drag-app-message`.
- Only drags this library starts set the pseudo-classes, on their source's window. A file dragged in from Explorer doesn't set `:drag-platform-files`, for the same reason it doesn't set `:dragactive`.
- The preview's snapshot is static: changes to the drag visual during the drag do not appear.
- A snapshot preview of several payloads shows only the pressed container, with the count badge; the other dragged containers show only `:dragging`. A template preview shows only the first payload; an override of `CreateDragPreview` can summarize them all.
- `DragPreviewGrabPoint` applies to the previews the default `CreateDragPreview` builds. A slot drag's region preview (DD-SURFACE) keeps the press point within the slot, and an override of `CreateDragPreview` honors the property only if it reads it.
- A snapshot is the drag visual's own size, so a null `DragPreviewGrabPoint` and the press point coincide there; `50%,50%` still centers it.
- A `DragPreviewTemplate` that builds no content (`Build` returns null) leaves the snapshot. The template's `Match` is not called, so it is built for whatever the first payload is.
- A template preview inherits the source window's styles and resources once it is in the adorner layer, so styles can target it (`DragPreviewAdorner:nodrop Border.card`).

## Threading and lifetime

- UI thread only. The session lives exactly as long as `DoDragDropAsync`: created before it, disposed by `using` after it returns or throws.
- The session disposes the preview when the drag ends (DD-SESSION-015), which releases its snapshot bitmap. A disposed preview shows nothing; a caller of the public `DragPreviewAdorner.Create` owns the preview and disposes it.

## Platform behavior

- On Win32, the platform raises DragLeave instead of Drop when the last DragOver returned None. DD-SESSION-010 returns a non-None effect over non-target areas when tracking drops, so the Drop arrives.
- On Win32, a drop outside the window and an Esc cancel both make `DoDragDropAsync` return None, which is why neither removes (DD-SESSION-012).

## Decisions

- **The preview is an adorner, not the OS drag image.** Reason: Avalonia exposes no cross-platform drag image API. An adorner can be styled with pseudo-classes and matches the app's look. Rejected: native drag images per platform.
- **The preview hook returns a `DragPreviewAdorner`, not any control.** `CreateDragPreview` on the drag source builds it (DD-SESSION-002). Reason: the adorner owns placement, the effect pseudo-classes and the badge, so a custom preview keeps them without reimplementing them; code builds content and wraps it with `ForContent`. Rejected: returning a bare `Control` (the session would wrap it anyway, and an app couldn't subclass the adorner).
- **A placement preview replaces the floating preview over its target.** Agreed 2026-11-29 (custom-surfaces). Reason: two previews, one at the pointer and one at the snapped spot, is confusing; the snapped one is where the object will actually land. The target offers the placement per event, held weakly by the event args, and the session's window handler, which runs after the target's on the same event, consumes it, so leaving the target needs no cleanup and the innermost target that offers one wins. Rejected: a second preview at the placement; storing the placement on the `DragInfo` (stale once the pointer leaves the target, whose handler then no longer runs).
- **Drags within one control use the platform drag loop.** Agreed 2026-11-29 (custom-surfaces). Moving an object inside one control, like the editor's layer, is a drag like any other: cursor effects, Esc cancels, the placement preview. Reason: one drag path keeps one set of rules and tests. Rejected: a capture-based move inside one control (a second drag path to spec and test).
- **A region preview is a factory, `ForRegion`.** Agreed 2026-11-29 (custom-surfaces). Its grab offset is relative to the source, like `Create`'s, so a `CreateDragPreview` override passes its own `grabOffset` through and the region starts out where it is drawn. Reason: a surface that renders its own cells has no control per cell to snapshot, and the slot drag side's `CreateDragPreview` needs one call to build a cell's preview. It renders the whole source and crops the region, which costs a render of the source once per drag. Rejected: a `Create` overload taking the region (two public overloads with optional parameters, which the public API analyzer flags and callers misread); a grab offset relative to the region (every caller would subtract the region's corner).
- **Content previews paint no backdrop.** `ForContent` shows the control as it is. Reason: the backdrop (DD-SESSION-005) stands in for what a snapshot misses behind a transparent visual; content built for the preview paints its own background and corners.
- **Disposing a content preview releases its content.** Reason: an app may build its preview control once and reuse it, and a control still parented to the last preview can't be added to the next. The preview doesn't dispose the content, because the app owns it. Rejected: leaving the content attached (reuse throws), and disposing an `IDisposable` content (it isn't the preview's).
- **The template's data is the first payload.** Reason: it lets an app reuse the item templates it already has, with compiled bindings typed to the item. A preview that needs every payload or the drag info overrides `CreateDragPreview`. Rejected: the `DragInfo` as data (every binding goes through `Payload.`, and item templates can't be reused).
- **A template preview keeps the relative grab point by default.** Reason: a template close to the visual's size then feels like the snapshot, and a smaller card still sits under the pointer where the press was. Rejected: always centering (a row pressed near its left edge would jump), and the absolute press offset (it can fall outside a smaller card).
- **Where the preview is held is a `RelativePoint`, `DragPreviewGrabPoint`.** Agreed 2026-11-29 (preview-grab-point). Avalonia's `RelativePoint` already expresses a fraction of the size and DIPs from the top-left, parses from XAML (`50%,50%`, `12,12`) and is familiar from `RenderTransformOrigin`. Reason: a card shaped unlike its row reads poorly held at the row's press point; held at its center it moves the same way whichever part of the row was pressed. Rejected: a `DragPreviewAnchor` enum (a few fixed choices, and insets need another property).
- **A null grab point follows the press.** Reason: the default placement isn't a fixed point, so it needs a value of its own, and null leaves every existing app unchanged. Rejected: a sentinel `RelativePoint`.
- **One grab point for template and snapshot previews.** Reason: it describes the drag operation's preview, whatever builds it. A custom `CreateDragPreview` reads the property if it wants to honor it.
- **The grab point moves only the floating preview.** `DragInfo.GrabOffset` and `DropEventArgs.GrabOffset` stay the press point in the drag visual. Reason: they say where the object was grabbed, for placing it (`Position - GrabOffset`, DD-SESSION-029), which a preview held elsewhere doesn't change.
- **`ForContent` takes a `RelativePoint`.** Agreed 2026-11-29 (preview-grab-point). One factory, whose parameter says whether the point is a fraction of the content's size or in DIPs, so a `CreateDragPreview` override can hold content it can't measure yet by its center or a corner. Reason: a `Point` overload beside it would make two public overloads with optional parameters, which the public API analyzer flags (as for `ForRegion`), and an absolute point is one constructor away. Rejected: an overload beside the `Point` one; a public `ForContentAtRelativePoint`.
- **A template preview is placed from its laid-out size.** The preview moves again when the layout pass that first sizes it runs, before it renders. Reason: content measured before it is in the window misses the window's styles and theme, so its size could be wrong. Rejected: measuring the detached content.
- **The template lives on the drag side.** Reason: the preview belongs to the source's session and window, and the source knows the payload type. Rejected: a target-side preview (targets don't own the preview, and it would change as the drag crosses targets).
- **The preview is translucent at 0.6.** Reason: it sits under the pointer, right over the drop adorners that show where the drop goes; at 0.9 the onto outline and insertion lines behind it were hard to see. Apps restyle `Opacity` on `DragPreviewAdorner` for another value.
- **The window's pseudo-class is `:dragactive`.** Agreed 2026-11-28. Reason: `:dragging` on the window would make `Window:dragging ListBoxItem:dragging` ambiguous, since the dragged item has `:dragging` too. Rejected: `:dragging` on the window.
- **A drag's window gets a pseudo-class per format.** Agreed 2026-11-29 (drag-pseudo-class). Reason: UI that isn't a drop target, such as a hint bar or a pane that dims, had no hook for one kind of drag but a view-model flag fed by `IsDragging`; a window pseudo-class reaches anything in the window through a style. The formats already name the kinds of drag, so there's no second name to keep in step, and one pseudo-class per format lets a style mean "any drag that carries text". Rejected: an app-named `WindowPseudoClass` property (built first; a second name for what the formats say, and grouping is just a selector list); requiring pseudo-class-compatible formats such as `app-message` (formats lose their namespaced look, a prefix is needed anyway, and a mutable `IList<string>` can't be validated when set).
- **The pseudo-class is `:drag-` plus the format, with what a pseudo-class can't hold as `-`.** Reason: pseudo-class names are identifiers, so `app:message` can't be used as is, and replacing characters rather than validating keeps every format usable. The prefix keeps formats clear of Avalonia's and the library's own pseudo-classes (`:selected`, `:dragging`) and reads as what it means. Rejected: the bare format (`Window:app-message` doesn't say a drag runs, and could collide); rejecting formats with other characters (formats are a plain list, so only drag start could reject them, as a failed drag).
- **The drag's pseudo-classes go on the window only, like `:dragactive`.** Reason: the same lifetime and scope as an existing pseudo-class, and a window-level selector reaches anything in it. Rejected: also setting them on the attached control (`:dragging` marks the drag visual, and `IsDragging` covers the control).
- **Drags from other applications don't set `:dragactive`.** Agreed 2026-11-28. Reason: they become known only when they enter a window and leave without a reliable signal per window, so the pseudo-class couldn't be cleared reliably. A later change could set it while an external drag is over a window.
- **Removing on drop outside is limited to the source window.** Reason: outside the window the library cannot tell a drop on the desktop from a cancel (Platform behavior), and removing on cancel would lose data.
- **The preview owns its snapshot.** `DragPreviewAdorner` implements `IDisposable` and disposes its bitmap. Reason: the adorner creates the bitmap in `Create`, so it is the natural owner, and `IDisposable` tells other callers of `Create` to release it. Rejected: an internal release method called only by the session, which leaks for any other caller of the public `Create`.
- **The snapshot is copied into a 96 DPI bitmap.** It is rendered at the window's scaling, then its pixels move to a bitmap whose pixels and DIPs agree. Reason: Avalonia 12.2's `Image` draws a bitmap above 96 DPI from a source rectangle of its size in DIPs, which Skia reads as pixels, so at 150% the preview showed only the snapshot's top-left two thirds, stretched to the visual's size. Rejected: drawing the bitmap with a source rectangle in pixels (breaks if Avalonia changes how it reads it); rendering at 96 DPI under a scale transform (the renderer that would take one is internal to Avalonia).
- **The session only injects `AllowDrop` when the window lacks it.** Reason: changing an app's own `AllowDrop` value would change which drops the app accepts.
- **An unhandled drag event marks an area as outside any target, even when the app owns the window's `AllowDrop`.** The session's window handlers are added when the drag starts, so they run after the app's own handlers and see whether one handled the event. Reason: without this, setting `AllowDrop` on the window silently disabled `RemoveOnDropOutside` and `:remove`. Rejected: never treating an area as outside when the app owns `AllowDrop` (the old behavior), and reading the app's effect, which can't tell an accepting handler from no handler because Avalonia starts each event with the allowed effects.

## Non-goals

- A preview that follows the pointer outside the source window.
- Animating the preview back to the source on cancel.

## Open items

- None.
