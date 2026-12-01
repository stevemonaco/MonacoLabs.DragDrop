---
id: DD-DROP
title: Drop target
package: MonacoLabs.DragDrop
namespaces:
  - MonacoLabs.DragDrop.Abstractions
sources:
  - MonacoLabs.DragDrop/Abstractions/DropOperationBase.cs
  - MonacoLabs.DragDrop/Abstractions/DropOperationBase.props.cs
  - MonacoLabs.DragDrop/Internals/PayloadReads.cs
  - MonacoLabs.DragDrop/Internals/DropTargetRegistry.cs
types:
  - DropOperationBase
tests:
  - DropTargetTests
  - DropNotificationTests
  - PlatformDropTests
  - ItemDropTests
depends:
  - DD-WIRING
  - DD-TRANSFER
  - DD-EFFECTS
  - DD-PLATFORM
  - DD-ADORNERS
---

# Drop target

## Purpose

`DropOperationBase` makes its attached control accept drags, and runs one drop flow for every kind of target. On each DragEnter and DragOver it decides whether the drag is meant for it, resolves what is under the pointer, validates the drag through the overridable `CanDrop` and checks that a drop would do something (transfer, or run `PayloadCommand`), updates its drop adorner (DD-ADORNERS) and `:dropover`, and picks the effect (DD-EFFECTS). On drop it runs the same steps, then its transfer step, reports back to the drag source and runs `PayloadCommand`. The base's transfer step does nothing, so a direct subclass is a command-only target. Four protected hover steps surround validation: `OnResolveHover` (what is under the pointer), `OnValidateHover` (the check of that place before `CanDrop`), `OnUpdateFeedback` and `OnClearFeedback`. `ItemDropOperation` transfers by assigning `PayloadTarget` (DD-ITEM); collection and tree targets override the hover steps to resolve a hovered container and location and add their own feedback, and insert into a collection (DD-COLLECTION, DD-TREE). Every target raises the same notifications, `OnDragEnter`, `OnDragOver`, `OnDragLeave` and `OnDrop`, after the library has done its work for the event.

## Requirements

### Attaching

- **DD-DROP-001** — When attached, the drop target shall set `AllowDrop` on the control and handle its DragEnter, DragOver, DragLeave and Drop events with bubbling routing, including handled events when `HandledEventsToo` is true.
  - Tests: `DropTargetTests.AttachingAllowsDropsOnTheControl`, `DropTargetTests.HandledEventsTooDecidesWhetherADropAChildHandlesReachesTheTarget`
- **DD-DROP-002** — When attached with no `DropAdorner`, the drop target shall create a `DropHighlightAdorner` with its default `Kind`. In either case it shall point the adorner's `TargetControl` at the attached control.
  - Tests: `DropTargetTests.AttachingWithoutAnAdornerCreatesASolidHighlight`
- **DD-DROP-003** — When detached, the drop target shall clear `AllowDrop` on the control and remove its handlers.
  - Tests: `DropTargetTests.DetachingDisallowsDropsAndStopsHandlingDragEvents`
- **DD-DROP-027** — When detached, the drop target shall cancel a pending deferred leave, clear `:dropover` from the control and clear `ErrorMessage`, and hide its adorner.
  - Tests: `DropTargetTests.DetachingClearsDropoverAndHidesTheAdorner`
- **DD-DROP-028** — A deferred leave that runs after the drop target was detached shall do nothing.
  - Tests: `DropTargetTests.DetachingCancelsAPendingLeave`
- **DD-DROP-023** — When `HandledEventsToo` is set while the operation is attached, the drop target shall throw `InvalidOperationException`.
  - Tests: `DropTargetTests.SettingHandledEventsTooWhileAttachedThrows`

### Targeting

- **DD-DROP-004** — The drop target shall treat a drag as meant for it when the drag carries data for one of its `AcceptedFormats` (an in-process payload, or platform data for a platform format) and, unless the target allows self-drops, the drag did not start from the same control.
  - Tests: `DropTargetTests.ADragCarryingOneOfTheTargetsAcceptedFormatsIsMeantForIt`, `DropTargetTests.ADragWithoutAnyOfTheTargetsAcceptedFormatsIsNotMeantForIt`, `DropTargetTests.ADragFromTheTargetsOwnControlIsNotMeantForIt`
- **DD-DROP-005** — When a drag is not meant for the target, the drop target shall report effect None on DragEnter, DragOver and Drop and shall not show its adorner.
  - Tests: `DropTargetTests.ADragWithoutAnyOfTheTargetsAcceptedFormatsIsNotMeantForIt`, `DropTargetTests.ADragFromTheTargetsOwnControlIsNotMeantForIt`
