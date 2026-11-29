---
id: DD-DRAG
title: Drag source
package: MonacoLabs.DragDrop
namespaces:
  - MonacoLabs.DragDrop.Abstractions
sources:
  - MonacoLabs.DragDrop/Abstractions/DragOperationBase.cs
  - MonacoLabs.DragDrop/Abstractions/DragOperationBase.props.cs
types:
  - DragOperationBase
tests:
  - DragGestureTests
  - CollectionDragTests
  - EndToEndTests
  - DragSessionTests
  - PlatformDropTests
depends:
  - DD-WIRING
  - DD-TRANSFER
  - DD-SESSION
---

# Drag source

## Purpose

`DragOperationBase` turns pointer input on its attached control into an Avalonia drag-and-drop operation: it decides which presses may start a drag, waits for the pointer to pass a threshold, resolves the payloads and builds the data transfer (DD-TRANSFER), runs the drag inside a drag session (DD-SESSION, which also sets a `:drag-` pseudo-class per interaction id on its window) and, when the drop side reports back, removes the payloads from their source through `DropCompleted`. The base drags one payload; the collection and tree drag operations drag a selection. The single-value, collection and tree drag operations (DD-ITEM, DD-COLLECTION, DD-TREE) specialize it. Also specifies how `DragDrop.IsDragHandle` and `DragDrop.IgnoresPress` (DD-WIRING) restrict presses.

## Requirements

### Subscribing

- **DD-DRAG-001** — When attached, the drag source shall handle the control's pointer pressed, moved and released events with the strategy in `Routing`, including handled events when `HandledEventsToo` is true, and its pointer capture lost event.
  - Tests: `DragGestureTests.RoutingDecidesWhetherAPressAChildHandlesStartsADrag`, `DragGestureTests.LosingCaptureEndsTheTrackedPress`
- **DD-DRAG-002** — When detached, the drag source shall remove those handlers.
  - Tests: `DragGestureTests.DetachingStopsTheSourceFromStartingDrags`
- **DD-DRAG-003** (inherited) — When `Routing` and `HandledEventsToo` are not set, the drag source shall use bubbling routing and ignore handled events.
  - Tests: `DragGestureTests.ByDefaultTheSourceBubblesAndIgnoresHandledPresses`, `DragGestureTests.RoutingDecidesWhetherAPressAChildHandlesStartsADrag`
- **DD-DRAG-025** — When `Routing` or `HandledEventsToo` is set while the operation is attached, the drag source shall throw `InvalidOperationException`.
  - Tests: `DragGestureTests.SettingRoutingWhileAttachedThrows`, `DragGestureTests.RoutingCanBeSetWhileDetached`

### Tracking a press

- **DD-DRAG-004** — When the left button is pressed on the attached control, the drag source shall track the press as a possible drag, unless one of DD-DRAG-005 to DD-DRAG-008 applies.
  - Tests: `DragGestureTests.ALeftPressIsTrackedAndMarkedHandled`
- **DD-DRAG-005** — While `CanDrag` is false, the drag source shall not track presses.
  - Tests: `DragGestureTests.WhileCanDragIsFalsePressesAreNotTracked`
- **DD-DRAG-006** — Walking from the pressed element up to the attached control, the drag source shall let the first element that decides choose whether the press is ignored, and shall not track an ignored press. An element decides when `DragDrop.IgnoresPress` is set on it (true ignores, false allows), or else when `IsIgnoredPressSource` is true for it (ignores). By default `IsIgnoredPressSource` is true for a `ScrollBar`, `Button`, `TextBox` or `Thumb`.
  - Tests: `DragGestureTests.AStyleCanIgnorePressesOnAControlType`, `DragGestureTests.IgnoresPressFalseLetsAnIgnoredControlStartDrags`, `DragGestureTests.TheElementNearestThePressDecides`, `DragGestureTests.PressesInsideATextBoxDoNotStartDrags`, `DragGestureTests.PressesOnASliderThumbDoNotStartDrags`, `DragGestureTests.ATextBoxInASelectedRowReceivesItsPress`, `DragGestureTests.OverridingIsIgnoredPressSourceAddsControls`, `DragGestureTests.ADragHandleInsideAButtonDoesNotStartADrag`
