# Operations declared in styles

## Why

Every control that drags or drops declares its own operation instances, inline:

```xml
<ListBox ItemsSource="{Binding Backlog}">
    <dd:DragDrop.DragOperation>
        <dd:CollectionDragOperation InteractionIds="task" SourceCollection="{Binding Backlog}" />
    </dd:DragDrop.DragOperation>
    <dd:DragDrop.DropOperation>
        <dd:CollectionDropOperation InteractionIds="task" TargetCollection="{Binding Backlog}" />
    </dd:DragDrop.DropOperation>
</ListBox>
```

An app where every task list reorders and exchanges tasks repeats those eight lines per list, and a custom control can't ship drag and drop in its `ControlTheme`. Setting an operation from a style doesn't work: the setter's one instance is shared by every styled control, and the second control's `Attach` throws (DD-WIRING-006; Edge cases, "Defining an operation inside a `Style` setter shares one instance"). DD-WIRING records this as a non-goal for now and keeps a template or factory property as a candidate ("Operations are not shareable through styles").

### Value

- **Behavior declared once.** `<Style Selector="ListBox.tasks">` gives every task list the same operations, so a change to the interaction ids or the drop mode is made in one place, and a list can't be left behind.
- **Reusable controls with drag and drop built in.** A `ControlTheme` for a "reorderable list" or a "kanban column" can include its operations, so a control library ships the behavior with the control and consumers write no drag-and-drop XAML at all.
- **Theme variants.** Styles can vary operations by class or pseudo-class (a read-only mode that only drags out, say) with ordinary selectors.
- **Same XAML-first model.** It removes boilerplate without moving any of it into code or view models (ARCHITECTURE §1).

## What

The change has two halves, and the first is a probe, because Avalonia may already do part of the work.

**1. One instance per styled control.** Avalonia's `Setter` builds a new value for each target when its value is a `<Template>` and the property doesn't take templates. That's how styles share a `ContextFlyout` safely. If that holds for attached properties on Avalonia 12.2, this already gives each control its own operation:

```xml
<Style Selector="ListBox.tasks">
    <Setter Property="dd:DragDrop.DragOperation">
        <Template>
            <dd:CollectionDragOperation InteractionIds="task" SourceCollection="{Binding Items}" />
        </Template>
    </Setter>
</Style>
```

The probe confirms it (or finds it doesn't hold), along with how styles that stop applying detach their operation, so DD-WIRING's `Attach` / `Detach` contract (DD-WIRING-001 to 003) still holds as styles come and go. If `<Template>` doesn't work, the fallback is the backlog's idea: a `DragDrop.DragOperationTemplate` / `DropOperationTemplate` attached property the library builds per control.

**2. Bindings that resolve against the styled control.** Inside a template there is no parent control in the XAML for Avalonia to anchor an operation's bindings to (ARCHITECTURE §4, "Bindings on operations use the host control's DataContext"), so `{Binding Items}` in a templated operation may resolve against nothing. The library's part is to make such bindings resolve against the control the operation is attached to, for example by exposing the attached control's `DataContext` to the operation's bindings once `Attach` runs. The probe settles which mechanism works with compiled bindings.

**Sample:** a small board on the Layouts page: three columns generated from column view models, each a `ListBox` with `Classes="column"` whose operations come from one style binding `{Binding Cards}`. Cards reorder within a column and move between columns.

**What does not change:** inline declaration stays the primary, documented form; one instance per control stays the rule (DD-WIRING, "One operation instance per control"). Only how a style produces that instance changes.

## Decisions

- **Probe before designing API.** Reason: if Avalonia's per-target `<Template>` instantiation works for these attached properties, the feature needs no new public API, only binding support, tests and documentation. Designing a template property first would add API that might duplicate it.
- **Bindings resolve against the attached control.** Reason: that's what an inline operation's bindings already see (its nearest parent control is the attached control), so a styled operation behaves like an inline one. Rejected: requiring `$parent` or `RelativeSource` paths in styled operations (works differently from inline XAML, and isn't possible on non-`ILogical` targets).

## Spec changes

**DD-WIRING** (wiring.md):

- Added: "When a style sets `DragDrop.DragOperation` or `DragDrop.DropOperation` from a template, each styled control shall get its own operation, attached when the style applies and detached when it stops applying."
- Added: "Bindings on an operation created from a style shall resolve against the attached control's `DataContext`, as an inline operation's do."
- Changed: the Edge case about sharing an instance through a style keeps the plain-setter case and points to templates; the decision "Operations are not shareable through styles" is replaced, and the Non-goal "Attaching operations from styles or control themes" is struck.
- If the fallback is needed, the template attached properties are specified instead.

ARCHITECTURE §4, "Bindings on operations use the host control's DataContext": extended to styled operations.

## Tasks

1. Probe on Avalonia 12.2, in headless tests: per-control instances from a `<Template>` setter on the attached properties; attach and detach as a style's selector starts and stops matching; how compiled and reflection bindings on the templated operation resolve. Record the findings here and settle the open questions.
2. Implement binding resolution against the attached control (and the template attached properties if the probe calls for them).
   Tests (`WiringTests`): `AStyleGivesEachControlItsOwnOperation`, `AStyledOperationDetachesWhenItsStyleStopsApplying`, `BindingsOnAStyledOperationUseTheAttachedControlsDataContext`, `ADataContextChangeReachesAStyledOperationsBindings`, `APlainSetterStillThrowsOnTheSecondControl`.
3. Sample: the board on the Layouts page.
4. Manual check on Win32: cards reorder within a column, move and Ctrl-copy between columns, and each column keeps its own insertion line and auto-scroll.
5. Update DD-WIRING, ARCHITECTURE §4, `CLAUDE.md` (Wiring) and `docs/PACKAGE.md` (a short "Declaring operations in a style" section).

## Open questions

Settled by task 1, before any API is designed:

- Does Avalonia 12.2 build a `<Template>` setter value per target for these attached properties, and does it clear the value (so `Detach` runs) when the style stops applying?
- Which mechanism makes compiled bindings on a templated, non-`StyledElement` operation resolve against the attached control?
- Lists that share a `DataContext` but show different collections (the Simple list page's Inbox and Archive) can't share a style that binds `{Binding Inbox}`. Should a styled operation also be able to bind to the attached control itself, such as its `ItemsSource`? Recommended: decide after the probe; the board covers the common case, where each list has its own `DataContext`.