- **DD-DROP-006** — A single-value drop target shall not allow self-drops.
  - Tests: `DropTargetTests.ADragFromTheTargetsOwnControlIsNotMeantForIt`
- **DD-DROP-035** — When `AcceptsMultiplePayloads` is false, the drop target shall not treat a drag carrying more than one in-process payload for its accepted formats as meant for it.
  - Tests: `ItemDropTests.ASingleValueTargetRefusesSeveralPayloads`, `ItemDropTests.AnItemTargetThatAcceptsSeveralPayloadsTakesTheFirst`, `CollectionDropTests.SeveralPayloadsAreInsertedTogetherInOrder`, `CollectionDropTests.ATargetThatRefusesSeveralPayloadsIsNotMeantForTheirDrag`
- **DD-DROP-031** — When a drag stops being meant for the target while it is over it, the drop target shall clear its hover feedback.
  - Tests: `DropTargetTests.ADragThatStopsBeingMeantForTheTargetClearsTheHover`, `CollectionDropTests.ADragThatStopsBeingMeantForTheTargetClearsTheHover`

### Availability

- **DD-DROP-042** — While an in-process drag started by this library runs, an attached drop target in any window of the app for which the drag is meant (`IsDropTargetFor`: DD-DROP-004, 006 and 035) shall have the `:dropavailable` pseudo-class, wherever the pointer is. It shall not run `CanDrop`, so a target that would reject the drop there is still available.
  - Tests: `DropTargetTests.TargetsTheDragIsMeantForAreAvailable`, `DropTargetTests.TargetsWithoutAMatchingFormatAreNotAvailable`, `DropTargetTests.TheSourceIsNotAvailableForItsOwnSingleValueDrag`, `DropTargetTests.TargetsInAnotherWindowAreAvailable`
- **DD-DROP-043** — `:dropavailable` shall be removed when the drag ends, whatever its outcome, and when the operation is detached.
  - Tests: `DropTargetTests.AvailabilityEndsWithTheDragAndOnDetach`, `DropTargetTests.TargetsInAnotherWindowAreAvailable`, `DropTargetTests.AvailabilityEndsWhenAnAvailabilityCheckFailsTheDrag`
- **DD-DROP-044** — A drop target attached while such a drag runs shall get `:dropavailable` at once when the drag is meant for it.
  - Tests: `DropTargetTests.ATargetAttachedDuringTheDragIsAvailable`
- **DD-DROP-045** — Availability shall not depend on the target's visibility, so a hidden target can show itself through `:dropavailable` and take the drop.
  - Tests: `DropTargetTests.AHiddenTargetCanShowItselfThroughAvailabilityAndTakeTheDrop`
- **DD-DROP-046** — Picking up GUIDs shall show the hidden trash, and picking up workers shall light up the three teams, before the pointer reaches them; both shall reset after a drop, a cancel and a drop outside a target.
  - Tests: manual — Win32, `samples/DragDropSample/SimpleCollectionPage` (the trash styles `:dropavailable`) and `samples/DragDropSample/ListBoxPage` (the teams style `:dropavailable`). Checked 2026-11-28.

### Validation

- **DD-DROP-007** — Before each validation, the drop target shall clear `ErrorMessage`; after it, it shall copy `ErrorMessage` to `DropAdorner.ErrorMessage`, so the message reflects only the latest evaluation.
  - Tests: `DropTargetTests.TheMessageIsClearedBeforeEachEvaluation`, `DropTargetTests.RejectSetsTheMessageAndTheAdornerMirrorsIt`
- **DD-DROP-024** — `ErrorMessage` shall be read-only outside the operation, and `Reject(message)` shall set it to the message and return false.
  - Tests: `DropTargetTests.RejectSetsTheMessageAndTheAdornerMirrorsIt`
- **DD-DROP-025** — When a drag leaves the target or drops on it, the drop target shall clear `ErrorMessage` and the adorner's message.
  - Tests: `DropTargetTests.TheMessageIsClearedWhenTheDragLeaves`
- **DD-DROP-026** — When an in-process drop's effect is Copy, the drop target shall transfer the values `CreateCopy` returns, which by default are the payloads themselves, calling `CreateCopy` once per payload per drop; for any other effect it shall transfer the payloads.
  - Tests: `DropTargetTests.ACopyDropAssignsTheCreatedCopy`, `CollectionDropTests.ACopyDropCopiesEachPayload`
