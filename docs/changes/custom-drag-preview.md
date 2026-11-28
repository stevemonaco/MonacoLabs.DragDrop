# Custom drag previews: built in code or from a XAML template

## Why

The drag preview is always a snapshot of the drag visual (DD-SESSION-002). An app can turn it off (`ShowDragPreview`) or choose which control is snapshotted (`ResolveDragVisual`), but it can't show anything else. Common cases need other content:

- **A compact card** instead of a large row: a message's subject, a file's icon and name.
- **A summary of several payloads:** "3 workers, 4,200 salary" rather than a snapshot of the one row pressed.
- **A drag that has no visual worth snapshotting:** a payload dragged from a handle, a toolbar button or a canvas.

Prompted by the manual check of the Drop onto items sample page (2026-11-28).

## What

**Content previews.** `DragPreviewAdorner` gains a factory that wraps any control, `DragPreviewAdorner.ForContent(Control content, Point grabOffset, int payloadCount = 1)`. A content preview behaves like a snapshot preview in everything but its look: it follows the pointer with `grabOffset` under it, gets `:nodrop`, `:copy`, `:remove` and `:multiple`, shows the count badge, and has the same defaults (opacity, shadow, z-index, not hit-testable). It paints no backdrop and copies no corner radius, since the content brings its own. It lives in the source window's adorner layer, so it inherits the window's theme and resources, and styles can react to the preview's state (`DragPreviewAdorner:nodrop Border.card`).

**A code hook.** `DragOperationBase` gains `protected virtual DragPreviewAdorner? CreateDragPreview(DragInfo dragInfo, Control? dragVisual, Point grabOffset)`. The session shows what it returns, or no preview for null. It runs only when `ShowDragPreview` is true, and before `:dragging` is applied, so a snapshot taken in an override still shows the visual's normal look. By default it builds the template preview below when `DragPreviewTemplate` is set, and otherwise today's snapshot of the drag visual.

**A XAML template.** `DragOperationBase` gains the styled `DragPreviewTemplate` (`IDataTemplate?`, default null). When set, the default `CreateDragPreview` builds the template's content for the drag's first payload (`DragInfo.Payload`, also its `DataContext`) and wraps it as a content preview. An app can reuse an item template or write a compact one:

```xml
<dd:CollectionDragOperation SourceCollection="{Binding Inbox}">
    <dd:CollectionDragOperation.DragPreviewTemplate>
        <DataTemplate x:DataType="vm:MessageViewModel">
            <Border Classes="card" Padding="8">
                <TextBlock Text="{Binding Subject}" />
            </Border>
        </DataTemplate>
    </dd:CollectionDragOperation.DragPreviewTemplate>
</dd:CollectionDragOperation>
```

**Where it is placed.** A code-built preview uses the grab offset its builder gives. A template preview is placed from its laid-out size: the pointer sits at the same relative point of it as the press did in the drag visual: a press 30% across the row is 30% across the card. Without a drag visual, the pointer is at the content's center. Without a drag visual, previews go in the attached control's adorner layer.

**Sample.**
- **XAML template:** the Drop onto items page's inbox drags a compact message card (sender and subject), so a large multi-selection shows one card with its count badge.
- **Code hook:** the ListBox page's worker list builds a summary card in a `WorkerDragOperation : CollectionDragOperation` override: the first worker's name, "and N more", and the total salary of every dragged worker.

**Related:** custom-surfaces plans a preview that is a region of the drag visual and a target's placement preview. Coming after this proposal, the region is a `CreateDragPreview` override, and the placement preview draws whatever preview the hook built.

**What does not change:** with no template and no override, the preview is the snapshot it is today; `ShowDragPreview="False"` still shows none; `ResolveDragVisual` still decides which control gets `:dragging`.

## Decisions

- **The hook returns a `DragPreviewAdorner`, not any control.** Reason: the adorner owns placement, the effect pseudo-classes and the badge, so a custom preview keeps them without reimplementing them. Code builds content and wraps it with `ForContent`. Rejected: returning a bare `Control` (the session would have to wrap it anyway, and an app couldn't subclass the adorner).
- **The template's data is the first payload.** Reason: it lets an app reuse the item templates it already has, with compiled bindings typed to the item. A preview that needs every payload or the drag info overrides `CreateDragPreview`. Rejected: the `DragInfo` as data (every binding goes through `Payload.`, and item templates can't be reused).
- **Content previews paint no backdrop.** Reason: the backdrop (DD-SESSION-005) stands in for what a snapshot misses behind a transparent visual; content built for the preview paints its own background.
- **A template preview keeps the relative grab point.** Reason: a template close to the visual's size then feels like the snapshot, and a smaller card still sits under the pointer where the press was. Rejected: always centering (a row pressed near its left edge would jump), and the absolute press offset (it can fall outside a smaller card).
- **The template lives on the drag side.** Reason: the preview belongs to the source's session and window, and the source knows the payload type. Rejected: a target-side preview (targets don't own the preview, and it would change as the drag crosses targets).