- **DD-DRAG-007** — When `RequiresDragHandle` is true and neither the pressed element nor any ancestor up to the attached control has `DragDrop.IsDragHandle` set to true, the drag source shall not track the press.
  - Tests: `DragGestureTests.WithRequiresDragHandleOnlyPressesInsideAHandleAreTracked`, `DragGestureTests.ADragHandleInsideAButtonDoesNotStartADrag`
- **DD-DRAG-008** — When a press other than the left button arrives, the drag source shall ignore it.
  - Tests: `DragGestureTests.ARightPressIsIgnored`
- **DD-DRAG-009** — When the drag source tracks a press, it shall mark the press handled unless the nearest `ISelectable` at or above the pressed element (up to the attached control) is unselected, so an unselected item selects itself in the same gesture and an existing multiple selection survives a press on a selected item.
  - Tests: `DragGestureTests.ALeftPressIsTrackedAndMarkedHandled`, `CollectionDragTests.PressingAnUnselectedItemSelectsItInTheSameGesture`, `CollectionDragTests.PressingASelectedItemKeepsTheMultipleSelection`
- **DD-DRAG-010** — When the pointer is released, the drag source shall stop tracking the press.
  - Tests: `DragGestureTests.ReleasingStopsTrackingThePress`
- **DD-DRAG-028** — When the pointer moves while a press is tracked but the left button is no longer pressed, the drag source shall stop tracking the press and not start a drag.
  - Tests: `DragGestureTests.AMoveWithoutTheButtonPressedDoesNotStartADrag`
- **DD-DRAG-029** — When the pointer capture leaves the attached control and its descendants while a press is tracked, the drag source shall stop tracking the press.
  - Tests: `DragGestureTests.LosingCaptureEndsTheTrackedPress`

### Starting a drag

- **DD-DRAG-011** — While a press is tracked, when the pointer moves at least `DragThreshold` DIPs (Euclidean distance) from the press position, the drag source shall start a drag.
  - Tests: `DragGestureTests.MovingPastTheThresholdStartsADrag`
- **DD-DRAG-012** — While the pointer is within `DragThreshold` of the press position, the drag source shall not start a drag.
  - Tests: `DragGestureTests.MovingWithinTheThresholdDoesNotStartADrag`
- **DD-DRAG-013** — When a drag starts, the drag source shall stop tracking the press before the drag runs, so moves during the drag do not start another.
  - Tests: `DragGestureTests.ADragDoesNotStartTwiceFromOnePress`
- **DD-DRAG-014** — The drag source shall start the platform drag with the stored press event, not the move that crossed the threshold.
  - Tests: `DragGestureTests.ThePlatformDragStartsWithThePressNotTheMove`
- **DD-DRAG-015** — The drag source shall offer `AllowedEffects` to the platform drag.
  - Tests: `DragGestureTests.TheSourceOffersItsAllowedEffects`
- **DD-DRAG-026** — The drag source's moved handler shall await `OnPointerMoved`, so an override can await before calling the base and the drag still starts.
  - Tests: `DragGestureTests.AnOnPointerMovedOverrideCanAwaitBeforeCallingTheBase`
- **DD-DRAG-030** — When the platform drag, or an `OnPointerMoved` override, throws, the drag source shall log the exception at Error level under the `DragDrop` log area, stop tracking the press, and not let the exception reach the application.
  - Tests: `DragGestureTests.AThrowingPlatformDragIsLoggedAndResetsState`, `DragGestureTests.AThrowingOnPointerMovedOverrideIsLogged`
- **DD-DRAG-031** — After logging a drag failure (DD-DRAG-030), the drag source shall raise `DragFailed` with itself as the sender and the exception in `DragFailedEventArgs.Exception`. It shall not raise `DragFailed` for a drag that ends without an exception.
  - Tests: `DragGestureTests.AFailedDragRaisesDragFailedWithTheException`, `DragGestureTests.ASuccessfulDragDoesNotRaiseDragFailed`

### Drag state and events

- **DD-DRAG-032** — `IsDragging` shall be true from just before the drag source runs `DoDragDrop` until it returns or throws, and false otherwise, and it shall notify bindings, including `OneWayToSource` ones, of each change.
  - Tests: `DragGestureTests.IsDraggingIsTrueOnlyWhileTheDragRuns`
- **DD-DRAG-033** — When a drag starts, the drag source shall raise `DragStarted` with the drag's `DragInfo` after its payloads resolve and `IsDragging` turns true, and before the platform drag begins. When that drag ends, whatever the outcome, it shall raise `DragEnded` with the same `DragInfo` after `IsDragging` turns false. Both have the drag source as the sender.
  - Tests: `DragGestureTests.DragStartedAndDragEndedBracketTheDrag`
