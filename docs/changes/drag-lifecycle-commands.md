# Drag lifecycle commands

## Why

The first goal in ARCHITECTURE §1 is drag and drop declared entirely in XAML, "with view models that only expose properties, collections and commands. No drag-and-drop code in view models or code-behind." The drop side meets it: `PayloadCommand` hands a view model everything about a drop. The drag side meets it only halfway:

- `IsDragging` (DD-DRAG-032) tells a view model *that* a drag runs, through a `OneWayToSource` binding, but not *what* is dragged or *how it ended*.
- `DragStarted` and `DragEnded` (DD-DRAG-033, 034) carry the payloads, the effect and whether the drag was dropped outside a target, but they are CLR events, so reading them means code-behind or an attached behavior in every app.

The drag-in-progress proposal chose a bindable property and events, and kept `DragStartedCommand` / `DragEndedCommand` as a candidate (DD-DRAG, "A bindable property and events, not commands"). The 0.7 review on 2026-11-29 asked for them before the first preview release, since they fill the one gap in the MVVM story a new user meets first.

### Value

What a view model can do with the drag's details, without code-behind:

- **Report the outcome.** "Moved 3 messages to Archive", "Copied", "Canceled", "Deleted by dropping outside", with an Undo button bound to the same view model. `DragEndedEventArgs` already has the effect, the payloads and `DroppedOutsideTarget`; today only code-behind can read them.
- **Treat a gesture as one unit of work.** A Move of several items raises one collection change per removed item. `DragEndedCommand` runs once, after the drop side and the drag side have both finished, so a view model can save, sync or push one undo entry per gesture instead of per change.
- **Pause what would disturb the drag.** Stop a live feed, an autosave or a background refresh from the drag's start to its end, with the payloads in hand to decide whether the drag affects them.
- **Clean up after a drag to another app.** A source that writes a temporary file for `platform:files` can delete it when the drag ends, whatever the outcome.
- **Gate UI on the payloads.** Show "Drop on a team to assign *Ada*" only for the payloads being dragged, not just while any drag runs.

It also makes the library more uniform. The drop side already has a command, and both sides of a drag can then be wired in XAML in the same way.

## What

`DragOperationBase` gains two bindable commands:

- **`DragStartedCommand`**: executed when a drag starts, with the drag's `DragStartedEventArgs` as its parameter, right after `DragStarted` is raised: after the payloads resolve and `IsDragging` turns true, before the platform drag begins.
- **`DragEndedCommand`**: executed when that drag ends, whatever the outcome, with its `DragEndedEventArgs`, right after `DragEnded`: after `IsDragging` turns false, and after `DragFailed` when the drag failed.

Each runs only when it is set and `CanExecute` returns true for that parameter. Neither changes the drag: a `DragStartedCommand` whose `CanExecute` is false doesn't run, and the drag continues. `CanDrag` remains the way to refuse drags.

`DragEndedEventArgs` gains `Exception`: the exception that failed the drag (the one `DragFailed` carried), or null, so a single `DragEndedCommand` tells a failure from a cancel.

**Parameter converters.** Each command the library runs gets an `IValueConverter` beside it: `DragStartedCommandParameterConverter`, `DragEndedCommandParameterConverter` and, on the drop side, `PayloadCommandParameterConverter`. When set, the library passes the args through it and gives the command the result, for `CanExecute` (on every hover evaluation, for `PayloadCommand`) and for `Execute`. A result of `BindingOperations.DoNothing` means the command doesn't apply: a drag command is skipped, and `PayloadCommand` counts as one that can't execute. The converter lives in the view layer, so a view model can take its own types and reference neither Avalonia nor this library. Added 2026-11-29, after review raised the coupling of view models to Avalonia types.

An exception thrown by a command behaves like one thrown by the matching event handler (DD-DRAG Edge cases): from `DragStartedCommand` it fails the drag (`DragFailed`, then `DragEnded` and `DragEndedCommand`), and from `DragEndedCommand` it is caught, logged and raised as `DragFailed`.

**Sample:** the Simple list page's status line keeps its two `IsDragging` bindings for whether a drag runs, and adds the two commands: it names how many items are dragged ("Dragging 2 items from Inbox") and then the outcome ("Moved 2 items", "Copied 1 item", "Deleted 3 items (5 in all)", "Canceled, or dropped where nothing accepts it"), so the sample shows the property and the commands together. The drag side doesn't know which target took the drop, so the outcome names no target. Its view model references neither Avalonia nor the library: `DragStatusConverters` turn the args into a count and a `DragOutcome` record the view model defines, and the trash's converter returns `DoNothing` for a copy instead of the command checking the effect.

**What does not change:** `IsDragging`, the events and their order, `DragFailed`, and the drop side apart from the converter. There are no drop-side lifecycle commands (enter, leave): `PayloadCommand` and the bindable `ErrorMessage` cover what a view model needs there.

## Decisions