- **DD-DROP-008** — The drop target shall evaluate `CanDrop` on every DragEnter, DragOver and Drop of a drag meant for it.
  - Tests: `DropTargetTests.CanDropIsEvaluatedOnEveryEnterOverAndDrop`
- **DD-DROP-009** — When `CanDrop` is not overridden, it shall accept every drag meant for the target.
  - Tests: `DropTargetTests.WithoutACanDropOverrideEveryDragMeantForTheTargetIsAccepted`
- **DD-DROP-038** — A drag meant for the target shall be valid only when `CanDrop` accepts it and the drop would do something: for an in-process drag, `CanTransfer` is true or `PayloadCommand` can execute; for a platform drag, `PayloadCommand` can execute, or, while its data can't be read until the drop, is set (DD-PLATFORM-012). `CanExecute` shall receive the `DropEventArgs` the command would receive on a drop at that point, except that `Items` holds the payloads rather than their `CreateCopy` values.
  - Tests: `DropTargetTests.ACommandOnlyTargetShowsNoneWhileItsCommandCannotExecute`, `DropTargetTests.WhileHoveringCanExecuteSeesThePayloadsAndTheEffect`, `DropTargetTests.ATransferringTargetAcceptsDragsItsCommandCannotExecute`, `DropTargetTests.ABaseSubclassWithoutACommandShowsAndReportsNone`, `CollectionDropTests.ACommandOnlyListShowsNoneWhereItsCommandCannotExecuteTheLocation`, `CollectionDropTests.ADropThatNeitherTransfersNorRunsACommandShowsAndReportsNone`, `PlatformDropTests.APlatformDropWithoutACommandThatCanExecuteShowsNone`
- **DD-DROP-049** — When `PayloadCommandParameterConverter` is set, the drop target shall pass the `DropEventArgs` through it before every `CanExecute` (DD-DROP-038) and before `Execute`, and give the command what the converter returns. A result of `BindingOperations.DoNothing` or `AvaloniaProperty.UnsetValue` shall count as a command that can't execute.
  - Tests: `DropTargetTests.AParameterConverterShapesWhatThePayloadCommandSees`, `DropTargetTests.AConverterReturningDoNothingCountsAsACommandThatCannotExecute`
- **DD-DROP-039** (inherited) — When `CanTransfer` is not overridden, it shall be false; a single-value target shall return true, except as DD-DROP-040 says.
  - Tests: `DropTargetTests.ABaseSubclassWithoutACommandShowsAndReportsNone`, `DropTargetTests.ATransferringTargetAcceptsDragsItsCommandCannotExecute`
- **DD-DROP-040** — For a Move whose drag carries an original in a collection the drag side can't take it out of (a read-only one, or a fixed-size one whose items can't be null, DD-COLLECTION-054), the single-value and collection targets' `CanTransfer` shall be false and their transfer step shall transfer nothing, so the drop is valid only where `PayloadCommand` can execute it, and a Copy (DD-EFFECTS modifiers) still transfers.
  - Tests: `ItemDropTests.AMoveOutOfAReadOnlyListIsNotTransferred`, `CollectionDropTests.AMoveOutOfAReadOnlySourceIsInvalidWithoutACommand`, `CollectionDropTests.ACopyOutOfAReadOnlySourceIsInserted`, `CollectionDropTests.ACommandOnlyMoveOutOfAReadOnlySourceRunsTheCommand`, `EndToEndTests.MovingOutOfAReadOnlySourceNeverDuplicates`, `CollectionDropTests.AMoveOutOfAFixedSizeSourceIsTransferredAndEmptiesTheSlot`, `CollectionDropTests.AMoveOutOfAnArrayOfValuesIsStillInvalidWithoutACommand`

### Hover feedback

- **DD-DROP-010** — When a drag meant for the target enters, the drop target shall show its adorner with `IsDropValid` equal to the validation result (DD-DROP-038), so a rejected drag shows the adorner in its error state. A collection target hides it during a valid drop onto an item (DD-COLLECTION-086).
  - Tests: `DropTargetTests.EnteringShowsTheAdornerWithTheValidationResult`
- **DD-DROP-011** — While a drag meant for the target is over it, the drop target shall set `:dropover` on the attached control exactly when the drag is valid, and update the adorner's `IsDropValid` on each DragOver.
  - Tests: `DropTargetTests.DropoverAndTheAdornersValidityFollowEachDragOver`