- **DD-DRAG-034** — `DragEndedEventArgs` shall carry the effect the platform drag returned, whether the drag was dropped outside any target (DD-DRAG-021), and the exception that failed the drag, or null when it didn't fail.
  - Tests: `DragGestureTests.DragEndedReportsTheEffectAndDropsOutside`, `DragGestureTests.AFailedDragRaisesDragFailedThenDragEnded`
- **DD-DRAG-035** — When the drag fails (DD-DRAG-030), the drag source shall raise `DragFailed` and then `DragEnded`, with effect None, not dropped outside, and the exception `DragFailed` carried.
  - Tests: `DragGestureTests.AFailedDragRaisesDragFailedThenDragEnded`, `DragGestureTests.AFailedDragRunsDragEndedCommandWithTheException`
- **DD-DRAG-037** — When a drag starts, after raising `DragStarted`, the drag source shall execute `DragStartedCommand` with the same `DragStartedEventArgs` when the command is set and `CanExecute` returns true for them; otherwise it shall not execute it, and the drag shall start either way.
  - Tests: `DragGestureTests.DragStartedCommandRunsWithTheStartedArgsAfterTheEvent`, `DragGestureTests.ACommandThatCannotExecuteDoesNotRunAndTheDragStillStarts`
- **DD-DRAG-038** — When that drag ends, after raising `DragEnded`, the drag source shall execute `DragEndedCommand` with the same `DragEndedEventArgs` when the command is set and `CanExecute` returns true for them, on every outcome, failures included (DD-DRAG-035).
  - Tests: `DragGestureTests.DragEndedCommandRunsWithTheEndedArgsAfterTheEvent`, `DragGestureTests.ACommandThatCannotExecuteDoesNotRunAndTheDragStillStarts`, `DragGestureTests.AFailedDragRunsDragEndedCommandWithTheException`, `DragGestureTests.AThrowingDragStartedCommandFailsTheDrag`
- **DD-DRAG-040** — When `DragStartedCommandParameterConverter` or `DragEndedCommandParameterConverter` is set, the drag source shall pass the event's args through it once, give the result to both `CanExecute` and `Execute` of the matching command, and not execute the command when the result is `BindingOperations.DoNothing` or `AvaloniaProperty.UnsetValue`.
  - Tests: `DragGestureTests.ParameterConvertersHandTheDragCommandsTheirResult`, `DragGestureTests.AConverterReturningDoNothingSkipsTheDragCommand`
- **DD-DRAG-036** — A view model bound to `IsDragging` with `OneWayToSource`, or to `DragStartedCommand` and `DragEndedCommand`, shall see a drag start and end: on the Simple list page, while a drag runs (`IsDragging`) the status line names the list dragged from and how many items (`DragStartedCommand`), and when it ends it reports the outcome (`DragEndedCommand`): moved, copied, deleted on the trash, or nothing changed after a cancel or a drop where nothing accepts it. Its view model takes only its own types, through the parameter converters (DD-DRAG-040, DD-DROP-049).
  - Tests: manual — Win32, `DragDropSample/SimpleCollectionPage`: a move, a reorder, a Ctrl-copy, a drop on the trash, a Ctrl-copy over the trash (refused), a cancel (Esc) and a drop on the page background. `IsDragging` checked 2026-11-28; the commands, through the parameter converters, checked 2026-11-29.

### Payload

- **DD-DRAG-016** — The drag source shall resolve its payloads through `ResolvePayloads`. By default, when `Payload` is set or bound, it shall drag its value as the one payload, even when that value is null; otherwise it shall drag the attached control's `DataContext`.
  - Tests: `DragGestureTests.WithoutAPayloadTheDataContextIsDragged`, `DragGestureTests.ASetPayloadIsDraggedInsteadOfTheDataContext`, `DragGestureTests.ANullPayloadStartsNoDrag`
- **DD-DRAG-017** — When `ResolvePayloads` returns no payloads (by default, when the payload is null), the drag source shall stop tracking the press and not start a drag.
  - Tests: `DragGestureTests.ANullPayloadStartsNoDrag`, `DragGestureTests.APressWithoutPayloadsEndsAtTheThreshold`
