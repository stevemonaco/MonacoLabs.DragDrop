# MonacoLabs.DragDrop — Architecture

An MVVM-friendly drag-and-drop library for Avalonia 12, plus a sample app that exercises it. This document is the map: goals, the architecture, how it is tested, the project-wide decisions and the sample. What each feature does, and why, is in the [feature specs](specs/README.md). Work not done yet is in the [backlog](BACKLOG.md), and new work starts as a [change proposal](changes/README.md).

## 1. Goals and non-goals

**Goals**

- Drag and drop declared entirely in XAML, with view models that only expose properties, collections and commands. No drag-and-drop code in view models or code-behind.
- Correct move semantics between single values, flat lists and trees, within one control and between controls, including reordering and dragging a selection of several items.
- Validation that explains itself: a drop target can reject a drag and say why, in place.
- Exchange of files and text with other applications through the same mechanism as in-app drags.
- Styling hooks (pseudo-classes, themeable adorners) rather than hard-coded visuals.

**Non-goals**

- Cross-process in-app payloads. Only files and text leave the process.
- Touch-specific gestures, keyboard drags, and native OS drag images.
- Hierarchical controls other than `TreeView` (no `TreeDataGrid`).
- Item hosts that aren't `ItemsControl`s, such as `DataGrid` and `ItemsRepeater`, for now (DD-COLLECTION Non-goals).

## 2. Architecture

One package, `MonacoLabs.DragDrop` (`net10.0`, depends only on `Avalonia`). The spec index is [specs/dragdrop/index.md](specs/dragdrop/index.md).

### 2.1 Wiring

`DragDrop.DragOperation` and `DragDrop.DropOperation` attach an operation object to a control. An operation subscribes to the control's pointer or drag events and keeps per-control state, so each instance attaches to one control (DD-WIRING).

### 2.2 Drag → drop data flow

1. The drag source (DD-DRAG) tracks a press, waits for the threshold, resolves the payloads (the selection, for collection and tree sources) and starts Avalonia's `DoDragDropAsync` inside a drag session (DD-SESSION).
2. The `DataTransfer` holds one item per payload, each holding its payload once per format the drag offers, plus a `DragInfo` on the first (DD-TRANSFER). Platform formats add files or text (DD-PLATFORM).
3. The drop target (DD-DROP) runs one flow on every DragEnter and DragOver, for every kind of target: it decides whether the drag is meant for it, resolves what is under the pointer, validates it with `CanDrop`, shows its adorners (DD-ADORNERS) and reports an effect (DD-EFFECTS).
4. On drop, the same steps run, then the target's `Transfer` step assigns or inserts the payloads, the target calls the drag operation's `DropCompleted`, and runs `PayloadCommand`. The drag side removes its originals when the effect is Move.
5. Every target raises the same notifications, `OnDragEnter`, `OnDragOver`, `OnDragLeave` and `OnDrop`, after the library has done its work for the event.

### 2.3 Operations

| Drag | Drop | Spec |
|---|---|---|
| `ItemDragOperation` | `ItemDropOperation` | DD-ITEM: one value replaces another |
| `CollectionDragOperation` | `CollectionDropOperation` | DD-COLLECTION: insert into and remove from `IList`s |
| `TreeDragOperation` | `TreeDropOperation` | DD-TREE: per-node collections, three zones, subtree protection |

All derive from `DragOperationBase` / `DropOperationBase` in `MonacoLabs.DragDrop.Abstractions`. Both bases subscribe private event handlers and expose overridable steps and hooks: pointer hooks on the drag side, and on the drop side `IsDropTargetFor`, `CanDrop`, `GetDropEffect`, `CreateCopy`, `Transfer` and the four notifications. Consumers customize validation by subclassing a drop operation and overriding `CanDrop` (and, for trees and collections, reading `DropLocation`).

### 2.4 Source layout

