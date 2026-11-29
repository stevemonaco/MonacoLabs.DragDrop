# MonacoLabs.DragDrop

MVVM-friendly drag and drop for Avalonia 12. You attach drag and drop operations to controls in XAML and bind them to your view model. The library starts the drag, shows a preview and drop feedback, moves or copies the payloads, and removes moved items from their source.

- Single values (`ItemDragOperation` / `ItemDropOperation`), flat lists (`CollectionDragOperation` / `CollectionDropOperation`) and trees (`TreeDragOperation` / `TreeDropOperation`)
- Multi-selection drags, insertion lines, drag previews, auto-scroll and hover-expand in trees
- Formats decide which drags each target accepts: a drag offers its payloads in one or more formats, and a target takes only the formats it accepts
- Files and text from and to other applications (`platform:files`, `platform:text`)
- Custom validation by overriding `CanDrop`, with an error message shown on the target
- Surfaces that draw their own content, such as a tilemap or a canvas (`SlotDragOperation` / `SlotDropOperation`, placement previews)

![A tour of the sample app: lists, drops onto items, layouts, trees, a tilemap and an image editor](https://raw.githubusercontent.com/stevemonaco/MonacoLabs.DragDrop/main/Assets/samples.gif)

## Install

```
dotnet add package MonacoLabs.DragDrop
```

Requires .NET 10 and Avalonia 12.2 or later.

## Use

Move items between two lists, or reorder them within one:

```xml
<UserControl xmlns:dd="https://github.com/stevemonaco/MonacoLabs.DragDrop" ...>
    <ListBox ItemsSource="{Binding Inbox}" SelectionMode="Multiple">
        <dd:DragDrop.DragOperation>
            <dd:CollectionDragOperation Formats="message" SourceCollection="{Binding Inbox}" />
        </dd:DragDrop.DragOperation>
        <dd:DragDrop.DropOperation>
            <dd:CollectionDropOperation AcceptedFormats="message" TargetCollection="{Binding Inbox}" />
        </dd:DragDrop.DropOperation>
    </ListBox>
</UserControl>
```

Give a second `ListBox` the same operations, bound to another collection, and items move between the two. Hold Ctrl (Option on macOS) to copy instead, when the drag operation's `AllowedEffects` includes `Copy`. To handle drops in your view model instead, leave `TargetCollection` unset and bind `PayloadCommand`: it receives the payloads and the insertion index. On the drag side, `DragStartedCommand` and `DragEndedCommand` tell your view model what is dragged and how the drag ended. Each command has a parameter converter (`PayloadCommandParameterConverter`, ...) that turns the library's arguments into your view model's own types, so view models need no reference to Avalonia or this package.

## Status

This is a preview: the API may change before 1.0.

- **Supported controls:** `ListBox` and other `ItemsControl`s, `TreeView`, and any control for single values and slots. `DataGrid` and `ItemsRepeater` aren't `ItemsControl`s and aren't supported yet: a collection drag operation attached to one drags the grid's `DataContext`, not the row.
- **Trimming and NativeAOT:** compatible, with no trim or AOT warnings; CI runs real drags compiled with NativeAOT.
- **Platforms:** tested on Windows. The headless test suite also runs on Linux in CI, but real drags haven't been checked on Linux, and nothing has been run on macOS.

## Learn more

The [guide](https://github.com/stevemonaco/MonacoLabs.DragDrop/blob/main/GUIDE.md) is the complete manual: every feature with its API and examples. The [repository](https://github.com/stevemonaco/MonacoLabs.DragDrop) has a sample app that covers every operation, and the behavior specs.