## Spec changes

**DD-SESSION**
- Changed **DD-SESSION-002**: "When `ShowDragPreview` is true, the session shall add the preview `CreateDragPreview` returns, when it isn't null, to the adorner layer of the drag visual, or of the attached control when there is no drag visual."
- Added: "By default, `CreateDragPreview` shall build a template preview when `DragPreviewTemplate` is set, and otherwise a snapshot of the drag visual when it has a size of at least 1×1 DIP."
- Changed **DD-SESSION-003**: `CreateDragPreview` runs before `:dragging` is applied, so snapshots show the visual's normal look.
- Added: a content preview shows its content as the adorner's child, with no backdrop or copied corner radius, and with the placement, pseudo-classes, badge and defaults of DD-SESSION-006, 008, 014, 016 and 017.
- Added: a template preview builds `DragPreviewTemplate` for `DragInfo.Payload`, with it as the content's `DataContext`, and places the pointer at the press's relative point in the drag visual, or at the content's center without one.
- Added: "When `ShowDragPreview` is false, the drag source shall not call `CreateDragPreview`."
- Added (inherited): "When `DragPreviewTemplate` is not set, it shall be null."
- Changed **DD-SESSION-015**: disposing a content preview releases nothing of the content's; only a snapshot has a bitmap to release.

**DD-DRAG**: the drag source passes the preview from `CreateDragPreview` to the session (the data flow paragraph in ARCHITECTURE and CLAUDE.md).

ARCHITECTURE §5 and CLAUDE.md: the two sample previews, and `CreateDragPreview` / `DragPreviewTemplate` in the drag source description.

## Tasks

Each task first writes the listed tests and confirms they fail, then changes the code, updates the spec and cites the tests.

1. ~~**Content previews.**~~ Done: DD-SESSION-019, 020, and the decisions "Content previews paint no backdrop" and "Disposing a content preview releases its content". The third test became `DisposingAContentPreviewReleasesItsContentForReuse`: disposing removes the content from the preview (without disposing it), since a control still parented to the last preview can't show in the next.
2. ~~**The code hook.**~~ Done: DD-SESSION-002, 003, 021, 022, the decision "The preview hook returns a `DragPreviewAdorner`", and two edge cases (a preview with no adorner layer is disposed unshown; one adorner instance returned for every drag is disposed after the first). The session now places the preview it is given instead of snapshotting, and disposes one it can't place. `WithoutShowDragPreviewCreateDragPreviewIsNotCalled` passed before the change, as a guard.
3. ~~**The XAML template.**~~ Done: DD-SESSION-021 changed, 023, 024, 025, 015 reworded, the decisions on the first payload, the relative grab point, placement from the laid-out size and the drag side, and edge cases (only the first payload, a template that builds nothing leaves the snapshot, window styles reach the content). Added `WithoutADragVisualATemplatePreviewIsCentered`. Rather than measuring the detached content first, the preview repositions in the layout pass that first sizes it, so the window's styles count toward its size. `DragPreviewTemplateDefaultsToNull` passed once the property existed, as a guard.
4. ~~**Sample previews:**~~ Done: both message lists on the Drop onto items page share a `MessagePreview` template (sender and subject), and the ListBox page's `WorkerDragOperation` builds the summary card. `SampleTheme` gains `Border.preview-card`, whose border turns red under `:nodrop`, and drops the preview's `:nodrop` opacity to 0.35, since 0.55 was no longer dimmer than the new 0.6 default.
5. ~~**Manual check on the Win32 sample.**~~ Done 2026-11-28, recorded as DD-SESSION-026. Drag one and several inbox messages and workers: the card and the summary follow the pointer at the right point, show the badge, dim over targets that reject them (`:nodrop`), and leave the adorners under them visible.
6. **Close.** Specs cite every test, this proposal is deleted.

## Open questions

None. Settled 2026-11-28: a template preview keeps the press's relative point, or is centered without a drag visual; a styled `DragPreviewAnchor` is left for later, since adding it wouldn't break this default.