| Folder | Content |
|---|---|
| `MonacoLabs.DragDrop/` | `DragDrop` attached properties, platform formats, assembly attributes |
| `Abstractions/` | Base operations and their interfaces |
| `Operations/` | Item, collection and tree operations |
| `Info/` | `DragInfo`, `DropInfo`, collection variants, `DropEventArgs`, `CollectionDropLocation`, `DropTargetOffset` |
| `Adorners/` | Drop adorners and the drag preview |
| `Internals/` | `DragSession`, `ThrowIf` |
| `samples/` | The sample app and its Desktop and Browser heads, and the NativeAOT smoke script (§5) |
| `MonacoLabs.DragDrop.AotProbe/` | A NativeAOT console app that runs real headless drags through the library's trim-sensitive paths |
| `tools/DemoRecorder/` | Records `Assets/samples.gif` from the sample, headlessly |
| `docs/` | This map, the specs, the backlog and change proposals |

## 3. Testing strategy

`MonacoLabs.DragDrop.Tests` is an xUnit v3 project on Avalonia's headless platform (`Avalonia.Headless.XUnit`, which pins `xunit.v3` to 3.2.2). CI runs it on Windows and Linux. Every spec requirement cites the tests that pin it in its `Tests:` line, or says why it has none.

**Layers.**

1. **Pure unit tests** (`[Fact]`/`[Theory]`) for the logic extracted into internal static helpers in `Internals/`: effect resolution, the collection removal index, the auto-scroll step, `ThrowIf` and the mapping from formats to data formats and pseudo-classes. They need no window.
2. **Headless component tests** (`[AvaloniaFact]`) for each operation, adorner and the drag session, inside a real `Window`. Drop targets get drag events raised on the window as if from another app (`SimulateDrag`); drag sources get synthetic mouse input.
3. **End-to-end tests**, where synthetic mouse input drags from a real source into a real target. Headless `DoDragDropAsync` is Avalonia's in-process drag driven by that input, so the real `DataTransfer`, drag session and `DropCompleted` run with nothing in the library replaced. A drag can be held between moves to look at it in flight.
4. **The NativeAOT probe** (`MonacoLabs.DragDrop.AotProbe`), the same kind of real headless drag compiled with NativeAOT, for the paths trimming can change: reorders through a reflected `Move`, removal from fixed-size lists of references and of values, a tree move and a single-value move. CI publishes it, fails on any trim or AOT warning, and runs it; its exit code is its failure count. The Desktop sample is published with NativeAOT in the same job, and `samples/aot-smoke.ps1` opens its every page on demand and on release.

**Test app.** `TestApp` adds the Fluent theme, without which `ListBox` and `TreeView` have no containers, and renders with Skia (`UseHeadlessDrawing = false`), so preview snapshots and the few pixel checks work.

**Conventions.**

- Test methods read as behaviors (`DroppingInTheTopHalfInsertsBeforeTheItem`) and are cited from the specs in the same change.
- Item templates use fixed sizes, so hover zones and indexes do not depend on the machine's fonts. This is what lets CI run on Linux.
- Headless `DispatcherTimer`s run on the real clock, so timer tests (hover expand, auto-scroll, the adorner fade) are async and use short intervals. A tick that is already due also fires from `RunJobs`, so a synchronous test that starts a timer by accident sees a number of ticks that depends on machine speed; such tests turn the timer's feature off (`AutoScrollMargin = 0`).
- Adorners are tested through pseudo-classes, `IsAttached` and visibility. Pixels are read only where nothing else shows the behavior: whether the insertion line draws at all, its thickness and marker, and that it is not clipped.
- The helpers live in `Infrastructure/`; CLAUDE.md lists them.

**Manual checks.** Behavior that needs the real OS stays manual: OLE drags with Explorer and other apps, drops outside the window on Win32, and render scaling above 100%. Each is a `manual —` requirement in its spec and a line in the backlog's manual checks. The headless drag does not reproduce Win32's DragLeave-instead-of-Drop after a None DragOver, so the tests assert the non-None effect that prevents it (DD-SESSION-010).

**Decisions.**

