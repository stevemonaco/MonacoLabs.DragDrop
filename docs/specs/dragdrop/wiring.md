---
id: DD-WIRING
title: Wiring and attached properties
package: MonacoLabs.DragDrop
namespaces:
  - MonacoLabs.DragDrop
  - MonacoLabs.DragDrop.Abstractions
sources:
  - MonacoLabs.DragDrop/DragDrop.cs
  - MonacoLabs.DragDrop/DragDrop.props.cs
  - MonacoLabs.DragDrop/Abstractions/IDragOperation.cs
  - MonacoLabs.DragDrop/Abstractions/IDropOperation.cs
  - MonacoLabs.DragDrop/AssemblyInfo.cs
types:
  - DragDrop
  - IDragOperation
  - IDropOperation
tests:
  - WiringTests
depends: []
---

# Wiring and attached properties

## Purpose

`DragDrop` is the XAML entry point: the `DragOperation` and `DropOperation` attached properties turn a control into a drag source or a drop target by attaching an operation object to it, `IsDragHandle` marks where drags may start, and `IgnoresPress` marks elements whose presses never start one, or opts them back in. Every other spec builds on the attach/detach contract defined here. The drag-handle and ignored-press rules themselves are in DD-DRAG.

## Requirements

### Attaching operations

- **DD-WIRING-001** — When `DragDrop.DragOperation` is set on a control, the library shall call `Attach(control)` on the new operation, after calling `Detach(control)` on the previous one if there was one.
  - Tests: `WiringTests.SettingADragOperationAttachesItAfterDetachingThePreviousOne`
- **DD-WIRING-002** — When `DragDrop.DropOperation` is set on a control, the library shall call `Attach(control)` on the new operation, after calling `Detach(control)` on the previous one if there was one.
  - Tests: `WiringTests.SettingADropOperationAttachesItAfterDetachingThePreviousOne`
- **DD-WIRING-003** — When either attached property is cleared, the library shall call `Detach(control)` on the operation it held.
  - Tests: `WiringTests.ClearingTheAttachedPropertiesDetachesTheOperations`
- **DD-WIRING-004** — The `DragOperation` and `DropOperation` attached properties shall default to `BindingMode.OneTime`.
  - Tests: `WiringTests.TheOperationPropertiesDefaultToOneTimeBinding`
- **DD-WIRING-005** — A control may hold one drag operation and one drop operation at the same time, independently.
  - Tests: `WiringTests.AControlCanHoldADragAndADropOperation`

### One control per operation

- **DD-WIRING-006** — When `Attach` is called on an operation that is already attached, the operation shall throw `InvalidOperationException` naming the operation type and the control it is attached to, and stay attached to that control.
  - Tests: `WiringTests.AttachingAnAttachedOperationThrowsInvalidOperation`
- **DD-WIRING-007** — When `Detach` is called on an operation that is not attached, the operation shall do nothing.
  - Tests: `WiringTests.DetachingADetachedOperationDoesNothing`
- **DD-WIRING-008** — After `Detach`, `AttachedControl` shall be null and the operation may be attached to another control.
  - Tests: `WiringTests.ADetachedOperationCanAttachToAnotherControl`
- **DD-WIRING-011** — `AttachedControl` shall be read-only outside the operation and change only through `Attach` and `Detach`, raising a property change when it does.
  - Tests: `WiringTests.AttachedControlChangesOnlyThroughAttachAndDetach`, `WiringTests.AttachedControlRaisesAPropertyChange`
- **DD-WIRING-013** — Attaching a drop operation shall register it for drop availability (DD-DROP-042) and detaching shall unregister it. The registration shall not keep the operation or its control alive.
  - Tests: `WiringTests.AnAttachedDropOperationIsNotKeptAliveByTheLibrary`, `DropTargetTests.ATargetAttachedDuringTheDragIsAvailable`, `DropTargetTests.AvailabilityEndsWithTheDragAndOnDetach`

### Drag handles

