# MonacoLabs.DragDrop

MVVM-friendly drag and drop for [Avalonia](https://avaloniaui.net) 12. Attach a drag operation and a drop operation to your controls in XAML, bind them to your view model, and the library handles the rest. It starts the drag, shows a preview and drop feedback, moves or copies the payloads, and removes moved items from their source.

![A tour of the sample app: lists, drops onto items, layouts, trees, a tilemap and an image editor](Assets/samples.gif)

**The full manual is [GUIDE.md](GUIDE.md)**: every feature with its API and examples, in one file. AI assistants can start from [llms.txt](llms.txt).

## Features

- **Single values, lists and trees:** `ItemDragOperation` / `ItemDropOperation`, `CollectionDragOperation` / `CollectionDropOperation` and `TreeDragOperation` / `TreeDropOperation`.
- **Multi-selection drags** from a `ListBox` or `TreeView`, kept in the control's order.
- **Drops onto items:** a target can take drops onto its items as well as between them, handing them to a command (filing mail into a folder) or replacing the item, with `SwapOnDrop` putting the replaced item back where the dragged one came from.
- **Layouts:** horizontal, wrapping and grid panels, inferred from the items panel, and right-to-left.
- **Feedback:** a snapshot or templated preview that follows the pointer, a highlight over the target, an insertion line between items, auto-scroll near the edges, and hover-to-expand in trees.
- **Surfaces that draw their own content:** slot operations (`SlotDragOperation` / `SlotDropOperation`) for cells of a tilemap or a grid, and placement previews for free positioning on a canvas.
- **View model friendly:** `PayloadCommand`, `DragStartedCommand` and `DragEndedCommand`, each with a parameter converter that turns the library's arguments into your own types, and a bindable `IsDragging`.
- **Formats:** a drag offers its payloads in formats and each target accepts some of them, so one source can feed several targets and each target takes only what it understands.
- **Move, copy and link:** effects follow the modifier keys (Ctrl or Option copies, Shift moves), with a `CreateCopy` hook for real copies.
- **Filtered and sorted lists:** drops land next to the item you point at in the underlying collection, and `ItemOrder="Sorted"` makes a target append to a list that sorts itself.
- **Other applications:** drag files and text in from your file manager or browser, and out to other apps (`platform:files`, `platform:text`).
- **Validation:** override `CanDrop` and return `Reject("why")` to show a message on the target, or let `PayloadCommand.CanExecute` refuse a drop as the pointer reaches it.
- **Styleable:** pseudo-classes on the controls involved, and adorners whose looks come from control themes.

## AI Disclaimer

This library, API structure, and usability ideas were originally hand-written. After painful experiences with every drag-and-drop API I've ever tried, I wanted an easy-to-use system for Avalonia. The formats (previously called interaction IDs) are especially important in reducing complexity.

Some tree <-> tree transfer work, multiple item transfers, drag visuals, bug cleanup, and refactorings were AI-assisted to help bring this project to the finish line.

## Install

```
dotnet add package MonacoLabs.DragDrop
```

Requires .NET 10 and Avalonia 12.2 or later.

## Quick start

Reorder a list, or move items between two lists that share a format:

```xml
<UserControl xmlns:dd="https://github.com/stevemonaco/MonacoLabs.DragDrop" ...>
    <ListBox ItemsSource="{Binding Inbox}" SelectionMode="Multiple">
        <dd:DragDrop.DragOperation>
            <dd:CollectionDragOperation AllowedEffects="Move,Copy" Formats="message" SourceCollection="{Binding Inbox}" />
        </dd:DragDrop.DragOperation>
        <dd:DragDrop.DropOperation>
            <dd:CollectionDropOperation AcceptedFormats="message" TargetCollection="{Binding Inbox}" />
        </dd:DragDrop.DropOperation>
    </ListBox>
</UserControl>
```

- `SourceCollection` is where the drag side removes a moved item from. `TargetCollection` is where the drop side inserts it.
- To handle drops in your view model instead, leave `TargetCollection` unset and bind `PayloadCommand`. It receives a `DropEventArgs` with the payloads, the insertion location, the effect and the pointer position.
- For a single slot, use `ItemDragOperation` with a TwoWay `Payload` binding and `ItemDropOperation` with `PayloadTarget`. A move clears the source slot, or swaps the two values with `SwapOnDrop`.
## Validation

Subclass a drop operation and override `CanDrop`. A rejected drag shows the target in its error state with your message:

```csharp
public class TeamDropOperation : CollectionDropOperation
{
    protected override bool CanDrop(DragEventArgs e)
    {
        if (!TryGetPayloads<WorkerViewModel>(e, out var workers))
            return false;

        if (workers.Any(x => x.IsOnLeave))
            return Reject("Someone in the selection is on leave");

        return true;
    }
}
```

On collection and tree targets, `DropLocation` says where the payloads would land (collection, index and parent), and `CanDropAtLocation` runs before `CanDrop` for structural checks.

## Styling

| Pseudo-class | Set on |
|---|---|
| `:dropover` | The drop target and the hovered item container |
| `:dropbefore`, `:dropafter`, `:dropinside` | The hovered item container, by where the drop lands |
| `:droptop`, `:dropbottom` / `:dropleft`, `:dropright` | The hovered item container, by the side of a before or after drop on screen, in vertical / horizontal layouts |
| `:dropavailable` | Every drop target the running drag is meant for, in any window, from the moment the drag starts |
| `:dragging` | Every dragged item container, or the drag source control (slot drags set none; they report `DraggedSlot`) |
| `:dragactive` | The drag source's window while any drag runs |
| `:drag-<format>` | The drag source's window, once per format the drag offers (`app:message` gives `:drag-app-message`) |
| `:error` | Drop adorners while the drag is rejected |
| `:outline`, `:hidden` | `DropHighlightAdorner` with `Kind` `Border` / `None` |
| `:nodrop`, `:copy`, `:remove` | The drag preview, by what releasing there would do |
| `:multiple` | The drag preview when the drag carries several payloads |

Replace an adorner by setting `DropAdorner` or `ItemDropAdorner` on the drop operation, or restyle `DropHighlightAdorner` and `DropInsertionAdorner` from your own styles.

## Samples

The sample app has a page for each scenario. Each page's code is in its own folder under [`samples/DragDropSample/`](samples/DragDropSample), and custom operations show how far subclassing goes. It runs on the desktop and, compiled to WebAssembly, [in the browser](https://stevemonaco.github.io/MonacoLabs.DragDrop/) (published with each release); each release also attaches a NativeAOT Windows build.

```powershell
dotnet run --project samples/DragDropSample.Desktop
dotnet run --project samples/DragDropSample.Browser   # needs the wasm-tools workload
```

| Page | What it shows |
|---|---|
| Single item | A menu whose cards copy into a guest's order slots; slots move or swap with `SwapOnDrop`, are dragged by a grip (`RequiresDragHandle`), and empty when dropped outside (`RemoveOnDropOutside`) |
| Simple list | Reorder and move between two lists, Ctrl to copy, multi-selection; a trash that appears only while a drag that it accepts runs (`:dropavailable`); a status line fed by `IsDragging` and the drag lifecycle commands |
| ListBox | One list feeding three teams through formats, each validating every dragged worker in `CanDrop` with a message; a summary preview built in code |
| Filtered | A filtered, sortable view over a list: drops land beside the item you point at in the underlying list, and `ItemOrder="Sorted"` appends; `CreateCopy` for real copies |
| Large list | Up to a million rows with the library's time per drag, a live feed inserting rows during drags, and bulk removal through `RemoveOriginals` |
| Layouts | A horizontal filmstrip that auto-scrolls, a wrapping photo grid and a home-screen grid, flows inferred from the items panel, with a right-to-left toggle |
| Drop onto | Mail filed onto folders (`DropMode="Onto"` with a command), a top 5 that replaces and swaps (`InsertOrOnto`, `Replace`), and gear swapping between a fixed-size hotbar, an inventory and an equipped slot; a `DragPreviewTemplate` card and a hint styled under `:is(TopLevel):drag-app-message` |
| Tree ↔ list | Nodes between a `TreeView` and a flat list, with node rules in a `CanDrop` override |
| Tree ↔ tree | Two trees, hover-to-expand, and no drops into a node's own subtree |
| Tilemap | A level editor whose map draws its own cells, through slot operations: paint from a palette, move and swap tiles, erase by dropping off the map, and no buildings on water |
| Image editor | Free placement: samples, pasted images and dropped image files float above the picture, with a preview snapped to an 8 px grid (`ResolvePlacement`) |
| Desktop | Files and text to and from other applications (`platform:files`, `platform:text`), with image validation |

The animation above is recorded headlessly from the real sample by `dotnet run --project tools/DemoRecorder`, which needs `ffmpeg` on the `PATH` and rewrites `Assets/samples.gif`.

## Building and contributing

```powershell
dotnet build MonacoLabs.DragDrop.slnx
dotnet test --project MonacoLabs.DragDrop.Tests
dotnet format MonacoLabs.DragDrop.slnx
```

The repo builds with the .NET 11 SDK; the library and tests target .NET 10 and the samples .NET 11. The tests run headless (xUnit v3 with `Avalonia.Headless`), and CI runs them on Windows and Linux, and runs real drags compiled with NativeAOT (`MonacoLabs.DragDrop.AotProbe`). Behavior is specified in [`docs/specs/dragdrop/`](docs/specs/dragdrop/index.md), one spec per feature with each requirement citing its tests; read the relevant spec before changing behavior. [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) covers the overall design, [`docs/BACKLOG.md`](docs/BACKLOG.md) lists open work, and new designs start as proposals in [`docs/changes/`](docs/changes/README.md).

## License

[MIT](LICENSE.txt)