- **xUnit v3 with `Avalonia.Headless.XUnit`, pinned to `xunit.v3` 3.2.2.** `Avalonia.Headless.XUnit` 12.2 is built on xUnit v3 3.2.2, so `[AvaloniaFact]` runs each test on the headless UI thread with no custom fixture. On `xunit.v3` 4.x every `[AvaloniaFact]` fails discovery with a `MissingMethodException`. Revisit when `Avalonia.Headless.XUnit` ships against 4.x. Rejected: NUnit with `Avalonia.Headless.NUnit` (no advantage); a hand-rolled dispatcher fixture.
- **Microsoft Testing Platform runner.** xUnit v3 test projects are executables that support it natively, and `global.json` selects it for `dotnet test`. `global.json` pins a 10.0 SDK with `rollForward: latestMajor`, so CI uses 10.0 and newer local SDKs still work. Rejected: VSTest (`Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio`), kept only as a fallback if an IDE cannot discover the tests.
- **Tests drive the real platform drag.** The headless platform registers Avalonia's in-process drag source, so `DoDragDropAsync` runs as in production, driven by synthetic mouse input, and delivers the real `DataTransfer` and allowed effects. It completes only on release or Escape, so the helpers always release the mouse. It does not reproduce two Win32 behaviors: DragLeave instead of Drop after a None DragOver, and a drop handler's exception surfacing as a `COMException`; a failing drag is simulated by overriding `DoDragDrop`. Rejected: an internal hook replacing `DoDragDropAsync`, which would leave the in-process path untested.
- **`SimulateDrag` reads the reported effect from `RouteFinished`.** The headless `TopLevel.DragDrop` extension hit-tests and routes like the platform but returns nothing, so the effect is read after every handler has run, the drag session's window handlers included.
- **Timers run on the real clock, only while the dispatcher waits.** `Dispatcher.UIThread.RunJobs()` never runs `DispatcherTimer`s; they fire when a test awaits. `PumpUntil` is async, and timer tests use short intervals.
- **Real Skia rendering.** `UseHeadlessDrawing = false`, so preview snapshots and pixel checks work. Rejected: headless drawing stubs, which make the preview tests impossible.
- **Pure logic is extracted, not mocked.** Effect resolution, the removal index and the auto-scroll step are internal static helpers the operations call, so their many cases run without a window. Rejected: mocking `DragEventArgs` (Avalonia types are not designed for it).
- **Plain xUnit `Assert`.** Rejected: FluentAssertions (commercial license since v8) and Shouldly (an extra dependency for little gain).
- **No spec-format tests.** AI agents maintain the specs and read past small format drift, so tests enforcing the spec schema cost more in friction than they return. Cited tests are still checked when specs change. Rejected: a `SpecTests` class, built and removed.
- **CI runs on Windows and Linux.** Fixed-size item templates remove the font dependence that keeps many Avalonia suites Windows-only. CI runs on pushes to `main`, pull requests and manual runs, skips Markdown-only changes, and packs nothing yet. The Windows leg also checks formatting (`dotnet format --verify-no-changes`) and uploads a Cobertura coverage report, with no threshold until a few reports have set a baseline.

## 4. Project-wide decisions