- **DD-WIRING-009** (inherited) — When `DragDrop.IsDragHandle` is not set, it shall be false.
  - Tests: `WiringTests.IsDragHandleDefaultsToFalse`

### XAML namespace

- **DD-WIRING-010** — The assembly shall map the `MonacoLabs.DragDrop` namespace, and only that namespace, to the XML namespace `https://github.com/stevemonaco/MonacoLabs.DragDrop`.
  - Tests: `WiringTests.OnlyTheRootNamespaceIsMappedToTheXmlNamespace`

### Entry point

- **DD-WIRING-012** — `DragDrop` shall be a static class.
  - Tests: `WiringTests.DragDropIsAStaticClass`

## Invariants

- An operation is attached to at most one control at a time, and `AttachedControl` names it.
- A control's drag operation and drop operation never share state through `DragDrop`; each operation subscribes to the control on its own.

## Edge cases

- `Detach(control)` does not check that `control` is the attached control: it unsubscribes from the control passed and clears `AttachedControl` anyway.
- Defining an operation inside a `Style` setter shares one instance between every styled control, so the second control's `Attach` throws (DD-WIRING-006). Operations must be declared per control, for example inside an item template. Wrapping the operation in `<Template>` doesn't help: Avalonia builds only controls from it, so applying the style throws an `InvalidCastException`.

## Threading and lifetime

- UI thread only, like every Avalonia property change.
- The attached property keeps the operation alive as long as the control is. A control removed from the tree keeps its operation attached and subscribed; the two are collected together. The drop availability registry holds attached drop operations weakly, so it doesn't change that (DD-WIRING-013); until collected, a removed control's target is still offered each drag.

## Platform behavior

- No platform-specific behavior.

## Decisions

- **Operations are attached through attached properties.** Reason: it keeps view models free of drag-and-drop code (the library is MVVM-first) and lets XAML configure operations with bindings. Rejected: behaviors (an extra package dependency) and code-behind registration.
- **Operations are `AvaloniaObject`s, not `StyledElement`s.** Reason: they only need styled and direct properties for binding. Bindings on them resolve against the nearest parent control's `DataContext` (see ARCHITECTURE §4, "Bindings on operations use the host control's DataContext").
- **One operation instance per control.** `Attach` throws when reused. Reason: an operation keeps per-control drag state (tracked press, hovered container, adorners), which two controls would corrupt.
- **A double `Attach` is an `InvalidOperationException`.** Reason: the argument is fine; the operation's state is wrong. Naming the control helps find the shared instance, typically one set through a style. Both operation bases use `ThrowIf.InvalidOperation`, like the routing options, so the messages share one format. Rejected: `ArgumentException` (the previous behavior).
- **`DragDrop` keeps its name.** Reason: the name is in every consumer's XAML, and the XML namespace prefix already separates it from `Avalonia.Input.DragDrop`. C# code that imports both namespaces needs an alias, as the library itself does. Rejected: renaming to `DragDropOps` or similar (breaks all XAML for a C#-only annoyance).
- **Operations are not shareable through styles.** One instance per control stays the rule ("One operation instance per control"). Revisited 2026-11-29 (styled-operations, declined): a probe on Avalonia 12.2 found that `<Template>` setter values build only controls, and that a custom template whose content may be any `AvaloniaObject` does give each styled control its own operation, attached and detached as the style applies, but its bindings anchor to the control holding the style (to nothing in an `App`-level style or control theme). Fixing that needs the operations to be `StyledElement`s whose inheritance parent is the attached control (`IDataContextProvider` isn't implementable by user code), which permanently adds `StyledElement`'s members to every operation's API. Reason for declining: the gain is mostly fewer lines in apps with many identical lists; an operation subclass with preset properties removes most of that, item templates already give each item its own operation, and a custom control can attach its operations in code. Rejected: `StyledElement` operations with a public `OperationTemplate` (worth revisiting for a control library that must ship drag and drop in a theme alone; adding it later breaks nothing).

## Non-goals

- Attaching operations from styles or control themes.
- Reporting which control an operation was detached from.

## Open items

- None.