- **DD-DROP-012** — While the drag is invalid, the drop target shall report effect None; otherwise it shall report the effect DD-EFFECTS picks.
  - Tests: `DropTargetTests.TheEffectIsNoneWhileRejectedAndOtherwiseTheResolvedEffect`
- **DD-DROP-030** — When a drag meant for the target is valid, the drop target shall mark DragEnter, DragOver and Drop handled.
  - Tests: `DropTargetTests.AValidDragIsMarkedHandled`, `DropTargetTests.AnInnerTargetThatAcceptsWinsOverItsOuterTarget`, `CollectionDropTests.EnterAndOverBothRunTheHoverAndAreHandledOnlyWhenValid`
- **DD-DROP-013** — When DragLeave is raised, the drop target shall defer the leave and, if no DragEnter or Drop arrives on the target before the deferred work runs, clear `:dropover` and hide its adorner.
  - Tests: `DropTargetTests.ALeaveClearsTheHoverOnceTheDeferredWorkRuns`, `DropTargetTests.AnEnterBeforeTheDeferredLeaveRunsKeepsTheHover`

### Hover steps

- **DD-DROP-047** — On every DragEnter, DragOver and Drop of a drag meant for the target, the drop target shall call `OnResolveHover` with the event before validating it, then validate with `OnValidateHover` before `CanDrop`; on DragEnter and DragOver it shall then call `OnUpdateFeedback`, before setting the effect and raising `OnDragEnter` or `OnDragOver`. When the hover ends (DD-DROP-013, 014, 018, 027, 031), it shall call `OnClearFeedback`. By default `OnResolveHover` does nothing, `OnValidateHover` returns true, and the feedback steps show and hide the adorner and `:dropover` (DD-DROP-010, 011, 018).
  - Tests: `DropTargetTests.ACustomHoverStepRunsBeforeValidationOnEveryEvent`

### Placement

- **DD-DROP-048** — On a DragEnter or DragOver of a valid in-process drag, the drop target shall call `ResolvePlacement` with the pointer relative to the attached control and the drag's `GrabOffset`, and offer a non-null result to the drag session as where the object's top-left would land (DD-SESSION-029). It shall not call it for an invalid drag. By default it returns null.
  - Tests: `DragSessionTests.ATargetsPlacementPreviewReplacesTheFloatingPreview`, `DragSessionTests.ARejectedDragKeepsTheFloatingPreview`

### Dropping

- **DD-DROP-014** — When a drag meant for the target is dropped and is invalid, the drop target shall report effect None and clear its hover feedback without changing anything else.
  - Tests: `DropTargetTests.ARejectedDropReportsNoneAndOnlyClearsTheHover`
- **DD-DROP-015** — When an in-process drag is dropped and accepted, the drop target shall recompute the effect, run its transfer step with every payload and, when the step transferred them, call the drag operation's `DropCompleted` with that effect and the step's `DropInfo`, and then run `PayloadCommand`.
  - Tests: `DropTargetTests.AnAcceptedDropAssignsThePayloadCompletesTheDragThenRunsTheCommand`, `CollectionDropTests.AnAcceptedDropInsertsThenCompletesWithWhereItLanded`
- **DD-DROP-029** — When the transfer step transferred nothing but `PayloadCommand` ran, the drop target shall call `DropCompleted` after the command; when neither happened (there is no command, or `CanExecute` is false), it shall report effect None and not call `DropCompleted`. (DD-DROP-038 already rejects such drops; this covers a `CanExecute` that changes, or a transfer step that returns null although `CanTransfer` was true.)
  - Tests: `DropTargetTests.ACommandOnlyBaseSubclassCompletesAMove`, `DropTargetTests.ABaseSubclassWithoutACommandShowsAndReportsNone`, `DropTargetTests.ACommandOnlyTargetShowsNoneWhileItsCommandCannotExecute`, `CollectionDropTests.ACommandOnlyTargetCompletesAMove`, `CollectionDropTests.ADropThatNeitherTransfersNorRunsACommandShowsAndReportsNone`, `CollectionDropTests.ACommandWhoseCanExecuteIsFalseReportsNone`, `EndToEndTests.ReorderingThroughACommandRemovesTheOriginal`
- **DD-DROP-016** — When platform data is dropped and accepted, the drop target shall transfer nothing (an item target's `PayloadTarget` and a collection target's `TargetCollection` stay unchanged), not call `DropCompleted`, and run `PayloadCommand` with the files or text and `IsPlatformDrop` set (DD-PLATFORM).
  - Tests: `PlatformDropTests.APlatformDropLeavesPayloadTargetAndNeverCompletesTheDrag`