- **DD-DRAG-018** — When `PlatformInteractionIds.Text` is among `InteractionIds`, the drag source shall add, once and to the first item, the text `ResolvePlatformText` returns for the payload list. By default that is each payload's text (the payload itself when it is a string, otherwise its `ToString()`), joined by newlines.
  - Tests: `DragGestureTests.PlatformTextIsAStringPayloadOrThePayloadsText`, `DragGestureTests.SeveralPayloadsOfferTheirTextsJoinedByNewlinesOnce`
- **DD-DRAG-019** — When `PlatformInteractionIds.Files` is among `InteractionIds`, the drag source shall add to each payload's item the storage item `ResolvePlatformFile` returns for that payload, which by default is the payload when it is an `IStorageItem` and nothing otherwise.
  - Tests: `DragGestureTests.APlatformFileIsAStorageItemPayload`, `DragGestureTests.SeveralFilePayloadsAreSeveralFiles`, `PlatformDropTests.ADragOfSeveralFilesFromThisAppPassesEveryFile`

### Completion

- **DD-DRAG-020** — When the drop side calls `DropCompleted`, the base drag source shall do nothing; removing the payload from its source is each subclass's job (DD-ITEM, DD-COLLECTION).
  - Tests: `EndToEndTests.TheBaseDragSourceKeepsItsPayloadAfterAMove`
- **DD-DRAG-021** — When `RemoveOnDropOutside` is true and the drag session reports a drop outside any target (DD-SESSION), the drag source shall call `OnDroppedOutside` with the drag's `DragInfo` after the platform drag returns.
  - Tests: `EndToEndTests.ADropOutsideAnyTargetPassesTheDragToOnDroppedOutside`, `DragSessionTests.ADropWhereNothingAllowsDropsIsOutsideAnyTargetWithRemoveOnDropOutside`

### Defaults

- **DD-DRAG-022** (inherited) — When `DragThreshold` is not set, the threshold shall be 6 DIPs.
  - Tests: `DragGestureTests.TheThresholdDefaultsToSixDips`
- **DD-DRAG-023** (inherited) — When `AllowedEffects` is not set, the drag source shall allow Move only.
  - Tests: `DragGestureTests.AllowedEffectsDefaultsToMove`
- **DD-DRAG-024** (inherited) — When `CanDrag` is not set, it shall be true; `RequiresDragHandle` and `RemoveOnDropOutside` shall be false; `ShowDragPreview` shall be true.
  - Tests: `DragGestureTests.TheSwitchesDefaultToDraggableWithAPreview`
- **DD-DRAG-027** (inherited) — When `DragDrop.IgnoresPress` is not set, it shall be null.
  - Tests: `DragGestureTests.IgnoresPressDefaultsToNull`
- **DD-DRAG-039** (inherited) — When `DragStartedCommand`, `DragEndedCommand` and their parameter converters are not set, they shall be null.
  - Tests: `DragGestureTests.TheDragCommandsDefaultToNull`

## Invariants

- At most one press is tracked at a time, and none while a drag the operation started is running.
- `DropCompleted` runs synchronously inside the drop target's Drop handler, before `DoDragDropAsync` returns to the drag source.

## Edge cases

- Payloads are resolved once, when the press first crosses the threshold. A payload set later in the same press (a slot filled while the button is held) does not start a drag until the next press.
- The press position and the threshold are measured relative to the attached control, so a control that moves under the pointer (for example during scrolling) changes the measured distance.
- An explicit `DragDrop.IgnoresPress` of false does not reach past a nearer element that decides: a `Button` inside an element set to false still keeps its presses.
- The ignore check runs before the drag-handle check, so a drag handle inside an ignored control (a handle placed in a `Button`) never starts a drag.
- Ignored presses (DD-DRAG-005 to 008) are left unhandled, so the pressed element and its ancestors handle them as usual.
- An override of `DoDragDrop` that doesn't call the base reports effect None and no drop outside in `DragEnded`, since the base is what records them. `DragStarted`, `DragEnded`, their commands and `IsDragging` still bracket it; an override of `StartDrag` that doesn't call the base raises neither event and executes neither command.
- Releasing the button also releases the press's implicit pointer capture, so a release stops tracking through DD-DRAG-029 as well as DD-DRAG-010. An `OnPointerCaptureLost` override that skips the base still stops on release.

## Threading and lifetime