- **The parameter is the event's args.** The command receives the same `DragStartedEventArgs` / `DragEndedEventArgs` instance the event handlers saw. Reason: one type per moment, already documented and tested, and `PayloadCommand` likewise receives library types (`DropEventArgs`). Rejected: a `CommandParameter` property (the view model would lose the payloads and the outcome, the point of the change); a new view-model-friendly DTO (a second type with the same content). A view model that wants its own type gets it through the parameter converter.
- **Event first, then command.** Reason: the event is the lower-level hook, and a command that throws shouldn't prevent event subscribers from running. It also matches the drop side, where the library's own work (transfer, `DropCompleted`) comes before `PayloadCommand`.
- **`CanExecute` doesn't veto the drag.** Reason: these commands are notifications. A drag that silently refused to start because a status command was disabled would be hard to debug, and `CanDrag` (bindable) is already the veto. Rejected: cancelling the drag when `DragStartedCommand.CanExecute` is false.
- **A failure is part of how the drag ended.** `DragEndedEventArgs.Exception` carries it. Settled 2026-11-29. Reason: a failure and a cancel both report effect None, and a view model reporting outcomes must tell them apart; one property beats a third command. Rejected: a `DragFailedCommand` (as before, DD-DRAG, "Drag failures are also raised as `DragFailed`").
- **View models can keep library types out.** Every library command gets a parameter converter. Reason: the args carry Avalonia types, and a view model project shouldn't need Avalonia; the converter sits in the view layer, which references both. Rejected: an adapter command wrapped in through a binding converter (every app writes the same adapter); parameter types without Avalonia types (a breaking redesign of `DropEventArgs`, and view models would still reference the library, needing a UI-neutral assembly). Recorded in ARCHITECTURE §4 because it spans the drag and drop sides.
- **Direct properties, like `PayloadCommand`.** Reason: same declaration, binding and lifetime as the drop side's command. Rejected: styled properties (commands are per instance; nothing would style them).

## Spec changes

**DD-DRAG** (drag-source.md):

- Added: "When a drag starts, after raising `DragStarted`, the drag source shall execute `DragStartedCommand` with the same `DragStartedEventArgs` when the command is set and `CanExecute` returns true for them; otherwise it shall not execute it, and the drag shall start either way."
- Added: "When that drag ends, after raising `DragEnded`, the drag source shall execute `DragEndedCommand` with the same `DragEndedEventArgs` when the command is set and `CanExecute` returns true for them, on every outcome, failures included (DD-DRAG-035)."
- Changed DD-DRAG-034: `DragEndedEventArgs` also carries the exception that failed the drag, or null.
- Changed DD-DRAG-035: the `DragEnded` after a failure carries the exception `DragFailed` carried.
- Added (inherited): "When `DragStartedCommand` and `DragEndedCommand` are not set, they shall be null."
- Changed DD-DRAG-036: the manual check covers the Simple list status line's outcome text (driven by the commands) as well as `IsDragging`.
- Edge cases: an exception from `DragStartedCommand` fails the drag like one from a `DragStarted` handler; one from `DragEndedCommand` is handled like one from a `DragEnded` handler. An override of `StartDrag` that doesn't call the base executes neither command.
- Added: "When `DragStartedCommandParameterConverter` or `DragEndedCommandParameterConverter` is set, the drag source shall pass the event's args through it once, give the result to both `CanExecute` and `Execute` of the matching command, and not execute the command when the result is `DoNothing` or `UnsetValue`." The defaults requirement covers the converters too.
- Decisions: "A bindable property and events, not commands" is reworded to "A bindable property, events and commands", recording this proposal's decisions and the reason above.

**DD-DROP** (drop-target.md): added "When `PayloadCommandParameterConverter` is set, the drop target shall pass the `DropEventArgs` through it before every `CanExecute` and before `Execute`; `DoNothing` or `UnsetValue` counts as a command that can't execute", and its null default.

**ARCHITECTURE §4**: "View models can keep library types out".

## Tasks

1. Add `DragStartedCommandProperty` / `DragStartedCommand` and `DragEndedCommandProperty` / `DragEndedCommand` to `DragOperationBase.props.cs`, with summaries, and update `PublicAPI.Unshipped.txt`.
2. Execute them in `DragOperationBase.RunDrag`, after each event, and add `DragEndedEventArgs.Exception`.
   Tests (`DragGestureTests`): `DragStartedCommandRunsWithTheStartedArgsAfterTheEvent`, `DragEndedCommandRunsWithTheEndedArgsAfterTheEvent`, `ACommandThatCannotExecuteDoesNotRunAndTheDragStillStarts`, `AFailedDragRunsDragEndedCommandWithTheException`, `AThrowingDragStartedCommandFailsTheDrag`, `TheDragCommandsDefaultToNull`; `AFailedDragRaisesDragFailedThenDragEnded` also checks the exception, and `DragEndedReportsTheEffectAndDropsOutside` checks it is null.
3. Simple list page: bind the commands on both lists and report the count while dragging and the outcome afterwards.
4. Manual check (DD-DRAG-036, Win32): the status line during a drag, and after a move, a reorder, a Ctrl-copy, a drop on the trash, a cancel (Esc) and a drop on the page background.
5. Update DD-DRAG, `CLAUDE.md` (Wiring) and `docs/PACKAGE.md` (one line on the commands next to `PayloadCommand`).
6. Parameter converters for all three commands (`Internals/ConvertedCommand`), with the sample's view model moved to its own types.
   Tests: `DragGestureTests.ParameterConvertersHandTheDragCommandsTheirResult`, `DragGestureTests.AConverterReturningDoNothingSkipsTheDragCommand`, `DropTargetTests.AParameterConverterShapesWhatThePayloadCommandSees`, `DropTargetTests.AConverterReturningDoNothingCountsAsACommandThatCannotExecute`, `DropTargetTests.ThePayloadCommandParameterConverterDefaultsToNull`.
7. Manual check (DD-DRAG-036) again, with the converters: the same outcomes, and a Ctrl-copy over the trash is refused.

## Open questions

None.