- **DD-DROP-017** — The drop target shall run `PayloadCommand` only when `CanExecute` returns true for the `DropEventArgs` it would receive.
  - Tests: `DropTargetTests.TheCommandRunsOnlyWhenItCanExecuteTheArgsItWouldReceive`
- **DD-DROP-018** — After an accepted drop, the drop target shall call `OnDrop`, then clear `:dropover`, set the adorner invalid and hide it.
  - Tests: `DropTargetTests.AnAcceptedDropCallsOnDropAndHidesTheFeedback`
- **DD-DROP-019** — `ItemDropOperation.PayloadTarget` shall bind TwoWay by default, so a drop writes back to the bound view-model property.
  - Tests: `DropTargetTests.ADropWritesPayloadTargetBackThroughADefaultBinding`

### Notifications

- **DD-DROP-032** — The drop target shall call `OnDragEnter` when a drag meant for it first arrives and `OnDragOver` on each later DragOver, after updating its feedback and effect.
  - Tests: `DropNotificationTests.EveryTargetRaisesEnterThenOverThenDrop`, `DropNotificationTests.NotificationsSeeTheFeedbackOfTheirEvent`, `DropNotificationTests.ADragThatIsNeverMeantForTheTargetRaisesNothing`
- **DD-DROP-033** — The drop target shall call `OnDragLeave` when its hover ends without an accepted drop: after the deferred leave, when a drag stops being meant for it, after a rejected drop, and when detached mid-drag. It shall call it after clearing its feedback.
  - Tests: `DropNotificationTests.EveryTargetRaisesLeaveWhenTheDragLeaves`, `DropNotificationTests.ADragThatStopsBeingMeantForTheTargetRaisesLeave`, `DropNotificationTests.ARejectedDropRaisesLeaveNotDrop`, `DropNotificationTests.DetachingMidDragRaisesLeave`, `DropTargetTests.DetachingCancelsAPendingLeave`
- **DD-DROP-034** — The drop target shall call `OnDrop` after an accepted drop, before clearing its hover.
  - Tests: `DropNotificationTests.EveryTargetRaisesEnterThenOverThenDrop`, `DropNotificationTests.NotificationsSeeTheFeedbackOfTheirEvent`, `DropTargetTests.AnAcceptedDropCallsOnDropAndHidesTheFeedback`

### Defaults

- **DD-DROP-037** (inherited) — When `AcceptsMultiplePayloads` is not set, it shall be true, except on `ItemDropOperation` (DD-ITEM-010).
  - Tests: `DropTargetTests.AcceptsMultiplePayloadsDefaultsToTrueExceptOnItemTargets`
- **DD-DROP-050** (inherited) — When `PayloadCommandParameterConverter` is not set, it shall be null, so the command receives the `DropEventArgs`.
  - Tests: `DropTargetTests.ThePayloadCommandParameterConverterDefaultsToNull`

### Helpers for overrides

- **DD-DROP-020** — `TryGetPayload<T>` shall succeed when the first in-process payload (DD-TRANSFER-007) is a `T`.
  - Tests: `DropTargetTests.TryGetPayloadSucceedsForThePayloadsType`, `DropTargetTests.TryGetPayloadsSucceedsOnlyWhenEveryPayloadIsOfTheType`
- **DD-DROP-036** — `TryGetPayloads<T>` shall succeed only when every in-process payload is a `T`, and return them in order.
  - Tests: `DropTargetTests.TryGetPayloadsSucceedsOnlyWhenEveryPayloadIsOfTheType`
- **DD-DROP-041** — The base `TryGetPayloads` shall read a drag's payloads from its data transfer at most once per format for as long as that data transfer lives, and run its type check on every call; overrides of `TryGetPayloads` shall still run on every evaluation.
  - Tests: `DropTargetTests.PayloadsAreReadFromTheDragDataOncePerDrag`, `DropTargetTests.TryGetPayloadsOverridesStillRunOnEveryEvaluation`
- **DD-DROP-021** — `TryGetDragInfo<T>` shall succeed when the drag's `DragInfo` is a `T`.
  - Tests: `DropTargetTests.TryGetDragInfoSucceedsForTheDragInfosType`
- **DD-DROP-022** — `TryGetFiles` shall succeed only when `PlatformFormats.Files` is among the target's `AcceptedFormats` and the drag holds at least one storage item; `TryGetText` only when `PlatformFormats.Text` is among them and the drag holds text.
  - Tests: `DropTargetTests.TryGetFilesAndTryGetTextNeedTheirFormatAndTheirData`, `DropTargetTests.TryGetFilesAndTryGetTextSucceedWithTheirIdAndTheirData`

