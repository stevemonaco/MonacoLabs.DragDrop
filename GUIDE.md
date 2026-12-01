# MonacoLabs.DragDrop guide

The complete manual for MonacoLabs.DragDrop 0.7.0-preview1, MVVM-friendly drag and drop for Avalonia 12.2: every
operation, its API and the behavior worth knowing, in one file so it can be read top to bottom, searched, or handed to
an AI assistant whole. The [README](README.md) is the short version; each feature's full behavior and design decisions
are in the [feature specs](docs/specs/dragdrop/index.md).

## Contents

- [Quick start](#quick-start) · [Concepts](#concepts)
- [Feature tour](#feature-tour): [Single values](#single-values) · [Lists](#lists) · [Trees](#trees) ·
  [Surfaces that draw their own content](#surfaces-that-draw-their-own-content) ·
  [Handling drops in the view model](#handling-drops-in-the-view-model) · [Effects and copies](#effects-and-copies) ·
  [Validation](#validation) · [Starting a drag](#starting-a-drag) · [Other applications](#other-applications) ·
  [Drag preview](#drag-preview) · [Feedback and styling](#feedback-and-styling) ·
  [Drops outside a target](#drops-outside-a-target) · [Extending the operations](#extending-the-operations) ·
  [Errors and diagnostics](#errors-and-diagnostics)
- [Platforms and status](#platforms-and-status) · [Running the sample and the tests](#running-the-sample-and-the-tests)

## Quick start

### Install

```
dotnet add package MonacoLabs.DragDrop
```

Requires .NET 10 and Avalonia 12.2 or later. Most types live in the `MonacoLabs.DragDrop` namespace, which XAML reaches
through `xmlns:dd="https://github.com/stevemonaco/MonacoLabs.DragDrop"` (`xmlns:dd="using:MonacoLabs.DragDrop"` works
too). The base classes `DragOperationBase` and `DropOperationBase` and the interfaces `IDragOperation` and
`IDropOperation` are in `MonacoLabs.DragDrop.Abstractions`, which the XML namespace doesn't map; you only name them in
C#, when you subclass them.

C# that imports both `Avalonia.Input` and `MonacoLabs.DragDrop` sees two `DragDrop` types. Use an alias when you call
the attached property accessors from code: `using DragDrop = MonacoLabs.DragDrop.DragDrop;`.

### Reorder a list and move between lists

```csharp
using System.Collections.ObjectModel;

namespace MyApp.ViewModels;

public class MailViewModel
{
    public ObservableCollection<string> Inbox { get; } = ["Invoice", "Lunch?", "Release notes"];
    public ObservableCollection<string> Archive { get; } = [];
}
```

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:dd="https://github.com/stevemonaco/MonacoLabs.DragDrop"
             xmlns:vm="using:MyApp.ViewModels"
             x:Class="MyApp.Views.MailView"
             x:DataType="vm:MailViewModel">
    <Grid ColumnDefinitions="*,*" ColumnSpacing="12">
        <ListBox ItemsSource="{Binding Inbox}" SelectionMode="Multiple">
            <dd:DragDrop.DragOperation>
                <dd:CollectionDragOperation AllowedEffects="Move,Copy" Formats="app:mail"
                                            SourceCollection="{Binding Inbox}" />
            </dd:DragDrop.DragOperation>
            <dd:DragDrop.DropOperation>
                <dd:CollectionDropOperation AcceptedFormats="app:mail" TargetCollection="{Binding Inbox}" />
            </dd:DragDrop.DropOperation>
        </ListBox>

        <ListBox Grid.Column="1" ItemsSource="{Binding Archive}" SelectionMode="Multiple">
            <dd:DragDrop.DragOperation>
                <dd:CollectionDragOperation AllowedEffects="Move,Copy" Formats="app:mail"
                                            SourceCollection="{Binding Archive}" />
            </dd:DragDrop.DragOperation>
            <dd:DragDrop.DropOperation>
                <dd:CollectionDropOperation AcceptedFormats="app:mail" TargetCollection="{Binding Archive}" />
            </dd:DragDrop.DropOperation>
        </ListBox>
    </Grid>
</UserControl>
```

Each list reorders its own items and takes the other's, because both offer and accept `app:mail`. An insertion line shows
where the items land, a translucent snapshot of the pressed row follows the pointer, and a list scrolls when the pointer
nears its edge. Ctrl-click selects several rows, and dragging any selected row moves them all, in list order. Holding
Ctrl while dropping (Option on macOS) copies instead of moving, because `AllowedEffects` includes `Copy`.

`SourceCollection` is where the drag side removes a moved item from; `TargetCollection` is where the drop side inserts
it. A reorder within one `ObservableCollection<T>` uses its `Move` method, so the list sees moves, not an insert and a
removal.

The sample uses compiled bindings (`AvaloniaUseCompiledBindingsByDefault`), so every view declares `x:DataType`; the
examples here do the same.

### A single-value slot

```csharp
using CommunityToolkit.Mvvm.ComponentModel;

public partial class GuestOrderViewModel : ObservableObject
{
    [ObservableProperty]
    public partial MealViewModel? Meal { get; set; }
}
```

```xml
<Border Background="Transparent" MinHeight="48">
    <dd:DragDrop.DragOperation>
        <dd:ItemDragOperation Formats="app:meal" Payload="{Binding Meal}" SwapOnDrop="True" />
    </dd:DragDrop.DragOperation>
    <dd:DragDrop.DropOperation>
        <dd:ItemDropOperation AcceptedFormats="app:meal" PayloadTarget="{Binding Meal}" />
    </dd:DragDrop.DropOperation>
    <ContentControl Content="{Binding Meal}" />
</Border>
```

Put this in the item template of a list of guests and meals move between them. `Payload` and `PayloadTarget` both bind
TwoWay by default: the drop writes `PayloadTarget`, and a Move clears the source's `Payload`, or with `SwapOnDrop` puts
the target's previous meal in its place. A drop target is found by hit testing, so give a `Border` or `Panel` a
`Background` (`Transparent` is enough).

### Handling the drop in the view model

Leave `TargetCollection` unset and bind `PayloadCommand`, and the view model does the insert:

```xml
<dd:CollectionDropOperation AcceptedFormats="app:mail" PayloadCommand="{Binding ReceiveCommand}" />
```

```csharp
[RelayCommand]
private void Receive(DropEventArgs args)
{
    var index = args.Location?.Index ?? Inbox.Count;
    foreach (var subject in args.Items.OfType<string>())
        Inbox.Insert(index++, subject);
}
```

The library still removes the originals from the source on a Move after the command ran. `Location` is the insertion
point in the list's `ItemsSource`. A [parameter converter](#parameter-converters) can hand the command the view model's
own types instead of `DropEventArgs`.

## Concepts

### Operations attach to controls

A *drag operation* makes a control a drag source and a *drop operation* makes it a drop target. They are set through the
attached properties `dd:DragDrop.DragOperation` and `dd:DragDrop.DropOperation`, usually as property elements as above.
A control can hold one of each. Setting a property attaches the new operation to the control after detaching the old
one, and clearing it detaches; both properties default to `BindingMode.OneTime`.

An operation instance attaches to one control at a time, because it keeps per-control state (the tracked press, the
hovered container, its adorners). Attaching an attached operation throws `InvalidOperationException` naming the
operation and the control it's on. In practice:

- Declare operations per control. Inside an item template every item gets its own instance.
- Don't put an operation in a `Style` setter or a shared resource: the second styled control throws. Wrapping it in
  `<Template>` doesn't help either. A subclass with preset properties keeps repeated declarations short.
- A control removed from the tree keeps its operations attached; both are collected together.

### Bindings on operations

Operations are `AvaloniaObject`s, not controls, so they have no `DataContext`. A plain `{Binding Items}` still works:
Avalonia anchors a binding on a non-control object to the nearest parent control in the XAML and uses its
`DataContext`. Don't use `#root.DataContext...` paths: named-element bindings from an operation log "Value is null" until
the view's `DataContext` is set. Binding from a control *to* an operation is fine, for example to show a drop target's
[`ErrorMessage`](#validation).

### Formats

Formats decide which targets a drag is meant for. A drag operation offers its payloads in one or more `Formats`, and a
drop operation takes the drags that carry any one of its `AcceptedFormats`. Both are lists of strings, set from XAML as a
comma-separated list, and both default to the single format `app:default`, so operations you leave unconfigured all
accept each other.

```xml
<!-- One worker pool feeds three teams; each team accepts only its own format -->
<cdd:WorkerDragOperation Formats="app:mining,app:crafting,app:combat" SourceCollection="{Binding AvailableWorkers}" />
<cdd:WorkerDropOperation AcceptedFormats="app:mining" TargetCollection="{Binding MiningTeam}" />
```

Formats are case-sensitive. The `app:` prefix is only a convention; the two exact strings `platform:files` and
`platform:text` (`PlatformFormats.Files` and `PlatformFormats.Text`) are special and exchange data with
[other applications](#other-applications). Every other format stays inside the process. A target that accepts several
formats reads the payloads from the first of its accepted formats that the drag carries, in its own order.

Formats select targets, not payload types: two targets that both take `WorkerViewModel` are told apart by format, with no
type check.

### Payloads

A drag carries one or more payloads, resolved once when the pointer first passes the drag threshold:

- `ItemDragOperation` and custom `DragOperationBase` subclasses drag `Payload` when it is set or bound, even when its
  value is null (which starts no drag), and otherwise the attached control's `DataContext`. A menu card in an item
  template needs no `Payload`; an empty bound slot doesn't fall back to dragging the whole view model.
- `CollectionDragOperation` and `TreeDragOperation` drag the pressed item, or the whole selection when the pressed item
  is part of it ([Lists](#selections)). Their `Payload` is ignored for presses inside an item.
- `SlotDragOperation` drags what the pressed slot holds ([Slots](#slots)).

`DragInfo.Payloads` lists them in order and `DragInfo.Payload` is the first. A drop target accepts several payloads when
its styled `AcceptsMultiplePayloads` is true, the default everywhere except `ItemDropOperation`; a drag of several is
otherwise not meant for it at all (no adorner, effect None).

A target also ignores drags that started from its own control unless it allows self-drops: collection targets do (that's
how reordering works, except with `ItemOrder="Sorted"`), and so do slot targets; single-value targets and direct
`DropOperationBase` subclasses don't. A subclass changes this by overriding the protected `AllowsSelfDrop`.

### Who removes what

The drop side puts the payloads in place: it assigns `PayloadTarget`, inserts into a collection, replaces an item, puts
them in a slot, or leaves the work to `PayloadCommand`. It then calls the drag operation's `DropCompleted` with the
effect and a `DropInfo` saying what happened. **The drag side removes its original**, and only on an exact Move:

| Drag operation | On a Move |
|---|---|
| `ItemDragOperation` | Sets `Payload` to null, or to the target's replaced value with `SwapOnDrop`; leaves a `DataContext` payload alone |
| `CollectionDragOperation`, `TreeDragOperation` | Removes each original from its own collection, or swaps with `SwapOnDrop` |
| `SlotDragOperation` | Calls your `RemoveFrom(slot, payloads, replacement)` |
| `DragOperationBase` subclass | Nothing, unless you override `DropCompleted` |

A command-only target still reports back after its command ran, so a Move onto a trash can removes the items from their
list. A drop that neither transfers nor runs a command reports None and removes nothing; the library rejects such drags
while they hover, so the user sees the no-drop cursor rather than a drop that silently does nothing.

### Effects

Each drop target picks one effect on every DragEnter, DragOver and Drop from what the source allows (`AllowedEffects`,
Move by default) and the modifier keys: Ctrl (Option on macOS) copies, Shift moves, both link, and with no modifier Move
wins over Copy over Link. Drops from other applications are always Copy or Link. Details in
[Effects and copies](#effects-and-copies).

### Operations at a glance

| Drag side | Drop side | For |
|---|---|---|
| `ItemDragOperation` | `ItemDropOperation` | One value: a slot, a field, a card |
| `CollectionDragOperation` | `CollectionDropOperation` | Flat item controls: `ListBox`, `ItemsControl` |
| `TreeDragOperation` | `TreeDropOperation` | `TreeView` |
| `SlotDragOperation` (abstract) | `SlotDropOperation` (abstract) | Controls that draw their own cells |
| `DragOperationBase` (abstract) | `DropOperationBase` (abstract) | Custom sources; command-only targets |

Every drag side works with every drop side: a list item can be dropped on a single-value slot, a tree node on a flat
list, a slot's tile on a list, and so on. The drag side's removal doesn't depend on what kind of target took the drop.

## Feature tour

### Single values

`ItemDragOperation` and `ItemDropOperation` move one value between places. Sample: the **Single item** page (meals and
drinks into guest orders) and the loadout's Equipped slot on **Drop onto**.

```xml
<!-- A menu card: drags its DataContext, and only copies -->
<Border Classes="chip">
    <dd:DragDrop.DragOperation>
        <dd:ItemDragOperation AllowedEffects="Copy" Formats="meal" />
    </dd:DragDrop.DragOperation>
    <ContentControl Content="{Binding}" />
</Border>

<!-- An order slot: both a source and a target for the same property -->
<Border Classes="slot">
    <dd:DragDrop.DragOperation>
        <dd:ItemDragOperation AllowedEffects="Move,Copy" CanDrag="{Binding !IsLocked}" Formats="meal"
                              Payload="{Binding Meal}" RemoveOnDropOutside="True" RequiresDragHandle="True"
                              SwapOnDrop="True" />
    </dd:DragDrop.DragOperation>
    <dd:DragDrop.DropOperation>
        <cdd:MenuItemDropOperation AcceptedFormats="meal" PayloadTarget="{Binding Meal}" />
    </dd:DragDrop.DropOperation>
    <!-- ... a grip with dd:DragDrop.IsDragHandle="True" and the meal's content ... -->
</Border>
```

**Drop side.** The drop sets `PayloadTarget` to the payload (or its [copy](#effects-and-copies) on a Copy drop) on any
accepted effect, Move, Copy or Link, and reports a replace (`DropInfo.IsReplace`) with the previous value in
`DropInfo.ReplacedPayload`. `PayloadTarget` binds TwoWay by default, so the view model property updates. A slot refuses
drags from its own control, since dropping a value on itself would assign and then clear it. It refuses drags of several
payloads unless `AcceptsMultiplePayloads` is set, in which case it takes the first. `PayloadCommand` runs after the
assignment if you bind one.

**Drag side.** `Payload` binds TwoWay by default. After a Move, the drag operation writes `Payload` with
`SetCurrentValue`, so the binding stays and pushes the change to the view model:

| | Move | Copy, Link |
|---|---|---|
| `Payload` set or bound | null, or `ReplacedPayload` with `SwapOnDrop` | unchanged |
| `Payload` unset (the `DataContext` was dragged) | unchanged | unchanged |

`SwapOnDrop` (default false) is opt-in because a swap moves a value the user didn't drag, and it doesn't validate that
value against the source: a meal slot can receive a drink by swap if the target took drinks. A list item swapped onto a
slot works too: the list takes the slot's previous value into the dragged item's place
([Drops onto items](#drops-onto-items)).

### Lists

`CollectionDragOperation` and `CollectionDropOperation` move items between and within flat item controls: `ListBox` and
any other `ItemsControl`. Samples: **Simple list**, **ListBox** (with validation), **Filtered**, **Layouts**,
**Drop onto** and **Large list**.

**Drag side.**

- Only presses inside an item container start a drag. On a control that isn't an `ItemsControl`, the payload resolves
  like any drag source's (`Payload`, else `DataContext`).
- The payloads are the pressed container's item, or the selection ([Selections](#selections)). `CollectionDragInfo.Items`
  holds one `CollectionDragItem` per payload, in the same order: the item, its collection, its index in that collection
  and its container when realized. `CollectionDragInfo.PressedContainer` is the pressed container.
- `SourceCollection` is the collection the items are removed from on a Move. Without it nothing is removed.
- It handles pointer events with `Routing="Tunnel"`, because `ListBoxItem` handles presses for selection, and leaves
  `HandledEventsToo` false, so an ancestor that marks a tunneling press handled (a pan-and-zoom canvas, a gesture host)
  keeps the gesture. Set `HandledEventsToo="True"` to drag anyway.
- While the drag runs, every container showing a dragged item has `:dragging`, following virtualization as rows recycle,
  until the drop begins.

**Drop side.**

- The drop location (`DropLocation`, a `CollectionDropLocation` with `Collection`, `Index`, `Parent`, `ParentContainer`
  and `Item`) is computed from the hovered container: before it in the first half along the flow, after it in the
  second. An index of null means append.
- The location's collection is `TargetCollection`, or the control's `ItemsSource` when that is an `IList`, so a
  command-only target still gets an insertion index.
- With `TargetCollection` set (`TransfersPayload` is true), an accepted drop inserts every payload consecutively, in
  order, at the location, then reports a `CollectionDropInfo` (`TargetCollection`, `TargetIndex` where the first payload
  landed, `TargetCount`, `TargetContainer`, `TargetParent`).
- **`PayloadCommand` runs after every accepted drop, whether or not the target inserted.** A command bound next to a
  `TargetCollection` must not insert again; check `IsPlatformDrop` if it only handles drops from other applications.
- Without `TargetCollection`, the drop is valid only where `PayloadCommand` can execute with the location.
- A target attached to a `ListBox` (any `SelectingItemsControl`) holds `AutoScrollToSelectedItem` off for the length of
  the drop, working around an Avalonia 12.2 bug that leaves a stale row after inserting before the selected item. A
  command that inserts after an `await` isn't covered.

#### Selections

With `SelectionMode="Multiple"`, dragging a selected item of a `ListBox` that has several selected drags every selected
item, in list order, including selected items scrolled out of view. Dragging an unselected item drags only it.
`DraggedItems="PressedItem"` always drags only the pressed item; the default is `SelectedItems`. Only `ListBox` exposes
its selection, so other selecting controls drag the pressed item.

A press on an unselected item stays unhandled, so the item selects itself in the same gesture and drags alone; a
Ctrl-press adds it to the selection, which then drags as a whole. A press on a selected item is handled, so an existing
multiple selection survives it.

After a Move within the `ListBox` the drag started from, the dragged items that were selected are selected again where
they landed (Avalonia deselects removed and moved items). A drop into another control changes no selection: what the
target should select is your decision, from `PayloadCommand`.

#### Reordering

A drop back into the list the items came from inserts them at the location and then removes the originals, shifting
their indexes past the insert. When the drop is a Move, every payload's recorded index still holds it, and the collection
type has a public `Move(int, int)` method (`ObservableCollection<T>`, `AvaloniaList<T>`, DynamicData's collections), the
target moves them with it instead, so observers see moves. The drop info then has `MovedWithinCollection` true and the
drag side removes nothing. Dropping an item before or after itself changes nothing.

Removal picks each original by its recorded index, checking that the index still holds an equal item, and otherwise
falls back to the first equal item outside the range the drop inserted. Equality is `Equals`, so value payloads such as
`Guid`s and strings work, and repeated equal values are told apart by index. Equal items must hash equally. While the
drag runs, recorded indexes follow `INotifyCollectionChanged` notifications, so a live feed inserting rows during a drag
still removes the dragged rows.

#### Filtered and sorted lists

When a list shows a filtered or sorted view of a collection, bind `ItemsSource` to the view and `SourceCollection` /
`TargetCollection` to the collection itself:

```xml
<ListBox ItemsSource="{Binding ShownBacklog}" SelectionMode="Multiple">
    <dd:DragDrop.DragOperation>
        <dd:CollectionDragOperation AllowedEffects="Move,Copy" Formats="app:task" SourceCollection="{Binding Backlog}" />
    </dd:DragDrop.DragOperation>
    <dd:DragDrop.DropOperation>
        <cdd:TaskDropOperation AcceptedFormats="app:task" ItemOrder="{Binding BacklogOrder}"
                               TargetCollection="{Binding Backlog}" />
    </dd:DragDrop.DropOperation>
</ListBox>
```

When `ItemsSource` isn't the operation's collection, each display index is mapped into the collection through the item
shown there: a drop before a shown item lands before that item in the collection, and a drop after the last shown item
lands just after it. Recorded indexes, location indexes and `TargetIndex` are always in their own collection, never in
the view. This works with any derived collection that holds the same instances. A view that projects to other instances
maps every index to null: drops append, and removal goes by equality. Override `ResolveTargetIndex` (drop side, one
index) or `ResolveSourceIndexes` (drag side, a batch per collection) when the view knows its source indexes.

A list that sorts itself has no insertion order to show. Set `ItemOrder="Sorted"` and the target shows only its
highlight, no insertion line and no container pseudo-classes, appends, and refuses drags from its own control (a self-drop
would just re-sort). The default is `Positional`. Sample: **Filtered**, with "Sort by priority" switching `ItemOrder`.

#### Layouts and right to left

The drop side lays items out along an `ItemFlow` inferred from the items panel:

| Items panel | Flow |
|---|---|
| `StackPanel`, `VirtualizingStackPanel` | `Vertical` or `Horizontal`, by `Orientation` |
| `WrapPanel` | `HorizontalWrap` or `VerticalWrap`, by `Orientation` |
| `UniformGrid` | `HorizontalWrap` |
| Any other panel | `Vertical` |

Set `ItemFlow` on the drop operation for a custom panel (`Auto` is the default). The flow decides where an item splits
into before and after (top and bottom halves, or left and right), which way the insertion line runs, and which physical
pseudo-classes the container gets. The pointer in the gap between items resolves to the nearest container, its own line
first, so spaced thumbnail grids insert where people aim; past the last item, the drop appends. `Grid` and `Canvas`
aren't flows: use [slots or placement](#surfaces-that-draw-their-own-content) for items placed by cell or coordinate.

Right-to-left lists mirror: in a horizontal flow the first half of an item is its right half, and the insertion line is
drawn on the mirrored side. Sample: **Layouts** (a filmstrip, a photo grid and a home screen, with a right-to-left
toggle).

#### Drops onto items

`DropMode` says how a hovered item splits. `OntoAction` says what a drop onto it does.

| `DropMode` | Over an item |
|---|---|
| `Insert` (default) | Before in the first half, after in the second |
| `InsertOrOnto` | Before in the first quarter, after in the last, onto in between |
| `Onto` | Onto anywhere |

The gaps between items still insert, so only the item under the pointer takes a drop onto it. For an onto drop,
`HoveredOffset` is `DropTargetOffset.OnTarget`, `DropLocation.Item` is the hovered item and `DropLocation.Index` its
index. Dragging an item onto itself is rejected silently. While a valid onto drop hovers, the target-wide highlight hides
and only the item's outline shows; a rejected one keeps the highlight in its error state, with the message.

| `OntoAction` | An onto drop |
|---|---|
| `Command` (default) | Inserts nothing; valid only where `PayloadCommand` can execute. A Move still removes the originals. |
| `Replace` | Replaces the item with the single payload (`collection[index] = payload`); several payloads are refused over items |

A replace reports `IsReplace` and `ReplacedPayload`, so removal shifts nothing and never removes the replacement. A Copy
replace keeps the original and discards the replaced item.

Filing mail into folders (`Onto` with `Command`), from the **Drop onto** page:

```xml
<ListBox x:Name="folders" ItemsSource="{Binding Folders}">
    <dd:DragDrop.DropOperation>
        <cdd:FolderDropOperation AcceptedFormats="app:message" DropMode="Onto" PayloadCommand="{Binding FileCommand}" />
    </dd:DragDrop.DropOperation>
</ListBox>
```

```csharp
[RelayCommand(CanExecute = nameof(CanFile))]
private static void File(DropEventArgs args)
{
    var folder = (FolderViewModel)args.Location!.Item!;
    foreach (var message in args.Items.OfType<MessageViewModel>())
        folder.Messages.Add(message);
}

private static bool CanFile(DropEventArgs? args) => args?.Location?.Item is FolderViewModel;
```

The folders list has no `TargetCollection`, so its gaps insert nothing and are refused by the command's `CanExecute`.
Its operation explains the folders that refuse:

```csharp
public class FolderDropOperation : CollectionDropOperation
{
    protected override bool CanDrop(DragEventArgs e)
    {
        if (DropLocation?.Item is not FolderViewModel folder || !TryGetPayloads<MessageViewModel>(e, out var messages))
            return true;

        if (folder.IsSent)
            return Reject("Sent only holds messages you wrote");

        if (messages.All(folder.Messages.Contains))
            return Reject($"Already in {folder.Name}");

        return true;
    }
}
```

A ranking whose ranks are replaced, and whose items swap (`InsertOrOnto` with `Replace`, plus `SwapOnDrop`):

```xml
<ListBox x:Name="ranking" ItemsSource="{Binding TopFive}">
    <dd:DragDrop.DragOperation>
        <dd:CollectionDragOperation Formats="app:fruit" SourceCollection="{Binding TopFive}" SwapOnDrop="True" />
    </dd:DragDrop.DragOperation>
    <dd:DragDrop.DropOperation>
        <cdd:RankingDropOperation AcceptedFormats="app:fruit" DropMode="InsertOrOnto" OntoAction="Replace"
                                  TargetCollection="{Binding TopFive}" />
    </dd:DragDrop.DropOperation>
</ListBox>
```

`CollectionDragOperation.SwapOnDrop` (default false): when a Move of one item completes on any target that reports
`DropInfo.IsReplace` (a list replace, a single value, a slot), the replaced item goes into the original's place instead
of the original being removed. Within one list the two items exchange places; between two places they trade. When the
replaced value is null (an empty slot) and the source list can shrink, the original is just removed, so a list never
gains a null row. The swapped item isn't validated against the source.

#### Fixed-size and read-only lists

`IList.IsReadOnly` and `IList.IsFixedSize` change what a list can take:

| Collection | As a target | As a source of a Move |
|---|---|---|
| Resizable | Inserts and replaces | Originals removed |
| Fixed-size, nullable items (an array of references, a slot list) | Replaces only; no inserts | The original's slot set to null |
| Fixed-size of a non-nullable value type (`int[]`) | Replaces only | Not removed; a Warning is logged |
| Read-only | Nothing; only `PayloadCommand` | Not removed; a Warning is logged |

A target that can't take the drop is valid only where its `PayloadCommand` can execute, with no message. The built-in
targets also don't transfer a Move whose originals sit in a source that can't give them up (read-only, or fixed-size of a
value type), so the item never ends up in both places; a Copy still transfers, and a command still runs with
`Effect = Move` for an app that owns its collections (a DynamicData `SourceList` behind a read-only view).

An array raises no change notifications, so a bound list doesn't show replaces. For a fixed set of slots (a hotbar, seats,
equipment), use a fixed-size collection that notifies, like the sample's `SlotCollection<T>`:

```csharp
public sealed class SlotCollection<T>(IEnumerable<T?> slots) : Collection<T?>(new List<T?>(slots)), IList, INotifyCollectionChanged
    where T : class
{
    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    bool IList.IsFixedSize => true;

    protected override void SetItem(int index, T? item)
    {
        var replaced = this[index];
        base.SetItem(index, item);
        CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, item, replaced, index));
    }

    protected override void InsertItem(int index, T? item) => throw new NotSupportedException("The slots are fixed.");
    protected override void RemoveItem(int index) => throw new NotSupportedException("The slots are fixed.");
    protected override void ClearItems() => throw new NotSupportedException("The slots are fixed.");
}
```

Bound with `DropMode="Onto"`, `OntoAction="Replace"` and `SwapOnDrop="True"`, gear moves and swaps between the hotbar,
an inventory list and an equipped slot, and gear moved out of the hotbar leaves its slot empty (sample: **Drop onto**).

#### Large lists

The **Large list** sample runs lists of up to a million rows: a drag start maps a selection's indexes in one pass, a
hover maps each row once, and removal reads the collection once. One cost remains the collection's: by default
`RemoveOriginals` removes each moved original with `RemoveAt`, from the highest index down, which raises one notification
per item. Override it to remove a large drag in one batch:

```csharp
public class RowDragOperation : CollectionDragOperation
{
    protected override void RemoveOriginals(IList collection, IReadOnlyList<int> indexes)
    {
        if (collection is BulkObservableCollection<RowItemViewModel> rows && indexes.Count > 1000)
            rows.RemoveAt(indexes);   // your collection's batch removal, raising one Reset
        else
            base.RemoveOriginals(collection, indexes);
    }
}
```

It is called once per source collection (once per parent in a tree) with distinct indexes in ascending order, each still
holding its original. It isn't called for a reorder that used `Move`, for read-only or fixed-size collections, or when
nothing is removed. A Reset makes a `ListBox` rebuild: in Avalonia 12.2 it restores its selection with one `IndexOf` per
selected item, so the **Large list** sample gives the source list a fresh `SelectionModel` before raising it. Bulk inserts
and reorders have no batch hook.

#### Auto-scroll

While a drag meant for the target is within `AutoScrollMargin` (default 28 DIPs) of an edge of its scroll viewer (the
attached control if it is a `ScrollViewer`, or its first descendant `ScrollViewer`), the viewer scrolls towards that
edge every 16 ms, from 0 at the margin's inner edge up to 14 DIPs a tick at the edge. The margin is capped at a third of
the viewer's size, so small lists keep a middle zone that doesn't scroll. A margin of 0 or less turns it off.

### Trees

`TreeDragOperation` and `TreeDropOperation` move nodes within and between `TreeView`s, and between trees and flat lists.
They derive from the collection operations and keep their completion, adorners and auto-scroll. Samples: **Tree ↔ list**
and **Tree ↔ tree**.

```xml
<TreeView ItemsSource="{Binding Solutions}" SelectionMode="Multiple">
    <dd:DragDrop.DragOperation>
        <dd:TreeDragOperation Formats="app:node" />
    </dd:DragDrop.DragOperation>
    <dd:DragDrop.DropOperation>
        <cdd:NodeDropOperation AcceptedFormats="app:node" />
    </dd:DragDrop.DropOperation>
</TreeView>
```

Collections come from the tree, so neither side needs a collection property: each node's collection is its parent's
`ItemsSource` (it must be an `IList`), and `TargetCollection` is ignored. Bind your `TreeDataTemplate`s'
`ItemsSource` to `ObservableCollection<T>`s and moves, inserts and reorders work at every level.

**Drag side.** A press anywhere in a node's row drags that node; the drag visual and the `:dragging` pseudo-class use
its `PART_Header` (the row, not the row plus its children). Dragging a selected node of a multiple selection drags the
selected nodes that are shown (every ancestor expanded), top to bottom, leaving out nodes under a selected ancestor,
which move with it. Each is removed from its own parent's collection, with one `RemoveOriginals` call per parent, and a
move within the same `TreeView` reselects them.

**Drop side.** Zones are measured on the hovered node's header:

| Hovered node | Top | Middle | Bottom |
|---|---|---|---|
| Has an `IList` `ItemsSource` | Before (top quarter) | Inside, appended to its children | After (bottom quarter) |
| Has none | Before (top half) | | After (bottom half) |

"After" an expanded node with children inserts as its first child, because that spot is drawn directly above it.
Otherwise before and after insert among the node's siblings, with `DropLocation.Parent` the parent node, or null at the
root. Below every node, the drop appends to the roots; a tree whose `ItemsSource` isn't an `IList` rejects it. Trees use
their own zones whatever `DropMode` says, and a pointer between nodes hovers no node. Moves within a sibling collection
use `Move`, as in [Reordering](#reordering).

A drop into the subtree of any dragged node is always rejected, with `SelfDropMessage` ("A node can't be moved into
itself" by default) as the error. The check runs in `CanDropAtLocation`, before `CanDrop`, so a `CanDrop` override can't
allow it. Collapsed nodes with children expand when the pointer stays over their middle zone for `HoverExpandDelay`
(700 ms by default; `0` or less never expands); moving to another node or zone cancels it. Domain rules go in `CanDrop`,
reading `DropLocation.Parent`:

```csharp
public class NodeDropOperation : TreeDropOperation
{
    protected override bool CanDrop(DragEventArgs e)
    {
        if (!TryGetPayloads<NodeViewModel>(e, out var nodes) || DropLocation is null)
            return false;

        if (DropLocation.Parent is null)
            return nodes.All(x => x is ProjectNodeViewModel) || Reject("Only projects can be at the top level");

        var misfit = DropLocation.Parent is IParentNode parent ? nodes.FirstOrDefault(x => !parent.CanAddNode(x)) : nodes[0];
        return misfit is null || Reject($"{(DropLocation.Parent as NodeViewModel)?.Name} can't contain {misfit.Name}");
    }
}
```

Trees don't map filtered or sorted views; bind them to the collections themselves.

### Surfaces that draw their own content

Controls that render their content themselves, with no control per item, have nothing for a list's operations to hover.
Two mechanisms cover them: slots for discrete places (cells, seats, time slots) and placement for free positions.

#### Slots

A *slot* is any object you choose that names a place on the control, such as a cell coordinate. `SlotDragOperation` and
`SlotDropOperation` are abstract; a subclass maps points to slots and slots to rectangles, both relative to the attached
control:

| Member | Side | Purpose |
|---|---|---|
| `ResolveSlot(Point)` | both, abstract | The slot at a point, or null |
| `GetSlotBounds(object)` | both, abstract | The slot's rectangle: the preview's region and the drop outline |
| `ResolvePayloads(object)` | drag, abstract | What the slot holds, in order; empty starts no drag |
| `RemoveFrom(object, IReadOnlyList<object>, object?)` | drag | Empty the slot after a Move or a drop outside, leaving the replacement in it (null unless `SwapOnDrop`) |
| `CanDropAt(DragEventArgs, object, IReadOnlyList<object>)` | drop | Validate the hovered slot before `CanDrop`; `Reject` explains |
| `TransfersPayload` | drop | Override to true to transfer through `TransferTo`; false (command-only) by default |
| `TransferTo(object, IReadOnlyList<object>)` | drop | Put the values in the slot and return the value it replaced |

From the **Tilemap** page, where `TileMapView` is the sample's control that draws a `TileMap` and exposes `CellAt(Point)`
and `CellBounds(TileCell)`:

```csharp
public class TileDragOperation : SlotDragOperation
{
    private TileMapView View => (TileMapView)AttachedControl!;

    protected override object? ResolveSlot(Point point) => View.CellAt(point);

    protected override Rect GetSlotBounds(object slot) => View.CellBounds((TileCell)slot);

    protected override IReadOnlyList<object> ResolvePayloads(object slot) =>
        View.Map?[(TileCell)slot] is { } kind ? [kind] : [];

    protected override void RemoveFrom(object slot, IReadOnlyList<object> payloads, object? replacement)
    {
        if (View.Map is { } map)
            map[(TileCell)slot] = (TileKind?)replacement;
    }
}

public class TileDropOperation : SlotDropOperation
{
    private TileMapView View => (TileMapView)AttachedControl!;

    protected override bool TransfersPayload => true;

    protected override object? ResolveSlot(Point point) => View.CellAt(point);

    protected override Rect GetSlotBounds(object slot) => View.CellBounds((TileCell)slot);

    protected override bool CanDropAt(DragEventArgs e, object slot, IReadOnlyList<object> payloads)
    {
        if (payloads is [TileKind kind] && kind.IsBuilding() && View.Map?[(TileCell)slot] == TileKind.Water)
            return Reject("Buildings can't go on water");

        return true;
    }

    protected override object? TransferTo(object slot, IReadOnlyList<object> values)
    {
        if (View.Map is not { } map || values is not [TileKind kind])
            return null;

        var cell = (TileCell)slot;
        var replaced = map[cell];
        map[cell] = kind;
        return replaced;
    }
}
```

```xml
<v:TileMapView DraggedCell="{Binding DraggedCell}" Map="{Binding Level}">
    <dd:DragDrop.DragOperation>
        <cdd:TileDragOperation AllowedEffects="Move,Copy" DraggedSlot="{Binding DraggedCell, Mode=OneWayToSource}"
                               Formats="app:tile" RemoveOnDropOutside="True" SwapOnDrop="True" />
    </dd:DragDrop.DragOperation>
    <dd:DragDrop.DropOperation>
        <cdd:TileDropOperation AcceptedFormats="app:tile" />
    </dd:DragDrop.DropOperation>
</v:TileMapView>
```

**Drag side.** The drag has no drag visual, so nothing gets `:dragging`; instead the read-only `DraggedSlot` is the slot
while the drag runs and null after, for the control to draw it as dragged (bind it `OneWayToSource`). The preview is a
snapshot of the slot's region ([Drag preview](#drag-preview)), and `DragInfo.GrabOffset` is measured from the slot's
top-left. The drag info is a `SlotDragInfo` with the pressed `Slot`. A press on a slot is tracked and handled even when it
starts no drag.

**Drop side.** The hovered slot (`HoveredSlot`, protected) is outlined by `SlotDropAdorner`, a `DropRegionAdorner`. The
target-wide highlight shows only to carry a rejection's message. A drag over no slot is invalid, and so is a drag from
the same control over the slot it came from. Slot targets accept drags from their own control, so moving within one map
works; a Ctrl-copy onto the same map leaves the source slot as it was. A transferring drop reports a `SlotDropInfo` with
`IsReplace` true and `TransferTo`'s return value as `ReplacedPayload`, so a source with `SwapOnDrop` (a slot, a list or a
single value) takes it back. A command-only slot target gets the slot in `DropEventArgs.Slot`.

#### Free placement

For a canvas where dropped objects land anywhere, a target overrides `ResolvePlacement(position, grabOffset)` to return
where the object's top-left would land, after its own snapping or clamping. While the drag is valid, the floating preview
is shown there instead of at the pointer, so the user sees where the drop goes; an invalid drag keeps the floating
preview. `DropEventArgs.Position` is the pointer in the target and `DropEventArgs.GrabOffset` the point the object was
held by, so the drop lands where the preview showed it at `Position - GrabOffset`, snapped the same way.

From the **Image editor** page, a command-only canvas (abridged):

```csharp
public class CanvasDropOperation : DropOperationBase
{
    private ImageEditorPageViewModel? Editor => AttachedControl?.DataContext as ImageEditorPageViewModel;

    protected override Point? ResolvePlacement(Point position, Point grabOffset) =>
        Editor?.PlaceLayer(new Point(position.X - grabOffset.X, position.Y - grabOffset.Y));
}
```

```csharp
// In the view model: PlaceLayer snaps to the 8 px grid and keeps the layer inside the picture
[RelayCommand(CanExecute = nameof(CanDrop))]
private void Drop(DropEventArgs args)
{
    if (args.Items is [LayerViewModel layer])
        layer.MoveTo(PlaceLayer(new Point(args.Position.X - args.GrabOffset.X, args.Position.Y - args.GrabOffset.Y)));
}

private static bool CanDrop(DropEventArgs? args) => args is { Items: [LayerViewModel] };
```

```xml
<dd:DragDrop.DropOperation>
    <cdd:CanvasDropOperation AcceptedFormats="app:layer,app:image,platform:files" PayloadCommand="{Binding DropCommand}" />
</dd:DragDrop.DropOperation>
```

The layer itself is dragged by a bare `DragOperationBase` subclass (`public class LayerDragOperation : DragOperationBase;`
with `Payload="{Binding Layer}"`), whose Move removes nothing, so the layer stays put until the command moves it. Moving
an object within one control is an ordinary platform drag: cursor effects, Esc to cancel, and the placement preview all
apply. When the drag visual is larger than the object, override `OnResolveHover` to read the payload once per event
before `ResolvePlacement` runs, as the sample's canvas does for sample images.

### Handling drops in the view model

#### PayloadCommand and DropEventArgs

Every drop operation has a bindable `PayloadCommand`. It runs after every accepted drop, after the target's own transfer,
with a `DropEventArgs`:

| Member | Meaning |
|---|---|
| `Items` | Every payload in order (their copies on a Copy drop), or the files or text of a platform drop |
| `Effect` | The effect computed on drop: decides whether the source keeps its originals |
| `Location` | Collection and tree targets: the insertion point (`Collection`, `Index`, `Parent`, `ParentContainer`, `Item`); null on other targets |
| `Offset` | `BeforeTarget`, `AfterTarget` or `OnTarget`; `OnTarget` on single-value targets |
| `Position` | The pointer relative to the drop target's attached control |
| `GrabOffset` | Where the dragged visual was held (`DragInfo.GrabOffset`); zero for drags from other applications |
| `IsPlatformDrop` | True for files or text from another application, or from this app's platform formats |
| `Slot` | The hovered slot on a slot target, else null |
| `Target`, `TargetContext` | The element the drop event came from, and its `DataContext` |

The command also validates. On every DragEnter and DragOver of an otherwise valid drag, the target calls `CanExecute`
with the `DropEventArgs` it would pass on a drop there (with the payloads in `Items`, not their copies), and a target that
wouldn't transfer anything (no `TargetCollection`, an onto drop with `Command`, a platform drop, a direct
`DropOperationBase` subclass) is valid only where `CanExecute` returns true. A refusal shows the no-drop cursor without a
message; use [`Reject`](#validation) for one. A target that transfers accepts the drop even if the command can't
execute, and then just skips the command.

On a Move into a list target that didn't transfer, the library reports the location back to the drag side after the
command, so a command that inserts at `Location.Index` into the same list gets the original removed correctly. A command
never removes the original itself.

#### Parameter converters

`DropEventArgs` carries Avalonia types (`Point`, `DragDropEffects`, controls). To keep them out of a view model, set
`PayloadCommandParameterConverter` to an `IValueConverter` that turns the args into the view model's own type. Its result
goes to both `CanExecute` and `Execute`; returning `BindingOperations.DoNothing` (or `AvaloniaProperty.UnsetValue`) means
the command doesn't apply, which counts as a command that can't execute. The drag-side commands have the same:
`DragStartedCommandParameterConverter` and `DragEndedCommandParameterConverter`.

From the **Simple list** page, where a hidden trash deletes GUIDs:

```csharp
public static class DragStatusConverters
{
    public static IValueConverter DraggedCount { get; } =
        new FuncValueConverter<DragStartedEventArgs, int>(args => args!.DragInfo.Payloads.Count);

    public static IValueConverter Outcome { get; } = new FuncValueConverter<DragEndedEventArgs, DragOutcome>(ToOutcome);

    // Only a Move deletes: the drag side removes the items afterwards, while a copy would leave them in place
    public static IValueConverter DeletedCount { get; } =
        new FuncValueConverter<DropEventArgs, object>(args => args!.Effect == DragDropEffects.Move ? args.Items.Count : BindingOperations.DoNothing);

    private static DragOutcome ToOutcome(DragEndedEventArgs? args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var count = args.DragInfo.Payloads.Count;
        return args switch
        {
            { Exception: { } failure } => new(count, DragResult.Failed, failure.Message),
            { Effect: DragDropEffects.Move } => new(count, DragResult.Moved),
            { Effect: DragDropEffects.Copy } => new(count, DragResult.Copied),
            _ => new(count, DragResult.NothingChanged)
        };
    }
}
```

```xml
<Border Classes="trash">
    <TextBlock Text="Drop here to delete" />
    <dd:DragDrop.DropOperation>
        <cdd:TrashDropOperation AcceptedFormats="app:guid" PayloadCommand="{Binding DeleteCommand}"
                                PayloadCommandParameterConverter="{x:Static con:DragStatusConverters.DeletedCount}" />
    </dd:DragDrop.DropOperation>
</Border>
```

`TrashDropOperation` is just `public class TrashDropOperation : DropOperationBase;`: the base transfers nothing, so the
trash is valid wherever its command can execute (a Ctrl-copy over it is refused, since the converter returns
`DoNothing`), and the drag side removes the GUIDs after the Move. The view model's command takes an `int`.

#### Drag lifecycle

Every drag operation brackets each drag it starts:

| Member | When |
|---|---|
| `IsDragging` | Read-only, true from just before the platform drag runs until it returns or throws; bind it `OneWayToSource` |
| `DragStarted` event, then `DragStartedCommand` | After the payloads resolve, before the platform drag begins, with `DragStartedEventArgs.DragInfo` |
| `DragEnded` event, then `DragEndedCommand` | When the drag ends, on every outcome including failures, with `DragEndedEventArgs` |
| `DragFailed` event | Before `DragEnded`, when the drag threw ([Errors and diagnostics](#errors-and-diagnostics)) |

`DragEndedEventArgs` carries the same `DragInfo`, the `Effect` the platform drag returned, `DroppedOutsideTarget`
([Drops outside a target](#drops-outside-a-target)) and the `Exception` that failed the drag, or null. A failure and a
cancel both end with effect None, so check `Exception` to tell them apart. The events are plain CLR events with the
operation as the sender, raised before their commands, and each command receives the same args instance (or its
converter's result). A command whose `CanExecute` is false is skipped and never vetoes the drag; `CanDrag` is the veto.
`DragInfo.GrabOffset` is still zero in `DragStarted`.

```xml
<dd:CollectionDragOperation AllowedEffects="Move,Copy" Formats="app:guid" SourceCollection="{Binding LeftGuids}"
                            IsDragging="{Binding IsDraggingFromInbox, Mode=OneWayToSource}"
                            DragStartedCommand="{Binding DragStartedCommand}"
                            DragStartedCommandParameterConverter="{x:Static con:DragStatusConverters.DraggedCount}"
                            DragEndedCommand="{Binding DragEndedCommand}"
                            DragEndedCommandParameterConverter="{x:Static con:DragStatusConverters.Outcome}" />
```

Use them for a status line, undo messages, one save per gesture, or pausing live updates while a drag runs. For visuals,
prefer [pseudo-classes](#pseudo-classes): `:dragactive`, `:drag-<format>` and `:dropavailable` need no view-model state.

### Effects and copies

`AllowedEffects` on the drag operation (a `DragDropEffects` flags value, `Move` by default) is what the source permits.
Each drop target then picks one effect, afresh on every DragEnter, DragOver and Drop:

| Keys held | Effect, if the source allows it |
|---|---|
| Ctrl (Option on macOS) and Shift | Link |
| Ctrl (Option on macOS) | Copy |
| Shift | Move |
| None, or the requested effect isn't allowed | Move, else Copy, else Link |

Other modifiers change nothing. A source that allows only Copy (the Single item page's menu) copies with no keys held,
and Shift there still copies. A rejected drag reports None. The effect on Drop is recomputed from the keys held at
release, and it's what `DropCompleted`, `DropEventArgs.Effect` and `DragEndedEventArgs.Effect` see. The drag side removes
only on an exact Move.

Drops of platform data (files or text, from another application or from this app's platform formats) are always Copy,
else Link, whatever keys are held: returning Move to a file manager makes it delete the original.

The cursor and the preview follow the effect: the preview has `:nodrop` over None, `:copy` over a Copy, and `:remove`
where the drop would remove the payload from its source.

**Copies.** On a Copy drop the target transfers what `CreateCopy` returns for each payload, once per payload per drop. By
default that is the payload itself, so copying a view model puts **the same instance** in both places. Override it on the
drop operation when a copy should be a new object:

```csharp
public class TaskDropOperation : CollectionDropOperation
{
    protected override object CreateCopy(object payload) => payload is TaskItemViewModel task ? task.Clone() : payload;
}
```

`PayloadCommand` sees the copies in `Items` on a Copy drop; while hovering, `CanExecute` sees the originals. For a target
that prefers Copy with no keys held, override `GetDropEffect` ([Extending](#drop-side-flow)).

### Validation

Subclass a drop operation and override `CanDrop`. Return `Reject(message)` to refuse with a message, which shows on the
target's highlight as a badge and is bindable through the read-only `ErrorMessage`:

```csharp
public class MenuItemDropOperation : ItemDropOperation
{
    protected override bool CanDrop(DragEventArgs e)
    {
        if (!TryGetPayload<MenuItemViewModel>(e, out var item))
            return false;

        if (AttachedControl?.DataContext is GuestOrderViewModel { IsLocked: true } guest)
            return Reject($"{guest.Name}'s order is locked");

        if (item.IsSoldOut)
            return Reject($"{item.Name} is sold out today");

        return true;
    }
}
```

Use it in XAML in place of the built-in type (`xmlns:cdd="using:MyApp.CustomDragDrop"`). A drag of several payloads is
validated as a whole, as the **ListBox** page's teams do:

```csharp
public class WorkerDropOperation : CollectionDropOperation
{
    protected override bool CanDrop(DragEventArgs e)
    {
        if (!TryGetPayloads<WorkerViewModel>(e, out var workers))
            return false;

        if (workers.FirstOrDefault(x => x.MiningProficiency is null) is { } unskilled)
            return Reject($"{unskilled.Name} is not proficient in this area");

        return true;
    }
}
```

`CanDrop` runs on every DragEnter, DragOver and Drop of a drag meant for the target, so keep it cheap. `ErrorMessage` is
cleared before each evaluation and when the drag leaves or drops, so it only ever shows the latest answer. Set messages
through `Reject`; a message written directly to the adorner is overwritten. Without an override, `CanDrop` accepts every
drag meant for the target.

**The order of checks.** A drag goes through these in order, and the first that fails decides:

1. *Targeting* (`IsDropTargetFor`): one of `AcceptedFormats` is present, the payload count is allowed
   (`AcceptsMultiplePayloads`), and it isn't a refused self-drop. A drag that fails isn't meant for the target: no
   adorner, no notifications, effect None.
2. *The place under the pointer* (`OnValidateHover`): on lists, dropping an item onto itself and several payloads onto a
   replace, then `CanDropAtLocation`; on trees, a node into its own subtree; on slots, no slot, the source slot and
   `CanDropAt`.
3. `CanDrop`.
4. *Would the drop do anything*: the target would transfer (`CanTransfer`: a list with a changeable location, a slot
   target that transfers, a single-value target), or `PayloadCommand.CanExecute` is true. Fails without a message.

A rejection in steps 2 to 4 shows the highlight in its error state, with the message when one was given; the hovered
container gets no drop pseudo-classes. Structural checks belong in `CanDropAtLocation`, which runs even when a
subclass's `CanDrop` forgets to call the base. Calling `base.CanDrop(e)` in an override is optional.

**Helpers** for overrides (all protected):

| Member | Returns |
|---|---|
| `TryGetPayload<T>(e, out T)` | The first in-process payload, when it is a `T` (a reference type) |
| `TryGetPayloads<T>(e, out IReadOnlyList<T>)` | Every in-process payload, when all are `T`s; virtual, so the one place to transform payloads |
| `TryGetDragInfo<T>(e, out T)` | The drag's `DragInfo`, `CollectionDragInfo` or `SlotDragInfo` |
| `TryGetFiles(e, out ...)`, `TryGetText(e, out ...)` | Platform files or text, when the matching platform format is accepted |
| `TryGetPlatformItems(e, out ...)` | The files, else the text, as `DropEventArgs.Items` would hold them |
| `HasInProcessPayload(e)` | False when the drop would be a platform drop |
| `IsPlatformDataPending(e)` | True while a hover offers accepted platform data that can't be read until the drop (browsers) |
| `DropLocation`, `HoveredOffset`, `HoveredContainer` | Collection and tree targets: where the payloads would land |
| `HoveredSlot` | Slot targets: the slot under the pointer |
| `IsDropValid` | The latest validation result, for notifications |

The type parameter of `TryGetPayload` and `TryGetPayloads` must be a reference type; read value payloads (the Simple list
page's `Guid`s) with `TryGetPayloads<object>`. Location-dependent rules read `DropLocation`; rules about where the drag
came from read the `CollectionDragInfo`:

```csharp
public class RankingDropOperation : CollectionDropOperation
{
    protected override bool CanDrop(DragEventArgs e)
    {
        if (HoveredOffset == DropTargetOffset.OnTarget || TargetCollection is not { } ranks || ranks.Count < 5)
            return true;

        // A reorder within the ranking keeps its size
        if (TryGetDragInfo<CollectionDragInfo>(e, out var info) && info.Items.All(x => ReferenceEquals(x.Collection, ranks)))
            return true;

        return Reject("The top 5 is full: drop onto a rank to replace it");
    }
}
```

To show the message outside the target, bind to the operation through its control:

```xml
<TextBlock Text="{Binding #ranking.((cdd:RankingDropOperation)(dd:DragDrop.DropOperation)).ErrorMessage}" />
```

Validation that needs domain knowledge lives in these view-layer subclasses, not in the view model; a command's
`CanExecute` is the view-model-side alternative, without a message.

### Starting a drag

A left press on the attached control is tracked, and a drag starts once the pointer moves `DragThreshold` DIPs (6 by
default, measured relative to the attached control) away from it. Releasing, moving without the left button, or losing
pointer capture to an element outside the attached control ends the tracked press. Other buttons, touch-specific
thresholds and keyboard drags aren't supported.

| Member | Default | Meaning |
|---|---|---|
| `CanDrag` | true | False tracks no presses; bind it to veto drags (`CanDrag="{Binding !IsLocked}"`) |
| `DragThreshold` | 6 | Distance in DIPs before a drag starts |
| `RequiresDragHandle` | false | Only presses at or inside an element with `dd:DragDrop.IsDragHandle="True"` start drags |
| `dd:DragDrop.IgnoresPress` | null | Attached `bool?`: true ignores presses on that element, false allows them |
| `IsIgnoredPressSource(Visual)` | | Protected virtual: true for `ScrollBar`, `Button`, `TextBox` and `Thumb` |
| `Routing` | `Bubble` (`Tunnel` on collections and trees) | Routing of the pointer handlers |
| `HandledEventsToo` | false | Also handle presses and moves another handler marked handled |

**Ignored presses.** Walking from the pressed element up to the attached control, the first element that decides wins:
one with `DragDrop.IgnoresPress` set decides by its value, else one `IsIgnoredPressSource` matches ignores. So scroll
bars, buttons (the tree expander included), text boxes and slider thumbs keep their presses by default. An ignored press
is left unhandled for the element to use. Add control types with a style, opt single elements back in, or override the
predicate:

```xml
<Style Selector="ComboBox">
    <Setter Property="dd:DragDrop.IgnoresPress" Value="True" />
</Style>

<!-- Rows dragged by a read-only TextBox -->
<TextBox IsReadOnly="True" Text="{Binding Name}" dd:DragDrop.IgnoresPress="False" />
```

```csharp
public class RowDragOperation : CollectionDragOperation
{
    protected override bool IsIgnoredPressSource(Visual element) => element is ComboBox || base.IsIgnoredPressSource(element);
}
```

An explicit `False` doesn't reach past a nearer element that decides: a `Button` inside it still keeps its presses. The
ignore check runs before the drag-handle check, so a handle placed inside a `Button` never starts a drag.

**Drag handles.** With `RequiresDragHandle="True"`, mark the grip with `dd:DragDrop.IsDragHandle="True"` (default false);
presses elsewhere in the control don't start drags. Handles are also how to nest: a drag source inside another drag
source's item isn't supported, because the outer collection operation tunnels first, and a handle on the outer item
leaves the inner list free.

**Routing.** A control that handles its own presses (`TextBox`, `Button`, `Slider`) hides them from a bubbling drag
source; tunneling reaches the operation first. `Routing` and `HandledEventsToo` are read when the operation attaches, and
setting either while attached throws `InvalidOperationException`; XAML sets them before attaching, so that only matters
from code.

**Selection.** The drag source marks a tracked press handled, except when the nearest `ISelectable` at or above the
pressed element is unselected: that press stays unhandled so the item selects itself in the same gesture. Presses on
selected items are handled so a multiple selection survives.

### Other applications

The two platform formats exchange real platform data: `platform:files` (`PlatformFormats.Files`) and `platform:text`
(`PlatformFormats.Text`). Sample: **Desktop**.

**Dragging out.** List a platform format in a drag operation's `Formats` and the drag also offers that data:

- `platform:text`: the text `ResolvePlatformText(payloads)` returns, by default each payload's text (a string itself,
  otherwise its `ToString()`) joined by newlines, offered once.
- `platform:files`: for each payload, the `IStorageItem` `ResolvePlatformFile(payload)` returns, by default the payload
  when it is one. Several payloads reach a file manager as several files.

Either resolver returning null offers no data for that format. Override them to wrap your own types:

```csharp
public class FileDragOperation : CollectionDragOperation
{
    protected override IStorageItem? ResolvePlatformFile(object payload) => (payload as DroppedFileViewModel)?.StorageItem;
}
```

**Dropping in.** A target listing a platform format accepts that data from any source, this app included. A drop is a
*platform drop* when the drag carries no in-process payload for the target's other formats; a drag offering
`app:snippet` and `platform:text` is an in-process drop for a target accepting `app:snippet` and a platform drop for one
accepting only `platform:text`. A platform drop:

- never transfers: no `PayloadTarget` assignment, no `TargetCollection` insert, and no `DropCompleted`, so nothing is
  ever removed from any source;
- runs `PayloadCommand` with `IsPlatformDrop` true and `Items` holding the dropped `IStorageItem`s, or else the one text
  string (files win when a target accepts both and the drag carries both);
- is valid only while that command can execute, since it does nothing else, and always reports Copy or Link.

Browsers show a drag's formats while it hovers but hide its data until the drop. While the files or text a target accepts
can't be read yet (`IsPlatformDataPending`), the hover is valid when `PayloadCommand` is set; the drop reads the data and
runs the full check, and reports None if the data still can't be read or the command can't execute it.

```xml
<ListBox ItemsSource="{Binding Files}" SelectionMode="Multiple">
    <dd:DragDrop.DragOperation>
        <cdd:FileDragOperation AllowedEffects="Copy" Formats="platform:files" SourceCollection="{Binding Files}"
                               RemoveOnDropOutside="True" />
    </dd:DragDrop.DragOperation>
    <dd:DragDrop.DropOperation>
        <dd:CollectionDropOperation AcceptedFormats="platform:files" PayloadCommand="{Binding AddFilesCommand}" />
    </dd:DragDrop.DropOperation>
</ListBox>
```

```csharp
[RelayCommand]
private async Task AddFiles(DropEventArgs args)
{
    if (!args.IsPlatformDrop)
        return;

    var index = args.Location?.Index ?? Files.Count;
    foreach (var item in args.Items.OfType<IStorageItem>())
    {
        var properties = await item.GetBasicPropertiesAsync();
        Files.Insert(index++, new DroppedFileViewModel(item, item.TryGetLocalPath(), properties.Size));
    }
}
```

`DropLocation` falls back to `ItemsSource`, so the command gets an insertion index without a `TargetCollection`. In
`CanDrop`, read platform data with `TryGetFiles` and `TryGetText`, and accept a pending drag so it can be dropped in a
browser, as the sample's image well does:

```csharp
public class ImageDropOperation : ItemDropOperation
{
    protected override bool CanDrop(DragEventArgs e)
    {
        if (IsPlatformDataPending(e))
            return true;

        if (!TryGetFiles(e, out var files))
            return false;

        if (files.Count > 1)
            return Reject("Drop one image at a time");

        return files[0] is IStorageFile { Name: var name } && name.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
            || Reject("Only PNG images");
    }
}
```

Only files and text are supported, not images, HTML or custom clipboard formats. A drag from another instance of the same
app is not in-process: only its platform formats cross the process boundary. Drags from other applications never set
`:dragactive` or `:dropavailable`.

### Drag preview

While a drag runs, a translucent preview follows the pointer within the source's window. `ShowDragPreview` (default true)
turns it off. The preview is a `DragPreviewAdorner` that the drag source builds with the protected `CreateDragPreview`,
which by default returns:

1. When `DragPreviewTemplate` is set, what the template builds for the first payload, with that payload as its
   `DataContext`. The template's `Match` isn't consulted, and a template that builds nothing falls back to 2.
2. Otherwise a snapshot of the drag visual: the pressed item container for lists, the node's header row for trees, the
   attached control for other operations. It is taken before `:dragging` applies, so it shows the normal look, at the
   window's render scaling, with the visual's corner radius and the nearest opaque background behind a transparent
   visual. It is static: changes during the drag don't show.
3. Nothing, when there is no drag visual of at least 1×1 DIP.

```xml
<UserControl.Resources>
    <DataTemplate x:Key="MessagePreview" x:DataType="vm:MessageViewModel">
        <Border Width="220" Classes="preview-card">
            <StackPanel Spacing="2">
                <TextBlock FontWeight="SemiBold" Text="{Binding Sender}" />
                <TextBlock Classes="subtle" FontSize="12" Text="{Binding Subject}" TextTrimming="CharacterEllipsis" />
            </StackPanel>
        </Border>
    </DataTemplate>
</UserControl.Resources>

<dd:CollectionDragOperation DragPreviewGrabPoint="50%,50%" DragPreviewTemplate="{StaticResource MessagePreview}"
                            Formats="app:message" SourceCollection="{Binding Inbox}" />
```

**Where it's held.** `DragPreviewGrabPoint` is a `RelativePoint` kept under the pointer: `50%,50%` holds the preview by
its center, `12,12` 12 DIPs from its top-left. When it is null (the default), a snapshot keeps the press point, and a
template preview keeps the same relative point of its laid-out size as the press had in the drag visual (its center
when there is none). The grab point only moves the preview; `DragInfo.GrabOffset` stays the press point.

**Several payloads.** The preview gets the `:multiple` pseudo-class and a count badge over its top-right corner, and
reports the count in `PayloadCount`. A snapshot shows only the pressed container and a template only the first payload;
the other dragged containers just show `:dragging`. Summarize them all with a custom preview.

**Custom previews.** Override `CreateDragPreview(dragInfo, dragVisual, grabOffset)` and build one with a factory:

| Factory | Shows |
|---|---|
| `DragPreviewAdorner.ForContent(content, grabPoint, payloadCount)` | A control you build, held at a `RelativePoint`, with no backdrop |
| `DragPreviewAdorner.ForRegion(source, region, grabOffset, payloadCount)` | A snapshot of one rectangle of `source`; null when under 1×1 DIP |
| `DragPreviewAdorner.Create(source, grabOffset, payloadCount)` | A snapshot of `source`, as the default does |

```csharp
public class WorkerDragOperation : CollectionDragOperation
{
    protected override DragPreviewAdorner? CreateDragPreview(DragInfo dragInfo, Control? dragVisual, Point grabOffset)
    {
        var workers = dragInfo.Payloads.OfType<WorkerViewModel>().ToList();
        if (workers.Count == 0)
            return base.CreateDragPreview(dragInfo, dragVisual, grabOffset);

        var summary = new StackPanel { Spacing = 2 };
        summary.Children.Add(new TextBlock { Text = workers[0].Name, FontWeight = FontWeight.SemiBold });
        if (workers.Count > 1)
            summary.Children.Add(new TextBlock { Text = $"and {workers.Count - 1} more", FontSize = 12 });

        var card = new Border { MinWidth = 160, Classes = { "preview-card" }, Child = summary };
        return DragPreviewAdorner.ForContent(card, RelativePoint.Center, dragInfo.Payloads.Count);
    }
}
```

Return a new adorner for every drag: the session disposes it when the drag ends, which releases a snapshot's bitmap and
detaches (without disposing) a content preview's control, so a control built once can be wrapped again next time. A
custom preview honors `DragPreviewGrabPoint` only if it reads it.

**Behavior.** The preview isn't hit-testable, sits on top of its adorner layer with opacity 0.6 and a soft shadow, is
hidden until the drag first moves over the source's window, hides when the drag leaves the window or drops, and never
appears over other windows or applications, where only the platform cursor shows. Over a target that offers a
[placement](#free-placement), it shows at the placement instead of at the pointer. A slot drag's preview is a region
snapshot of the slot, or a `DragPreviewTemplate` held at its center (or at `DragPreviewGrabPoint`).

A template preview inherits the window's styles and resources, so restyle previews by state:

```xml
<Style Selector="dd|DragPreviewAdorner">
    <Setter Property="Opacity" Value="0.8" />
</Style>
<Style Selector="dd|DragPreviewAdorner:nodrop Border.preview-card">
    <Setter Property="Opacity" Value="0.5" />
</Style>
```

### Feedback and styling

#### Adorners

Drop feedback is drawn by adorners in the `AdornerLayer` over the target. They are passive (the operation attaches,
retargets and updates them), never hit-testable, never intercept drag events, and take their default looks from built-in
control themes, so app styles override them.

| Adorner | Used as | Members |
|---|---|---|
| `DropAdornerBase` | Base class, a `Border` | `TargetControl`, `IsDropValid` (`:error` when false), `ErrorMessage`, `FadeInDuration`, `IsAttached`, `Attach()`, `Detach()`, `GetAdornerRect()` |
| `DropHighlightAdorner` | Every target's `DropAdorner` by default | `Kind` (`Solid`, `Border`, `None`), `ErrorBadgeBackground` |
| `DropInsertionAdorner` | A collection or tree target's `ItemDropAdorner` by default | `Flow`, `Offset`, `LineBrush`, `Update(offset)` |
| `DropRegionAdorner` | A slot target's `SlotDropAdorner` by default | `Region`, `Update(rect)` |

- **Highlight.** Covers the whole target with an accent fill (`#0078D4` at low alpha) and a 2 DIP accent border, or under
  `:error` the error color (`#C42B1C`). While invalid with a message, it shows a centered badge with an icon and the
  message on `ErrorBadgeBackground`. It copies the target's corner radius unless you set one, and fades in over 120 ms.
  `Kind="Border"` keeps only the outline (`:outline`), `Kind="None"` hides it (`:hidden`); `Kind` only sets those
  pseudo-classes, so it can come from a style and app styles still win.
- **Insertion line.** A 2 DIP line with a 3.5 DIP circular marker at its start, before or after the hovered container:
  horizontal in vertical flows, vertical in horizontal ones, centered in the gap shared with a neighbor on the same line,
  snapped to device pixels and never clipped. For an onto drop it draws a rounded outline around the item. It draws
  nothing while the drop is invalid or `LineBrush` is null. One instance is retargeted as the hover moves, so styles on a
  custom instance survive. A target with `ItemOrder="Sorted"` never shows it.
- **Region.** A styled rectangle placed over one region of the target, beside the target's own adorner so both can show.

Replace an adorner per target with a property element; each operation needs its own instance:

```xml
<cdd:ImageDropOperation AcceptedFormats="platform:files" PayloadCommand="{Binding SetImageCommand}">
    <cdd:ImageDropOperation.DropAdorner>
        <dd:DropHighlightAdorner Kind="Border" />
    </cdd:ImageDropOperation.DropAdorner>
</cdd:ImageDropOperation>
```

`ItemDropAdorner` takes a `DropInsertionAdorner` and `SlotDropAdorner` a `DropRegionAdorner`, or subclasses of them. A
custom `DropAdornerBase` subclass only has to draw; the operation sets `IsDropValid` and `ErrorMessage`.

#### Pseudo-classes

| Pseudo-class | Set on | While |
|---|---|---|
| `:dropover` | The drop target's control, and the hovered item container | A valid drag is over it |
| `:dropavailable` | Every attached drop target, in any window, the running drag is meant for | From drag start to drag end, wherever the pointer is |
| `:dropbefore`, `:dropafter`, `:dropinside` | The hovered item container | A valid drop would land before, after, or onto/inside it |
| `:droptop`, `:dropbottom` | The hovered item container, in vertical flows | The side of a before or after drop on screen |
| `:dropleft`, `:dropright` | The hovered item container, in horizontal flows | The side on screen, by `FlowDirection` |
| `:dragging` | The drag visual, and every container showing a dragged item | The drag runs (containers until the drop begins) |
| `:dragactive` | The drag source's window | Any drag this library started runs |
| `:drag-<format>` | The drag source's window | A drag offering that format runs |
| `:error` | Drop adorners | The drag is rejected |
| `:outline`, `:hidden` | `DropHighlightAdorner` | `Kind` is `Border` / `None` |
| `:nodrop`, `:copy`, `:remove` | `DragPreviewAdorner` | Releasing there would do nothing, copy, or remove the payload from its source |
| `:multiple` | `DragPreviewAdorner` | The drag carries several payloads |

`:drag-<format>` replaces every character other than a letter, digit, `-` or `_` with `-`: `app:message` gives
`:drag-app-message`, and a drag offering `app:message` and `platform:text` sets both `:drag-app-message` and
`:drag-platform-text`. `:dropavailable` follows targeting only (formats, payload count, self-drops), not `CanDrop`, so a
target that would reject the drop at some point is still available; it doesn't depend on visibility, so a hidden target
can show itself and take the drop. `:dragactive` is the same for every drag, so UI for one kind of drag styles its drop
target's `:dropavailable`, or, when it isn't a drop target, the window's `:drag-<format>`. Slot drags have no drag visual
and set no `:dragging` ([Slots](#slots)).

#### Styling examples

A trash zone that appears only while something it accepts is dragged (**Simple list**):

```xml
<Style Selector="Border.trash">
    <Setter Property="IsVisible" Value="False" />
</Style>
<Style Selector="Border.trash:dropavailable">
    <Setter Property="IsVisible" Value="True" />
</Style>
<Style Selector="Border.trash:dropover">
    <Setter Property="BorderThickness" Value="2" />
</Style>
```

A hint that shows only while messages are dragged, not ranks (**Drop onto**):

```xml
<Style Selector="Border.mail-hint">
    <Setter Property="IsVisible" Value="False" />
</Style>
<Style Selector=":is(TopLevel):drag-app-message Border.mail-hint">
    <Setter Property="IsVisible" Value="True" />
</Style>
```

The window pseudo-classes go on the source's `TopLevel`: a `Window` on the desktop, but not in the browser, so
`:is(TopLevel)` works everywhere where `Window:drag-app-message` works only on the desktop. Several formats make a
selector list: `:is(TopLevel):drag-app-message, :is(TopLevel):drag-app-draft`.

Dimmed dragged rows, a custom insertion line and an outline-only highlight for every target:

```xml
<Style Selector="ListBoxItem:dragging">
    <Setter Property="Opacity" Value="0.4" />
</Style>
<Style Selector="dd|DropInsertionAdorner">
    <Setter Property="LineBrush" Value="OrangeRed" />
</Style>
<Style Selector="dd|DropHighlightAdorner">
    <Setter Property="Kind" Value="Border" />
</Style>
<Style Selector="ListBoxItem:dropinside">
    <Setter Property="Background" Value="#200078D4" />
</Style>
```

### Drops outside a target

With `RemoveOnDropOutside="True"` on the drag operation, dropping the drag on part of the source's window that isn't a
drop target removes the payload, like dragging an item off a dock: an item slot clears its `Payload`, a list removes its
originals, a slot drag calls `RemoveFrom(slot, payloads, null)`, and a `DragOperationBase` subclass gets
`OnDroppedOutside(dragInfo)` to override. `DragEndedEventArgs.DroppedOutsideTarget` is true. While the pointer is over
such an area, the source reports a Move (else Copy, else Link) so the drop arrives, and the preview shows `:remove`.

Limits:

- Only within the source's window. A drop on the desktop or another window and an Esc cancel are indistinguishable on
  Windows (both return None), so neither removes.
- An area counts as outside a target when no element below the window sets `AllowDrop` explicitly and no handler marks
  the drag event handled. An app that sets `AllowDrop` on the window to take drops itself must mark DragEnter, DragOver
  and Drop handled, or the library treats those areas as outside any target and overrides the app's effect.

### Extending the operations

Every protected member is a virtual method or a read-only property with a documented meaning; the event handlers
themselves are private, so subclasses override steps and the library's flow stays the same for every target.

#### Drag side hooks

| Hook | Override to |
|---|---|
| `ResolvePayloads(PointerPressedEventArgs)` | Choose the payloads (sealed on slot operations; override `ResolvePayloads(object)` there) |
| `ResolveDragVisual(PointerPressedEventArgs)` | Choose the control the snapshot, `:dragging` and `GrabOffset` use |
| `CreateDragPreview(DragInfo, Control?, Point)` | Build the [preview](#drag-preview) |
| `CreateMetadata(PointerEventArgs, Point)` | Return your own `DragInfo` subclass; the point is the press origin |
| `CreateDataTransferItem(DragInfo, int)` | Change one payload's data transfer item (called once per payload, with its index) |
| `ResolvePlatformText(IReadOnlyList<object>)`, `ResolvePlatformFile(object)` | Offer [platform data](#other-applications) |
| `IsIgnoredPressSource(Visual)` | Add control types whose presses never start drags |
| `OnPointerPressed`, `OnPointerMoved` (returns `Task`), `OnPointerReleased`, `OnPointerCaptureLost` | Watch or adjust the gesture; call the base |
| `StartDrag(PointerEventArgs)`, `DoDragDrop(PointerPressedEventArgs, DragInfo)` | Wrap the drag; an override that skips the base loses the events or the recorded effect |
| `SubscribeDragEvents(Control)`, `UnsubscribeDragEvents(Control)` | Hook further events on the attached control |
| `DropCompleted(DragDropEffects, DragInfo, DropInfo)` | Remove the original from your own source (public, also on `IDragOperation`) |
| `OnDroppedOutside(DragInfo)` | Handle a [drop outside a target](#drops-outside-a-target) |

Collection drag operations add `ResolveSourceCollection(Control?)`, `ResolveSourceIndexes(IList, IReadOnlyList<int>)`,
`LocatePayloadContainer(RoutedEventArgs)`, `LocatePayloadContainerIndex(Control?)` and
[`RemoveOriginals`](#large-lists). An exception from an `OnPointerMoved` override is caught and logged like a drag
failure, so it can safely `await` before calling the base.

A custom drag source removes its own originals:

```csharp
public class StickerDragOperation : DragOperationBase
{
    public override void DropCompleted(DragDropEffects effect, DragInfo dragInfo, DropInfo dropInfo)
    {
        if (effect == DragDropEffects.Move && dragInfo.Payload is StickerViewModel sticker)
            sticker.Sheet.Remove(sticker);
    }
}
```

#### Drop side flow

On every DragEnter and DragOver of a drag, a drop target runs:

1. `IsDropTargetFor(e)`: is the drag meant for this target at all ([Validation](#validation), step 1)? If not, effect
   None and an existing hover ends.
2. `OnResolveHover(e)`: resolve what is under the pointer.
3. Validation: clear `ErrorMessage`, then `OnValidateHover(e)`, then `CanDrop(e)`, then `CanTransfer(e)` or
   `PayloadCommand.CanExecute`. The result is `IsDropValid`, and the message is mirrored to the adorner.
4. `ResolvePlacement(position, grabOffset)` for a valid in-process drag.
5. `OnUpdateFeedback(e)`: adorners, pseudo-classes, auto-scroll.
6. The effect, from `GetDropEffect(e)` when valid and None otherwise; a valid event is marked handled.
7. `OnDragEnter(e)` on the first event of a hover, `OnDragOver(e)` on every later one.

On Drop it runs steps 1 to 3, recomputes the effect, then for an in-process drop calls `Transfer(e, dragInfo, values)`
(with `CreateCopy` values on a Copy), calls the drag operation's `DropCompleted` with the `DropInfo` it returned, runs
`PayloadCommand`, and calls `OnDrop(e)`. When `Transfer` returns null but the command ran, `DropCompleted` follows the
command; when neither did, the drop reports None. A hover that ends without an accepted drop (a leave, a rejected drop,
the drag no longer meant for the target, a detach) calls `OnClearFeedback()` then `OnDragLeave(e)`. DragLeave is
deferred by one dispatcher pass, because crossing into a child raises DragLeave then DragEnter.

| Hook | Override to |
|---|---|
| `IsDropTargetFor(e)` | Change targeting; also decides `:dropavailable` (with a stand-in event: no position, no modifiers) |
| `AllowsSelfDrop` | Accept or refuse drags from the target's own control |
| `OnResolveHover(e)` | Resolve what is under the pointer once per event |
| `OnValidateHover(e)` | Structural checks before `CanDrop`; combine with `base.OnValidateHover(e) &&` |
| `CanDrop(e)` | Domain validation |
| `CanTransfer(e)`, `Transfer(e, dragInfo, values)` | Make the target transfer; override both, since `CanTransfer` is false on the base |
| `GetDropEffect(e)` | Choose the effect differently; the only place the effect is decided |
| `CreateCopy(payload)` | Make real copies on Copy drops |
| `ResolvePlacement(position, grabOffset)` | Offer a [placement](#free-placement) |
| `OnUpdateFeedback(e)`, `OnClearFeedback()` | Draw and clear your own feedback; call the base |
| `OnDragEnter`, `OnDragOver`, `OnDragLeave`, `OnDrop` | React after the library's work for the event; they can't change the effect |
| `TryGetPayloads<T>` | Transform payloads on the way in; every read in the flow goes through it |

The hover steps (`OnResolveHover`, `OnValidateHover`, `OnUpdateFeedback`, `OnClearFeedback`) do the library's work, so an
override calls the base: on a collection target, an `OnValidateHover` that skips it skips `CanDropAtLocation` and the
onto checks, and an `OnClearFeedback` that skips it leaves `:dropover` and the adorners behind. Notifications read state
from properties (`IsDropValid`, `HoveredContainer`, `HoveredOffset`, `DropLocation`) and fire on every DragOver; compare
with what you saw last if you do work in them.

Collection drop operations add `CanDropAtLocation(e)`, `ResolveDropLocation()`, `ResolveTargetIndex(IList, int)`,
`GetDropOffset(Control, Point, Size)`, `GetInsertionTarget(Control)`, `LocateTargetContainer(RoutedEventArgs)`,
`LocateTargetContainerIndex(Control?)`, `TransferPayload(...)`, `TransferPayloadIndexed(...)` (the single-payload insert
hooks; same-collection reorders with `Move` bypass them) and `TransfersPayload`. Trees override several of these for
their header zones.

A target that transfers into its own collection property:

```csharp
using System.Collections;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Input;
using MonacoLabs.DragDrop;
using MonacoLabs.DragDrop.Abstractions;

public class TagDropOperation : DropOperationBase
{
    public static readonly StyledProperty<IList?> TagsProperty =
        AvaloniaProperty.Register<TagDropOperation, IList?>(nameof(Tags));

    public IList? Tags
    {
        get => GetValue(TagsProperty);
        set => SetValue(TagsProperty, value);
    }

    protected override bool CanTransfer(DragEventArgs e) => Tags is { IsReadOnly: false, IsFixedSize: false };

    protected override DropInfo? Transfer(DragEventArgs e, DragInfo dragInfo, IReadOnlyList<object> values)
    {
        if (Tags is null || AttachedControl is null)
            return null;

        foreach (var value in values)
        {
            if (!Tags.Contains(value))
                Tags.Add(value);
        }

        return new DropInfo { DragEventArgs = e, HoveredControl = AttachedControl, HoverLocation = e.GetPosition(AttachedControl) };
    }
}
```

The base calls the drag side's `DropCompleted` with the returned info, so a Move from a list removes the original.

### Errors and diagnostics

The drag source catches every exception thrown while its drag runs, and from an `OnPointerMoved` override, so it never
reaches the application (an exception escaping the pointer handler would terminate it). It logs the exception at Error
under the Avalonia log area `DragDrop`, stops tracking the press, raises `DragFailed` with the exception, then
`DragEnded` with effect None and the same `Exception`, then `DragEndedCommand`. The preview, `:dragging` and the window's
pseudo-classes are removed either way.

```csharp
public static AppBuilder BuildAvaloniaApp()
    => AppBuilder.Configure<App>()
        .UsePlatformDetect()
        .LogToTrace(LogEventLevel.Warning, "DragDrop");
```

```csharp
using DragDrop = MonacoLabs.DragDrop.DragDrop;

if (DragDrop.GetDragOperation(InboxList) is DragOperationBase drag)
    drag.DragFailed += (_, e) => Debug.WriteLine($"Drag failed: {e.Exception}");
```

- **Windows swallows drop-handler exceptions.** On Win32, Avalonia runs the OLE drag loop, which turns an exception
  thrown inside the target's handlers (your `CanDrop`, `Transfer`, `PayloadCommand`, notifications) into `E_FAIL`. It
  surfaces as a `COMException` from the platform drag, which is what gets logged and raised; the original exception is
  visible only as a first-chance exception in the debugger. Break on first-chance exceptions to find it.
- An exception from a `DragStarted` handler or `DragStartedCommand` fails the drag the same way. One from a `DragEnded`
  handler or `DragEndedCommand` is logged and raised as `DragFailed` after `DragEnded`.
- A Move out of a collection the drag side can't remove from (read-only, or fixed-size of a value type) logs a Warning
  under `DragDrop` and leaves the original ([Fixed-size and read-only lists](#fixed-size-and-read-only-lists)).
- A drag that does nothing usually has a cause the rules above explain: formats that don't match, a target with neither a
  `TargetCollection` nor a command that can execute, a self-drop on a single-value target, a drag of several items onto
  an `ItemDropOperation`, a `Payload` binding whose value is null, or a press on a `Button`, `TextBox`, `ScrollBar` or
  `Thumb`. A drop target without a `Background` gets no drag events where it has no content.
- Reusing one operation instance on two controls throws `InvalidOperationException` naming the control it's attached
  to; it usually comes from an operation declared in a style or a shared resource.

## Platforms and status

Version `0.7.0-preview1`. The API is usable but not frozen: it may change before 1.0, and every change is recorded in
`MonacoLabs.DragDrop/PublicAPI.Unshipped.txt`. Behavior is pinned by the headless test suite, and each requirement in the
specs cites its tests or the manual check that covers it.

| Platform | Verified |
|---|---|
| **Windows** | The development target. Real drags are exercised by hand in the sample; the specs' manual checks cover drags to and from Explorer, text into Notepad and browsers, and 100% and 150% scaling. |
| **Linux** | The headless test suite runs on Linux in CI, but real drags haven't been checked on Linux. |
| **macOS** | Never run. The Option copy modifier follows the platform convention but is untested on a Mac. |
| **Browser** (WebAssembly) | Avalonia's browser backend has no platform drag, so drags run on its in-process drag, the same path the headless tests drive, and nothing dragged in the app leaves the page. Files and text dropped onto the page arrive as platform drops, except that Avalonia 12.2 reads dropped text as an empty string. The sample's drags have been checked by hand in a browser; drops onto the page haven't been checked yet. |

**Trimming and NativeAOT.** The package is marked `IsAotCompatible` and raises no trim or AOT warnings. Two internal
lookups use reflection with a fallback: a reorder calls a collection's public `Move(int, int)` when reflection can see it,
and otherwise inserts and removes, with the same result; a fixed-size list's item type is read from its `IList<T>` to
decide whether a moved item's slot can be set to null (arrays need no reflection). CI publishes a probe that runs real
drags through these paths with NativeAOT, and the sample's Desktop build ships as a NativeAOT executable.

Controls: `ListBox` and other `ItemsControl`s, `TreeView`, and any control for single values, slots and placement.
`DataGrid` and `ItemsRepeater` aren't `ItemsControl`s and aren't supported: a collection drag operation attached to one
drags the grid's `DataContext`, not the row, and a collection drop operation hovers no row and appends. `TreeDataGrid`
isn't supported either.

Not supported, by design or not yet: keyboard-initiated drags, drags with other buttons, touch- or pen-specific
thresholds, a preview outside the source window, platform formats beyond files and text, payloads across processes,
operations declared in styles or control themes, drag sources nested in another drag source's items, filtered or sorted
trees, and `Grid` or `Canvas` items panels as insertion flows.

Two Avalonia 12.2 issues are worked around or documented: a collection drop holds a `ListBox`'s
`AutoScrollToSelectedItem` off for the drop (a stale container after inserting before the selected item), and a `Reset`
on a large `ListBox` source restores its selection slowly ([Large lists](#large-lists)).

## Running the sample and the tests

The sample app (`samples/DragDropSample`, with `DragDropSample.Desktop` and `DragDropSample.Browser` heads) has a page
per scenario and doubles as the manual acceptance surface:

| Page | Shows |
|---|---|
| Single item | Slots with `ItemDragOperation` / `ItemDropOperation`, `SwapOnDrop`, drag handles, `RemoveOnDropOutside`, validation |
| Simple list | Reorder and move between lists, multi-selection, a hidden trash (`:dropavailable`), lifecycle commands and converters |
| ListBox | One pool feeding three teams by format, validation with messages, a code-built preview |
| Filtered | A filtered, sortable view over a collection, `ItemOrder="Sorted"`, `CreateCopy` |
| Layouts | Horizontal, wrapping and grid flows, gaps, right to left |
| Drop onto | Filing onto folders, a ranking that replaces and swaps, a fixed-size hotbar, a template preview, `:is(TopLevel):drag-app-message` |
| Large list | Up to 1M rows with timings, a live feed and bulk removal through `RemoveOriginals` |
| Tree ↔ list | Tree validation, hover expand, moves between a tree and a list |
| Tree ↔ tree | Moves between two trees |
| Tilemap | Slot operations on a control that draws its own cells |
| Image editor | Free placement with `ResolvePlacement`, files from Explorer, paste |
| Desktop | Files and text to and from other applications |

```powershell
dotnet build MonacoLabs.DragDrop.slnx
dotnet run --project samples/DragDropSample.Desktop
dotnet run --project samples/DragDropSample.Browser   # needs the wasm-tools workload
dotnet test --project MonacoLabs.DragDrop.Tests     # note --project, not a bare path
dotnet format MonacoLabs.DragDrop.slnx              # CI runs it with --verify-no-changes
```

The repo builds with the .NET 11 SDK. Tests use xUnit v3 with `Avalonia.Headless.XUnit` on the Microsoft Testing
Platform runner, which `global.json` selects, and drive Avalonia's real in-process drag with synthetic mouse input. `dotnet pack -c Release` in the library folder
produces the `.nupkg` and `.snupkg`.

The architecture is in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md), each feature's behavior and design decisions in the
[feature specs](docs/specs/dragdrop/index.md), and open work in [docs/BACKLOG.md](docs/BACKLOG.md).