- **MVVM first.** View models expose collections, properties and `ICommand`s, and never reference controls or drag events. Validation that needs domain knowledge lives in a `CanDrop` override in the view layer (the sample's `CustomDragDrop` operations), not in the view model.
- **Bindings on operations use the host control's DataContext.** Operations are `AvaloniaObject`s with no `DataContext`. Avalonia anchors bindings on non-control targets to the nearest parent control in XAML, so a plain `{Binding Items}` works. Reason: making operations `StyledElement`s would put them in the logical tree for no benefit. Avoid `#root.DataContext…` paths: named-element bindings on non-`ILogical` targets log "Value is null" until the view's `DataContext` is set, which `ViewLocator` only does after construction.
- **View models can keep library types out.** Every command the library runs (`PayloadCommand`, `DragStartedCommand`, `DragEndedCommand`) has a `…CommandParameterConverter`, an `IValueConverter` that turns the library's args into whatever the view model's command takes; returning `BindingOperations.DoNothing` means the command doesn't apply. Agreed 2026-11-29 (drag-lifecycle-commands). Reason: the args carry Avalonia types (`Point`, `DragDropEffects`, controls), and a view model project shouldn't need to reference Avalonia or this library; the converter lives in the view layer, which references both, and the view model defines its own types. It is the familiar XAML pattern (Xaml.Behaviors' `InvokeCommandAction.InputConverter`), and without a converter commands receive the args as before. Rejected: wrapping the view model's command in an adapter through a binding converter (works, but every app writes the same adapter); parameter types without Avalonia types (a breaking redesign of `DropEventArgs`, and view models would still reference the library, so they would need a UI-neutral assembly); a `ConverterParameter` beside each converter (no need yet; it can be added).
- **Formats, not types, select drop targets.** See DD-TRANSFER, "Formats select targets, not payload types".
- **The drag side removes.** See DD-COLLECTION, "The drag side removes the payload".
- **Never report Move for platform data.** See DD-EFFECTS, "Platform data is always copied or linked".
- **Visual feedback is styleable.** The library sets pseudo-classes on the controls involved (`:dropover`, `:dropbefore`, `:dropafter`, `:dropinside` and the physical `:droptop`, `:dropbottom`, `:dropleft`, `:dropright`, `:dragging`, `:dragactive` and a `:drag-<format>` per format on the source's window, `:dropavailable` on every target the drag is meant for, and `:error`, `:nodrop`, `:copy`, `:remove` on adorners) and takes its default adorner looks from control themes, so app styles override them.
- **Avalonia property registrations live in `*.props.cs` partial files** next to the logic file.
- **Most public types use the root `MonacoLabs.DragDrop` namespace regardless of folder.** The exception is `MonacoLabs.DragDrop.Abstractions`. The XML namespace maps only the root namespace.
- **Guard clauses use `ThrowIf`** (`Internals/ThrowIf.cs`).
- **Package versions are central** in `Directory.Packages.props`.
- **Packaging.** Only `MonacoLabs.DragDrop` packs; the sample and tests set `IsPackable` to false. The package carries the XML documentation file, `docs/PACKAGE.md` as its README (absolute image URLs, since nuget.org can't resolve repo-relative ones), an MIT license expression, and a `.snupkg` with Source Link. `ContinuousIntegrationBuild` is on under GitHub Actions, so CI builds are deterministic. CS1591 stays suppressed (agreed 2026-11-26, revisit before 1.0): public types and members get a summary, but self-evident constructors and `*Property` fields don't, per the comment rules. The public API is recorded by `Microsoft.CodeAnalysis.PublicApiAnalyzers` in `PublicAPI.Unshipped.txt`, so every API change shows up in review as a diff to that file; CI fails on a change the file doesn't record (RS0016/RS0017 as errors under `ContinuousIntegrationBuild`). The entries move to `PublicAPI.Shipped.txt` at 1.0.0. The first version is 0.7.0-preview1; 1.0.0 follows once the open proposals have landed.
- **Releases are tag-triggered, approval-gated and keyless.** To release, set `Version` in the csproj, give `CHANGELOG.md` a section for it, and push a `v<version>` tag: `release.yml` runs CI, packs, checks that the tag matches the package version, waits for approval in the `nuget` environment, pushes through nuget.org Trusted Publishing (OIDC, via `NuGet/login`), and creates the GitHub release from the changelog section, marked prerelease when the version has a suffix. A manual run packs and checks without publishing. Reason: the tag ties a package to a commit, the approval keeps a human on every push, and no API key exists to leak or rotate. Rejected: pushing from a laptop (not reproducible, key on disk); publishing on every merge to `main` (a preview is a decision, not a side effect).
- **The library is trim- and NativeAOT-compatible** (`IsAotCompatible`). Its two reflection lookups suppress their warnings with a fallback that keeps the result (DD-COLLECTION, "`Move` is found by its signature"). Reason: Avalonia apps increasingly ship NativeAOT, and annotations can't reach a collection known only as an `IList`.
- **Sample binaries ship from `samples.yml`, separate from the package release.** On demand, and called by `release.yml` after the nuget.org push, it publishes the Desktop head for Windows x64 with NativeAOT, opens every page with `samples/aot-smoke.ps1`, and attaches the zip to the GitHub release; and it publishes the Browser head with WASM AOT and deploys it to GitHub Pages (on a release, or a manual run with `deploy-pages`). Reason: a failing sample must not block or half-finish a package release, and a release created with `github.token` raises no `release` event to trigger on. Rejected for now: Linux and macOS builds (real drags never checked there; unsigned macOS downloads are quarantined).
- **The samples target `net11.0` while the library stays on `net10.0`, and the repo builds with the .NET 11 SDK** (`global.json`); CI also installs the .NET 10 runtime for the tests and the probe. Reason: Avalonia 12.2's `net11.0-browser` assets are the ones built for .NET 11's WebAssembly toolchain, and a sample consuming the `net10.0` package from a newer runtime is how outside apps use it. Rejected: a `net10.0-browser` head (needs the separate `wasm-tools-net10` workload).

## 5. Sample

`samples/DragDropSample` is a page-per-feature demo, and the only consumer of the library so far. It is a `net11.0` library holding `App`, the shell (`MainView`, wrapped by `MainWindow` on desktop) and every page; `samples/DragDropSample.Desktop` and `samples/DragDropSample.Browser` are its heads.

| Page | Exercises |
|---|---|
| `SingleItemPage` | DD-ITEM: menu (Copy only) → order slots, slot ↔ slot with `SwapOnDrop`, drag handles, `RemoveOnDropOutside`, validation messages |
| `SimpleCollectionPage` | DD-COLLECTION: two lists with Move and Copy, selection drags; DD-DROP: a hidden trash that shows itself through `:dropavailable`, so only GUID drags reveal it, a command-only target (`TrashDropOperation`) whose command accepts only a Move; DD-DRAG: a status line bound to each list's `IsDragging` with `OneWayToSource`, with the dragged count from `DragStartedCommand` and the outcome from `DragEndedCommand`; `DragStatusConverters` turn every command's args into the view model's own types (`int`, `DragOutcome`), and the trash's converter returns `DoNothing` for a copy |
| `ListBoxPage` | DD-COLLECTION: one source feeding three targets through formats, domain validation of every dragged worker (`WorkerDropOperation`); DD-SESSION: a summary preview built in code (`WorkerDragOperation` overrides `CreateDragPreview`); DD-DROP: the teams style `:dropavailable`, so they light up when a worker is picked up |
| `FilteredCollectionPage` | DD-COLLECTION: a filtered, optionally sorted view over a backing list (display-index mapping, `ItemOrder="Sorted"`), a plain list on the other side, `CreateCopy` (`TaskDropOperation`) |
| `LargeCollectionPage` | DD-COLLECTION at scale: up to 1M rows through an incrementally updated filtered, sortable view, the library's time per part of a drag (`TimedCollectionDragOperation`, `TimedCollectionDropOperation`), a Live feed inserting rows during drags, and Bulk removal through `RemoveOriginals` |
| `LayoutsPage` | DD-COLLECTION, DD-ADORNERS: item flows inferred from the items panel (a horizontal filmstrip that auto-scrolls sideways, a spaced `WrapPanel` photo grid, a 4-column `UniformGrid` home screen), drops in the gaps, a right-to-left toggle |
| `DropOntoPage` | DD-COLLECTION: drops onto items. Mail triage files inbox messages onto folders (`Onto` + `Command`, a `CanDrop` override rejecting Sent and a folder the messages are already in); a top 5 ranking replaces and swaps (`InsertOrOnto` + `Replace`, `SwapOnDrop` on both lists, a `CanDrop` override refusing inserts once full); a loadout swaps gear between a fixed-size hotbar (`SlotCollection`), an inventory list and an equipped slot; DD-SESSION: messages drag a compact card from a `DragPreviewTemplate`, held at its center by `DragPreviewGrabPoint`, and a hint shows under `Window:drag-app-message` |
| `TreeViewPage` | DD-TREE: tree ↔ flat list, node rules (`NodeDropOperation`), selection drags |
| `TreeToTreePage` | DD-TREE: two trees, selection drags |
| `TilemapPage` | DD-SURFACE: a level editor whose `TileMapView` draws a 16×12 map itself, with no control per cell; a palette (a 1×7 map whose drag allows only Copy) paints cells, the level moves tiles (`SwapOnDrop`, Ctrl copies) and erases one dropped off it (`RemoveOnDropOutside`), `TileDropOperation.CanDropAt` rejects buildings on water, and the level's `DraggedSlot` binds one way to source so the map fades the cell a drag came from |
| `ImageEditorPage` | DD-DROP, DD-SESSION: free placement. A pasted image (Ctrl+V or Paste, reading `TryGetBitmapAsync` in the view's code-behind; four sample images drawn in code, each a chip that drags it onto the canvas (`SampleDragOperation` previews the image itself, held at its center) with a Copy button that puts it on the clipboard with `SetBitmapAsync`) or an image file dropped from another app at the pointer (`platform:files` and `DropEventArgs.Position`) becomes a floating layer; dragging it, or a sample, shows the placement preview (`CanvasDropOperation.ResolvePlacement` snaps to an 8 px grid and clamps to the canvas; its `OnResolveHover` notes a dragged sample, so a sample is placed centered at its own size), the drop command moves it to the same spot from `Position - GrabOffset`, and Apply draws it into the picture. The layer's `LayerDragOperation` is an empty `DragOperationBase` subclass, so a Move removes nothing |
| `DesktopPage` | DD-PLATFORM: files and text with other applications (several at once from a selection), image validation (`ImageDropOperation`) |

Decisions:

- **Namespaces are not folder-based.** Views use `DragDropSample.Views` and view models `DragDropSample.ViewModels`. Custom operations use `DragDropSample.CustomDragDrop`.
- **The sample is NativeAOT-clean, and a NativeAOT build is what ships.** Pages map to their views through explicit `DataTemplate`s in `App.axaml`, bindings are compiled (`x:DataType` everywhere, no `ReflectionBinding`), and demo data comes from Bogus's plain `Faker`, not `Faker<T>`. Reason: the sample is how users check the library under NativeAOT, and a 25 MB native exe beats a 100 MB self-contained one. Rejected: a reflection-based view locator (trimming removes the views it finds by name).
- **Window-level styles select `:is(TopLevel)`.** The library sets `:dragactive` and `:drag-<format>` on the source's top level, which in the browser isn't a `Window`.
- **The Desktop head opens a page by slug** (`--page <slug>`, the lowercased title, and `--list-pages`), and Release builds log warnings to stderr, so `samples/aot-smoke.ps1` can open every page of a native build and fail on an exception or a binding error.
- **CommunityToolkit.Mvvm** with partial-property `[ObservableProperty]` and `[RelayCommand]`.
- **Clipboard handling stays in the sample.** The Image editor reads and writes bitmaps with Avalonia's clipboard API in its view's code-behind (agreed 2026-11-29, custom-surfaces). Reason: clipboard handling isn't drag and drop; the library's part is placing what arrives, whether pasted, dropped from another app or dragged within the canvas.
- **Both custom-surface pages ship.** Tilemap exercises discrete slots (DD-SURFACE) and Image editor continuous placement (DD-DROP-048, DD-SESSION-029). Reason: either alone would leave one half unproven.
- **Debug builds include Avalonia DevTools** (`WithDeveloperTools()`), so the DevTools MCP can inspect adorners and pseudo-classes in the running sample.