## Invariants

- The base has no transfer target of its own; only a subclass's transfer step changes one (`PayloadTarget` in DD-ITEM, `TargetCollection` in DD-COLLECTION).
- `DropCompleted` is called at most once per drop, and only for an accepted in-process drop that transferred or ran `PayloadCommand`.
- Once a drop or an undisturbed leave has been processed, the attached control has no `:dropover` and the adorner is hidden.
- A hover raises `OnDragEnter` once, then `OnDragOver` any number of times, and ends with exactly one `OnDrop` or `OnDragLeave`.

## Edge cases

- A drag rejected by DD-DROP-004 never shows an adorner, even an error one, and raises no notifications. Only `CanDrop` rejections show the error state.
- With nested targets, the innermost valid target that offers a placement places the preview; an outer target that sees the event through `HandledEventsToo` doesn't move it.
- An override of a hover step that doesn't call the base drops the base's work: on a collection target, an `OnValidateHover` that skips the base skips `CanDropAtLocation` and the onto checks (DD-COLLECTION-023), and an `OnClearFeedback` that skips it leaves `:dropover` and the adorner behind.
- A message set directly on `DropAdorner.ErrorMessage` inside `CanDrop` is overwritten when the operation mirrors `ErrorMessage` after validation; overrides use `Reject`. A target whose `DropAdorner` is null still has `ErrorMessage`.
- Crossing into a child raises DragLeave then DragEnter; the DragEnter cancels the deferred leave and, because the drag is still hovering, raises `OnDragOver`, not a second `OnDragEnter`.
- The deferred leave captures the leaving event's args and runs `OnDragLeave` with them after the event has finished. A detach mid-drag passes the drag's latest event.
- For availability, `IsDropTargetFor` receives a stand-in DragEnter event built from the drag's data: its position is the target's origin, its `DragEffects` are the source's `AllowedEffects`, and no modifier keys are down. An override that decides by position or modifiers answers for that event. An exception it throws fails the drag (DD-DRAG-030).
- Availability is decided when the drag starts, or when a target attaches during it. A target whose `AcceptedFormats` or `AcceptsMultiplePayloads` change mid-drag keeps the answer it had.
- A drag from another application never makes a target available; it becomes known only when it enters a window.
- With nested targets, the innermost target that accepts the drag marks its events handled, so an outer target sees them only with `HandledEventsToo`. An inner target that rejects or is not meant for the drag leaves them unhandled, and the outer target decides.

## Threading and lifetime

- UI thread only. The deferred leave (DD-DROP-013) is posted to the UI dispatcher.
- Detach ends the hover, raising `OnDragLeave` while `AttachedControl` is still set, and cancels a pending deferred leave (DD-DROP-028), so a leave posted just before Detach never runs. `DropAdorner.TargetControl` keeps pointing at the old control until the next Attach.

## Platform behavior

- Avalonia's Win32 layer swallows exceptions thrown from these handlers and returns `E_FAIL` (see DD-DRAG Platform behavior).
- Moving between child elements raises DragLeave then DragEnter in the same pass on every platform Avalonia supports, which is why the leave is deferred.
- Avalonia raises drag events as bubbling only, which is why the drop target has no routing option.

## Decisions