- UI thread only. The private moved handler awaits `OnPointerMoved` on the UI thread, and returns to the input system while the platform drag is in progress.
- An exception thrown while the drag runs (including the `COMException` Win32 raises when a drop handler throws) is caught by the private method that runs the drag, so `DragEnded` can follow `DragFailed`. One thrown by an `OnPointerMoved` override, before any drag starts, is caught in the private `async void` moved handler. Both are logged (DD-DRAG-030). The `using` around the drag session still removes the preview and `:dragging`.
- An exception thrown by a `DragStarted` handler or by `DragStartedCommand` fails the drag like a platform failure (DD-DRAG-035). One thrown by a `DragEnded` handler or by `DragEndedCommand` is caught by the moved handler, logged and raised as `DragFailed`, after `DragEnded`; a throwing handler skips `DragEndedCommand`.

## Platform behavior

- On Win32, Avalonia runs the OLE drag loop, which reports exceptions from drop handlers as `E_FAIL`. That surfaces as a `COMException` from `DoDragDropAsync`, and the original exception is visible only as a first-chance exception in the debugger.

## Decisions

- **Presses on unselected items stay unhandled.** Reason: `SelectingItemsControl.UpdateSelectionFromEvent` ignores handled events, so handling the press would make the user click twice (once to select, once to drag). Presses on selected items are handled so a multiple selection is not collapsed to one item. Rejected: always leaving presses unhandled, which loses multiple selection on every drag start.
- **More controls keep their presses.** Scroll bars, buttons, text boxes and thumbs keep their presses by default. Reason: a drag source on an items control would otherwise swallow scroll bar drags and the tree expander's toggle; a selected row's press is handled in the tunneling phase (DD-DRAG-009), so a `TextBox` in it can't focus and a selection drag turns into an item drag; a slider's thumb starts an item drag the same way. An app that drags rows by a read-only `TextBox` sets `DragDrop.IgnoresPress` to false on it. Rejected: opt-in only, which leaves editable rows broken by default.
- **The press filter is a per-element predicate.** The base owns the walk up to the attached control; `DragDrop.IgnoresPress`, then `IsIgnoredPressSource`, answers for one element. Reason: overrides and styles add a type in one expression and cannot get the walk's stopping point wrong. Rejected: a virtual that receives the pressed element and walks itself, which every override would have to repeat.
- **The threshold stays 6 DIPs, as a `double`.** Reason: Avalonia measures in DIPs as doubles. The platform's tap size depends on the pointer type and the OS, which would make the default untestable. Rejected: deriving the default from `IPlatformSettings`.
- **Ignored presses are configured by a non-inherited attached property.** `DragDrop.IgnoresPress` is a `bool?` read during the walk, like `DragDrop.IsDragHandle`, and the nearest element with a value decides. Reason: apps add control types with a style and opt single elements out in XAML, without subclassing an operation, and the walk keeps the boundary at the attached control. Rejected: an inherited property, checked only on the pressed element. Avalonia does not inherit per-type default values, so the defaults would need app-wide styles that every consumer adds, or the library setting values on unrelated controls. Values inherited from above the attached control (a drag source inside a `Button` or an `Expander` header) would also ignore every press, unless the operation overwrote a local value on its control.
- **`ResolvePlatformText` receives the payload list.** It joins their texts with newlines by default. Reason: the separator, and whether to offer text for several payloads at all, depends on what the receiving application expects. Rejected: a fixed newline separator.
- **Hooks read the payloads from the `DragInfo`.** `DoDragDrop`, `CreateDataTransferItem` (called once per payload, with its index) and `OnDroppedOutside` take the `DragInfo` and read `Payloads` from it. Reason: one source of truth for what the drag carries, and signatures that do not change when it grows. Rejected: passing the payload list next to the `DragInfo`, which can disagree with it.
- **An explicit null `Payload` means nothing to drag.** Reason: a bound slot that is empty (an empty order slot on the single-item page) must not fall back to its `DataContext` and drag the whole view model.
- **Subclasses get hooks, not fields.** Every protected member is a virtual method or a read-only property with a documented meaning. Reason: protected fields freeze the implementation, and the former ones let a subclass leave the press-tracking state inconsistent. The press origin, their only subclass reader, is a parameter of `CreateMetadata`.
- **Pointer hooks, not event handlers.** The subscribed handlers are private, and subclasses override `OnPointerPressed`, `OnPointerReleased`, `OnPointerCaptureLost` and a `Task`-returning `OnPointerMoved`. Reason: `Control_*` was designer-handler naming for a public extension point, `sender` is always the attached control, and a virtual `async void` forces overrides to be `async void` too, whose exceptions bypass the library's handling and crash the app. Rejected: keeping the handlers virtual and only renaming them (an override still decides whether the exception handling runs).
- **Capture loss is watched on the attached control.** `PointerCaptureLost` is a direct event, but Avalonia raises it on every element the capture leaves, up to the common ancestor with the new capture. The attached control therefore hears it exactly when capture leaves its subtree, and capture moving to a descendant (a `Button` capturing its own press) does not end the press. Reason: a press whose release went elsewhere must not start a drag later. Rejected: subscribing to the captured element at press time, which changes as later handlers capture.
- **Drag failures are logged, not rethrown.** The drag source catches exceptions from the drag (and the moved handler those from an `OnPointerMoved` override), logs them at Error under the log area `DragDrop`, and stops tracking the press. Reason: an exception escaping an `async void` handler terminates the app, and on Win32 the original exception has already been reduced to `E_FAIL`. Rejected: rethrowing (crashes the app).
- **Drag failures are also raised as `DragFailed`.** Agreed 2026-11-26. A plain CLR event on `DragOperationBase`, raised after the log entry, with the exception in `DragFailedEventArgs`. Reason: an app can show or report a failure itself instead of reading logs. It's a CLR event because operations are `AvaloniaObject`s, not `Interactive`, so they can't raise routed events. An exception thrown by a handler propagates like any other exception from the app's code. Rejected: a `DragFailedCommand` (an event covers code-behind and attached behaviors, and a command can be added later); passing the `DragInfo` (a failure in an `OnPointerMoved` override can happen before there is one).
- **A bindable property, events and commands.** `IsDragging` is a read-only direct property (agreed 2026-11-28), `DragStarted` / `DragEnded` are CLR events, and `DragStartedCommand` / `DragEndedCommand` (drag-lifecycle-commands, 2026-11-29) hand the same details to view models. Reason: `IsDragging` covers showing or hiding something with a `OneWayToSource` binding; the commands give view models the payloads and the outcome without code-behind (ARCHITECTURE §1), for status and undo messages, one save per gesture, or pausing live updates; the events serve code-behind and behaviors.
- **The commands receive the events' args.** The same `DragStartedEventArgs` / `DragEndedEventArgs` instance the handlers saw. Reason: one documented type per moment, as `PayloadCommand` receives `DropEventArgs`. Rejected: a `CommandParameter` property (loses the payloads and outcome); a separate view-model type with the same content.
- **Event first, then command.** Reason: the event is the lower-level hook, so a throwing command can't keep handlers from running, and it matches the drop side, where the library's work comes before `PayloadCommand`.
- **`CanExecute` doesn't veto the drag.** Reason: the commands are notifications, a drag that silently didn't start because a status command was disabled would be hard to debug, and `CanDrag` is the bindable veto. Rejected: cancelling the drag when `DragStartedCommand` can't execute.
- **A failure is part of how the drag ended.** `DragEndedEventArgs.Exception` carries the exception `DragFailed` reported. Settled 2026-11-29. Reason: a failure and a cancel both report effect None, and a view model reporting outcomes must tell them apart. Rejected: a `DragFailedCommand` (a third command for a rare case).
- **Direct properties, like `PayloadCommand`.** Reason: the same declaration and binding as the drop side's command; nothing would style a per-instance command. Their parameter converters are direct properties too, beside the command they convert for.
- **The commands' parameters can be converted.** See ARCHITECTURE §4, "View models can keep library types out".
- **`DragEnded` follows `DragFailed`.** The drag source catches a failure where it runs the drag, not only in the moved handler. Reason: a handler that hides a trash zone or resumes live updates in `DragEnded` must run on every outcome, failures included, and see the failure first. Rejected: skipping `DragEnded` after a failure (every handler would need `DragFailed` too).
- **Routing options are settable only while detached.** `Routing` and `HandledEventsToo` are read when `Attach` subscribes, so a later change would silently do nothing. Throwing makes the mistake visible, and XAML sets both before the attached property attaches the operation. Rejected: a protected constructor parameter (XAML users could not change the routing of a built-in operation); re-subscribing on change (state for a case nobody needs).

## Non-goals

- Touch- or pen-specific thresholds.
- Dragging with a button other than the left one.
- Keyboard-initiated drags.

## Open items

- None.