- **`PayloadCommand`'s parameter can be converted.** See ARCHITECTURE §4, "View models can keep library types out".
- **The base owns the flow; subclasses override steps.** The subscribed handlers are private. Subclasses override `IsDropTargetFor`, `CanDrop`, `GetDropEffect`, `CreateCopy`, `Transfer` and `CanTransfer`, and the hover steps for what is under the pointer and its feedback. Reason: one flow means every target raises the same notifications and gets the same fixes. Rejected: overridable handlers next to hooks, where collection targets replaced the handlers and silently skipped `OnDragEnter` and `OnDragOver`; separate flows per base class with documentation (nothing enforces it).
- **The hover steps are protected.** Agreed 2026-11-29 (custom-surfaces). `OnResolveHover`, `OnValidateHover`, `OnUpdateFeedback` and `OnClearFeedback` were internal steps only the collection and tree targets could override; they now override them like any subclass. Reason: a surface that draws its own content (a tilemap's cells) needs to resolve what is under the pointer once per event before validation and to draw feedback before the effect is set, and the collection and tree targets already prove these are the right seams. Rejected: keeping them internal and offering only slot operations (DD-SURFACE); a second set of public hooks beside the internal ones (they would drift).
- **The hover steps take the `On` prefix.** Agreed 2026-11-29. Unlike the notifications, they do the library's work, so an override combines with the base (call it, or `&&` its result) rather than replacing it. Rejected: the internal names (`ResolveHover`, `CanDropStructurally`, `UpdateFeedback`, `ClearFeedback`); renaming only `CanDropStructurally`.
- **A placement is a point, offered only while valid.** Agreed 2026-11-29 (custom-surfaces). `ResolvePlacement(position, grabOffset)` returns the top-left where the object would land, after the target's snapping or clamping. Reason: the preview keeps the size it was built with, so only a position would be used, and a rejected drag should keep the floating preview with its `:nodrop` look rather than suggest a landing spot. Rejected: a rectangle (its size would be ignored); placing on invalid drags.
- **Transfer is a step, not a handler.** `Transfer` does what the target does with the accepted in-process payloads and returns the `DropInfo` to report, or null. Reason: assignment is the single-value behavior, and the base holding it is why collection targets had to replace the base's Drop. Rejected: keeping assignment in the base with a flag for collections.
- **Every accepted in-process drop that did something reports back.** A target calls `DropCompleted` after it transferred the payload or ran `PayloadCommand`. Reason: the drag side owns removal, and a target that silently skips the report turns every Move into a Copy. Rejected: leaving the move to the command, which cannot reach the source collection through `DropEventArgs`.
- **A drop that does nothing reports None.** When a target neither transfers nor runs its command (DD-DROP-029), it reports effect None and does not call `DropCompleted`. Reason: reporting Move for a drop that went nowhere would let the source remove the item into nothing.
- **A drag that would do nothing is rejected while it hovers.** Validation also requires that the drop would transfer or run `PayloadCommand` (DD-DROP-038), calling `CanExecute` on every DragEnter and DragOver (agreed 2026-11-26). Reason: a target that shows Move and then reports None on release misleads the user, and commands that validate the location can now refuse a position as the pointer reaches it. The transfer step itself can't run to find out, so targets say whether it would through `CanTransfer`. It is false on the base, so a subclass that overrides `Transfer` must override it too. `CanExecute` sees the payloads, not their `CreateCopy` values, so copies aren't made on every DragOver. A refused drag gets no `ErrorMessage`, because the command gives no reason. Rejected: consulting `CanExecute` only when a command is set (a target with neither a transfer nor a command would still accept drags); a `CanTransfer` that defaults to true (command-only targets, the case this exists for, would never show None).
- **Notifications cannot change the effect.** `OnDragEnter`, `OnDragOver`, `OnDragLeave` and `OnDrop` return nothing. Reason: two ways to set the effect (hook return values and `GetDropEffect`) let them disagree, so `GetDropEffect` stays the one place. Rejected: hooks that return an effect.
- **Notifications take the event args; state comes from properties.** Overrides read `IsDropValid`, and on collection targets `HoveredContainer`, `HoveredOffset` and `DropLocation`. Reason: it keeps the signatures stable when the state grows. Rejected: a new event-args type per notification, which adds public types for data the properties already expose.
- **Notifications fire on every DragOver.** Reason: it matches the event and is simpler; overrides that do work can compare against the state they saw last. Rejected: raising `OnDragOver` only when the hovered container, offset or validity changes.
- **Every target marks valid drag events handled.** Reason: with nested targets (an item target inside a list target), the inner target that accepted the drag should win, instead of the outer target recomputing the effect after it. An outer target that wants the events anyway sets `HandledEventsToo`.
- **`Routing` is removed from the drop side.** Reason: Avalonia's drag events bubble only, so `Bubble` is the only routing that works, and `Tunnel` left the target deaf to every drag. Rejected: rejecting `Tunnel` in the setter (keeps an option with one valid value); keeping it for symmetry with the drag side, where tunneling does work.
- **Accepting several payloads is a styled property.** `AcceptsMultiplePayloads` can be set in XAML or a style, and `ItemDropOperation` overrides its default. Reason: a target with logic that handles one item at a time should not need a subclass to say so. Rejected: a protected virtual, which only subclasses can change.
- **`TryGetPayloads` is the one place to transform payloads.** It is virtual, and `TryGetPayload<T>` reads its first entry and is not. Reason: the drop flow reads every payload through `TryGetPayloads`, so a transform in an override of `TryGetPayload` would reach `CanDrop` but not the transfer. Rejected: keeping both virtual.
- **Payloads are read once per drag, the raw values cached.** The base `TryGetPayloads` keeps the values it read for each format, keyed weakly by the data transfer instance and shared by every target (DD-DROP-041); the type check and cast still run per call. Reason: the flow reads the payloads several times per event, one data transfer item each, which cost 5.8 ms per DragOver at 100,000 payloads; for in-process drags Avalonia hands every event of a drag the same data transfer (Win32 unwraps its OLE wrapper to the original), and the weak key frees the cache when the drag's data goes. Overrides that transform payloads keep running. Rejected: caching the typed result in the drop flow (would freeze an override's result for the whole drag); caching per target and clearing at hover end (re-reads on every re-entry, and holding the data transfer past the drag keeps its payloads alive).
- **Copies come from a hook, not `ICloneable`.** `CreateCopy` returns the value a Copy drop transfers. Reason: what a copy of a view model means (deep or shallow, a new id or the same) is a domain decision, and `ICloneable` does not say. Rejected: calling `ICloneable.Clone` automatically; a bindable factory property (XAML cannot easily supply a delegate).
- **The operation owns the validation message.** `ErrorMessage` lives on the operation and is mirrored to the adorner. Reason: validation belongs to the operation, overrides should not need `DropAdorner!`, and MVVM apps want to show the message outside the adorner, which is why it is also cleared when the drag ends. Rejected: a `Reject` helper that writes only to the adorner (no bindable message); a `CanDrop` that returns a result object (a larger break for every override).
- **Targeting and validation are separate steps.** `IsDropTargetFor` decides whether the target is involved at all, and `CanDrop` decides whether this particular drop is valid. Reason: a drag meant for another target should leave this one visually untouched, while a meant-for-me drag that fails validation should explain itself with the error adorner.
- **Availability is targeting only.** Agreed 2026-11-28. `:dropavailable` follows `IsDropTargetFor`, not `CanDrop`. Reason: targeting depends only on the drag, so it is right for every target at once; validation can depend on the pointer position (collection locations, slots) and would light targets that then reject. Rejected: running `CanDrop` with no hover.
- **A registry of attached drop operations.** `Attach` registers the operation app-wide and `Detach` unregisters it, held weakly (DD-WIRING-013); the drag source offers its drag to every registered target when it starts. Reason: drag events only reach the element under the pointer, so a target elsewhere can't learn about the drag from Avalonia. Rejected: walking the visual tree of every window at drag start (slow, and misses targets attached mid-drag).
- **A target's pseudo-class is `:dropavailable`.** Agreed 2026-11-28. Reason: it says the target would take the drag, next to `:dropover` for the one under the pointer. Rejected: `:dropcandidate`.
- **UI for one kind of drag styles `:dropavailable`, not `Window:dragactive`.** Agreed 2026-11-28. The window's `:dragactive` (DD-SESSION-027) says only that some drag is running, so a window with several kinds of drag would show a trash zone or drop area for all of them; `:dropavailable` carries the drag's formats, payload count and self-drop rule, and a hidden target gets it too (DD-DROP-045). Rejected: an attached property naming the active drag (property selectors only match equality, so they can't ask whether a drag offers a format). UI that isn't a drop target styles the window's `:drag-` pseudo-class for the drag's format (DD-SESSION-035), added later; a drop target still styles `:dropavailable`, which also checks the payload count and self-drops.
- **Drags from other applications are left out.** Agreed 2026-11-28. Reason: they become known only when they enter a window and leave without a reliable signal per window, so availability couldn't be cleared reliably.
- **Pseudo-classes for styling, properties for view models.** Availability is a pseudo-class; the drag side's `IsDragging` (DD-DRAG-032) is what view models bind. Reason: the library's styling hooks are pseudo-classes (ARCHITECTURE §4), and view models can't observe pseudo-classes.
- **DragLeave is deferred.** Reason: Avalonia raises DragLeave then DragEnter when the pointer crosses into a child, and leaving immediately makes the adorner flicker. Rejected: hit testing on each leave to see whether the pointer is still inside.
- **The effect is recomputed on Drop.** Reason: on Drop, `e.DragEffects` arrives as the allowed set, not the effect returned by the last DragOver. Rejected: caching the last DragOver effect, which misses a modifier pressed right before release.

## Non-goals

- Accepting a drop without a format match.
- Transforming payloads on the way in. `TryGetPayloads` is virtual for that, but no built-in target overrides it.

## Open items

- None.
