using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Logging;
using Avalonia.Media;
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Xunit;

namespace MonacoLabs.DragDrop.Tests;

public class CollectionDragTests
{
    [AvaloniaFact]
    public void PressesOnAListBoxItemReachTheOperation()
    {
        var (window, list, target, drop) = Show(["a", "b", "c"]);

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(1)!), window.PointIn(target));

        Assert.Equal("b", drop.PayloadTarget);
    }

    [AvaloniaFact]
    public void PressesOutsideAnItemContainerAreNotTracked()
    {
        var (window, list, target, drop) = Show(["a", "b", "c"]);
        DragDrop.GetDragOperation(list)!.Payload = "fallback";

        window.MouseDrag(window.PointIn(list, new Point(75, 240)), window.PointIn(target));

        Assert.Null(drop.PayloadTarget);
        Assert.Null(drop.LastDragInfo);
    }

    [AvaloniaFact]
    public void TheDragInfoCarriesTheItemItsCollectionIndexAndContainer()
    {
        var items = new List<string> { "a", "b", "c" };
        var (window, list, target, drop) = Show(items);
        var container = list.ContainerFromIndex(2)!;

        window.MouseDrag(window.PointIn(container), window.PointIn(target));

        var info = Assert.IsType<CollectionDragInfo>(drop.LastDragInfo);
        Assert.Equal(new CollectionDragItem("c", items, 2, container), Assert.Single(info.Items));
        Assert.Same(container, info.PressedContainer);
        Assert.Equal(["c"], info.Payloads);
    }

    [AvaloniaFact]
    public void TheDragInfosItemsAreAReadOnlyIndexedList()
    {
        var items = new List<string> { "a", "b", "c" };
        var (window, list, target, drop) = ShowSelection(items, 0, 2);

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(2)!), window.PointIn(target));

        var info = Assert.IsType<CollectionDragInfo>(drop.LastDragInfo);
        var indexed = Assert.IsAssignableFrom<IList<CollectionDragItem>>(info.Items);
        Assert.True(indexed.IsReadOnly);
        Assert.Equal("c", indexed[1].Item);
        Assert.Equal(1, indexed.IndexOf(indexed[1]));
        Assert.Throws<NotSupportedException>(() => indexed.Add(indexed[0]));
        Assert.Throws<NotSupportedException>(() => indexed[0] = indexed[1]);
    }

    [AvaloniaFact]
    public void OnlyAMoveWithASourceCollectionRemovesTheOriginal()
    {
        var items = new List<string> { "a", "b" };
        var operation = new CollectionDragOperation();
        var dropInfo = new DropInfo { HoveredControl = new Border(), DragEventArgs = null! };

        foreach (var effect in new[] { DragDropEffects.Copy, DragDropEffects.Link, DragDropEffects.None })
            operation.DropCompleted(effect, Info(items), dropInfo);
        operation.DropCompleted(DragDropEffects.Move, Info(null), dropInfo);
        Assert.Equal(["a", "b"], items);

        operation.DropCompleted(DragDropEffects.Move, Info(items), dropInfo);
        Assert.Equal(["a"], items);

        CollectionDragInfo Info(List<string>? collection) =>
            new() { DragOperation = operation, Formats = ["app:default"], Items = [new CollectionDragItem("b", collection, 1, null)] };
    }

    [AvaloniaFact]
    public void AMoveNeverRemovesFromAnUnchangeableCollectionAndLogsAWarning()
    {
        var readOnly = new ReadOnlyObservableCollection<string>(["a", "b"]);
        int[] fixedSize = [3, 4];
        var operation = new CollectionDragOperation();
        var info = new CollectionDragInfo
        {
            DragOperation = operation,
            Formats = ["app:default"],
            Items = [new CollectionDragItem("b", readOnly, 1, null), new CollectionDragItem(4, fixedSize, 1, null)]
        };
        using var log = RecordingLogSink.Install();

        operation.DropCompleted(DragDropEffects.Move, info, new DropInfo { HoveredControl = new Border(), DragEventArgs = null! });

        Assert.Equal(["a", "b"], readOnly);
        Assert.Equal([3, 4], fixedSize);
        Assert.Equal(2, log.Entries.Count(x => x.Area == "DragDrop" && x.Level == LogEventLevel.Warning && ReferenceEquals(x.Source, operation)));
    }

    [AvaloniaFact]
    public void MovingASelectionRemovesItThroughOneCallPerCollection()
    {
        var first = new List<string> { "a", "b", "c", "d" };
        var second = new List<string> { "x", "y" };
        var operation = new RemovalRecordingDragOperation();
        var info = new CollectionDragInfo
        {
            DragOperation = operation,
            Formats = ["app:default"],
            Items = [new CollectionDragItem("b", first, 1, null), new CollectionDragItem("x", second, 0, null), new CollectionDragItem("d", first, 3, null)]
        };

        operation.DropCompleted(DragDropEffects.Move, info, new DropInfo { HoveredControl = new Border(), DragEventArgs = null! });

        Assert.Collection(operation.Calls,
            call => { Assert.Same(first, call.Collection); Assert.Equal([1, 3], call.Indexes); },
            call => { Assert.Same(second, call.Collection); Assert.Equal([0], call.Indexes); });
        Assert.Equal(["a", "c"], first);
        Assert.Equal(["y"], second);
    }

    [AvaloniaFact]
    public void TheRemovalCallGetsAscendingIndexesThatHoldTheOriginals()
    {
        var items = new List<string> { "a", "b", "c", "d", "e" };
        var operation = new RemovalRecordingDragOperation();
        var info = new CollectionDragInfo
        {
            DragOperation = operation,
            Formats = ["app:default"],
            Items = [new CollectionDragItem("d", items, 3, null), new CollectionDragItem("b", items, 1, null)]
        };
        items.InsertRange(0, ["d", "b"]);

        operation.DropCompleted(DragDropEffects.Move, info,
            new CollectionDropInfo { HoveredControl = new Border(), DragEventArgs = null!, TargetCollection = items, TargetIndex = 0, TargetCount = 2 });

        var call = Assert.Single(operation.Calls);
        Assert.Equal([3, 5], call.Indexes);
        Assert.Equal(["b", "d"], call.Items);
        Assert.Equal(["d", "b", "a", "c", "e"], items);
    }

    [AvaloniaFact]
    public void ADropOutsideRemovesThroughTheRemovalCall()
    {
        var items = new ObservableCollection<string> { "a", "b", "c", "d" };
        var (window, list, _, _) = ShowLive(items, 1, 3);
        var operation = new RemovalRecordingDragOperation { SourceCollection = items, RemoveOnDropOutside = true };
        DragDrop.SetDragOperation(list, operation);

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(3)!), new Point(350, 270));

        var call = Assert.Single(operation.Calls);
        Assert.Same(items, call.Collection);
        Assert.Equal([1, 3], call.Indexes);
        Assert.Equal(["a", "c"], items);
    }

    [AvaloniaFact]
    public void AMoveOutOfAnUnchangeableCollectionNeverCallsTheRemovalCall()
    {
        var readOnly = new ReadOnlyObservableCollection<string>(["a", "b"]);
        int[] fixedSize = [3, 4];
        var operation = new RemovalRecordingDragOperation();
        var info = new CollectionDragInfo
        {
            DragOperation = operation,
            Formats = ["app:default"],
            Items = [new CollectionDragItem("b", readOnly, 1, null), new CollectionDragItem(4, fixedSize, 1, null)]
        };

        operation.DropCompleted(DragDropEffects.Move, info, new DropInfo { HoveredControl = new Border(), DragEventArgs = null! });

        Assert.Empty(operation.Calls);
    }

    [AvaloniaFact]
    public void AMoveOutOfAFixedSizeListEmptiesTheSlotWithoutTheRemovalCallOrAWarning()
    {
        string?[] slots = ["a", "b", "c"];
        var operation = new RemovalRecordingDragOperation();
        var info = new CollectionDragInfo { DragOperation = operation, Formats = ["app:default"], Items = [new CollectionDragItem("b", slots, 1, null)] };
        using var log = RecordingLogSink.Install();

        operation.DropCompleted(DragDropEffects.Move, info, new DropInfo { HoveredControl = new Border(), DragEventArgs = null! });

        Assert.Equal(["a", null, "c"], slots.AsEnumerable());
        Assert.Empty(operation.Calls);
        Assert.DoesNotContain(log.Entries, x => x.Area == "DragDrop");
    }

    [AvaloniaFact]
    public void AReorderWithMoveNeverCallsTheRemovalCall()
    {
        var items = new ObservableCollection<string> { "b", "a", "c" };
        var operation = new RemovalRecordingDragOperation();
        var info = new CollectionDragInfo { DragOperation = operation, Formats = ["app:default"], Items = [new CollectionDragItem("b", items, 0, null)] };

        operation.DropCompleted(DragDropEffects.Move, info,
            new CollectionDropInfo { HoveredControl = new Border(), DragEventArgs = null!, TargetCollection = items, TargetIndex = 0, MovedWithinCollection = true });

        Assert.Empty(operation.Calls);
        Assert.Equal(["b", "a", "c"], items);
    }

    [AvaloniaFact]
    public void ByDefaultTheRemovalCallRemovesFromTheHighestIndex()
    {
        var items = new ObservableCollection<string> { "a", "b", "c", "d", "e" };
        var removed = new List<int>();
        items.CollectionChanged += (_, e) => removed.Add(e.Action == NotifyCollectionChangedAction.Remove ? e.OldStartingIndex : -1);
        var operation = new CollectionDragOperation();
        var info = new CollectionDragInfo
        {
            DragOperation = operation,
            Formats = ["app:default"],
            Items = [new CollectionDragItem("b", items, 1, null), new CollectionDragItem("d", items, 3, null)]
        };

        operation.DropCompleted(DragDropEffects.Move, info, new DropInfo { HoveredControl = new Border(), DragEventArgs = null! });

        Assert.Equal([3, 1], removed);
        Assert.Equal(["a", "c", "e"], items);
    }

    [AvaloniaFact]
    public void ThePayloadIsThePressedItemWhateverPayloadAndSelectionSay()
    {
        var (window, list, target, drop) = Show(["a", "b", "c"]);
        DragDrop.GetDragOperation(list)!.Payload = "fallback";
        list.SelectedIndex = 0;

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(2)!), window.PointIn(target));

        Assert.Equal("c", drop.PayloadTarget);
    }

    [AvaloniaFact]
    public void OnAControlThatIsNotAnItemsControlThePayloadResolvesAsUsual()
    {
        var (window, source, target, operation, drop) = ShowBorderSource();
        source.DataContext = "context";

        window.MouseDrag(window.PointIn(source), window.PointIn(target));
        Assert.Equal("context", drop.PayloadTarget);

        operation.Payload = "A";
        window.MouseDrag(window.PointIn(source), window.PointIn(target));
        Assert.Equal("A", drop.PayloadTarget);
    }

    [AvaloniaFact]
    public void TheDragVisualIsThePressedContainer()
    {
        var (window, list, target, drop) = Show(["a", "b", "c"]);
        var container = list.ContainerFromIndex(1)!;
        var dragging = new List<bool>();
        drop.Probe = _ => dragging.AddRange([container.Classes.Contains(":dragging"), list.Classes.Contains(":dragging")]);

        window.MouseDrag(window.PointIn(container), window.PointIn(target));

        Assert.Equal([true, false], dragging.Take(2));
        Assert.DoesNotContain(":dragging", container.Classes);
    }

    [AvaloniaFact]
    public void OnAControlThatIsNotAnItemsControlTheDragVisualIsTheControl()
    {
        var (window, source, target, operation, drop) = ShowBorderSource();
        operation.Payload = "A";
        bool? dragging = null;
        drop.Probe = _ => dragging ??= source.Classes.Contains(":dragging");

        window.MouseDrag(window.PointIn(source), window.PointIn(target));

        Assert.True(dragging);
    }

    [AvaloniaFact]
    public void PressingAnUnselectedItemSelectsItInTheSameGesture()
    {
        var (window, list, target, drop) = Show(["a", "b", "c"], SelectionMode.Multiple);
        list.SelectedIndex = 0;

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(1)!), window.PointIn(target));

        Assert.Equal(["b"], list.SelectedItems!.Cast<string>());
        Assert.Equal("b", drop.PayloadTarget);
    }

    [AvaloniaFact]
    public void PressingASelectedItemKeepsTheMultipleSelection()
    {
        var (window, list, target, drop) = Show(["a", "b", "c"], SelectionMode.Multiple);
        ((CollectionDragOperation)DragDrop.GetDragOperation(list)!).DraggedItems = DraggedItems.PressedItem;
        list.Selection.Select(0);
        list.Selection.Select(2);

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(2)!), window.PointIn(target));

        Assert.Equal(["a", "c"], list.SelectedItems!.Cast<string>().Order());
        Assert.Equal("c", drop.PayloadTarget);
    }

    [AvaloniaFact]
    public void DraggingASelectedItemCarriesTheWholeSelectionInIndexOrder()
    {
        var items = new List<string> { "a", "b", "c", "d" };
        var (window, list, target, drop) = ShowSelection(items, 3, 1);

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(3)!), window.PointIn(target));

        var info = Assert.IsType<CollectionDragInfo>(drop.LastDragInfo);
        Assert.Equal(["b", "d"], info.Payloads);
        Assert.Equal(["b", "d"], drop.LastPayloads);
        Assert.Equal([new CollectionDragItem("b", items, 1, list.ContainerFromIndex(1)), new CollectionDragItem("d", items, 3, list.ContainerFromIndex(3))], info.Items);
        Assert.Same(list.ContainerFromIndex(3), info.PressedContainer);
    }

    [AvaloniaFact]
    public void DraggingAnUnselectedItemCarriesOnlyIt()
    {
        var (window, list, target, drop) = ShowSelection(["a", "b", "c"], 0, 2);

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(1)!), window.PointIn(target));

        Assert.Equal(["b"], drop.LastPayloads);
    }

    [AvaloniaFact]
    public void DraggedItemsPressedItemCarriesOnlyThePressedItem()
    {
        var (window, list, target, drop) = ShowSelection(["a", "b", "c"], 0, 2);
        ((CollectionDragOperation)DragDrop.GetDragOperation(list)!).DraggedItems = DraggedItems.PressedItem;

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(2)!), window.PointIn(target));

        Assert.Equal(["c"], drop.LastPayloads);
    }

    [AvaloniaFact]
    public void SelectedItemsScrolledOutOfViewAreCarried()
    {
        var items = Enumerable.Range(0, 40).Select(x => $"item {x}").ToList();
        var (window, list, target, drop) = ShowSelection(items);
        list.AutoScrollToSelectedItem = false;
        list.Selection.Select(0);
        list.Selection.Select(30);
        Assert.Null(list.ContainerFromIndex(30));

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(0)!), window.PointIn(target));

        var info = Assert.IsType<CollectionDragInfo>(drop.LastDragInfo);
        Assert.Equal(["item 0", "item 30"], info.Payloads);
        Assert.Equal(new CollectionDragItem("item 30", items, 30, null), info.Items[1]);
    }

    [AvaloniaFact]
    public void EveryRealizedDraggedContainerIsDragging()
    {
        var (window, list, target, drop) = ShowSelection(["a", "b", "c"], 0, 2);
        string[]? dragging = null;
        drop.Probe = _ => dragging ??= [.. list.GetRealizedContainers().Where(x => x.Classes.Contains(":dragging")).Select(x => (string)x.DataContext!)];

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(0)!), window.PointIn(target));

        Assert.NotNull(dragging);
        Assert.Equal(["a", "c"], dragging);
        Assert.DoesNotContain(list.GetRealizedContainers(), x => x.Classes.Contains(":dragging"));
    }

    [AvaloniaFact]
    public void ScrollingDuringADragMovesDraggingWithTheItems()
    {
        var items = Enumerable.Range(0, 200).Select(x => $"item {x}").ToList();
        var (window, list, target, _) = ShowSelection(items, 0, 1, 2);
        list.AutoScrollToSelectedItem = false;
        using var drag = HeldMouseDrag.Start(window, window.PointIn(list.ContainerFromIndex(1)!), window.PointIn(list.ContainerFromIndex(1)!, new Point(60, 15)));
        drag.MoveTo(window.PointIn(target));

        list.ScrollIntoView(60);
        window.UpdateLayout();
        Assert.DoesNotContain(list.GetRealizedContainers(), x => x.Classes.Contains(":dragging") && !IsDragged(x));

        list.ScrollIntoView(0);
        window.UpdateLayout();
        Assert.All([0, 1, 2], i => Assert.Contains(":dragging", list.ContainerFromIndex(i)!.Classes));
        Assert.DoesNotContain(list.GetRealizedContainers(), x => x.Classes.Contains(":dragging") && !IsDragged(x));

        drag.Release();
        Assert.DoesNotContain(list.GetRealizedContainers(), x => x.Classes.Contains(":dragging"));

        static bool IsDragged(Control container) => container.DataContext is "item 0" or "item 1" or "item 2";
    }

    [AvaloniaFact]
    public void ADraggedItemRealizedDuringTheDragIsMarkedDragging()
    {
        var items = Enumerable.Range(0, 40).Select(x => $"item {x}").ToList();
        var (window, list, target, _) = ShowSelection(items);
        list.AutoScrollToSelectedItem = false;
        list.Selection.Select(0);
        list.Selection.Select(30);
        Assert.Null(list.ContainerFromIndex(30));
        using var drag = HeldMouseDrag.Start(window, window.PointIn(list.ContainerFromIndex(0)!), window.PointIn(list.ContainerFromIndex(0)!, new Point(60, 15)));
        drag.MoveTo(window.PointIn(target));

        list.ScrollIntoView(30);
        window.UpdateLayout();

        Assert.Contains(":dragging", list.ContainerFromIndex(30)!.Classes);
        drag.Release();
        Assert.DoesNotContain(":dragging", list.ContainerFromIndex(30)!.Classes);
    }

    [AvaloniaFact]
    public void InsertingAboveDuringADragKeepsTheRecordedIndexesExact()
    {
        var items = new ObservableCollection<string> { "a", "b", "c", "d", "e" };
        var (window, list, target, drop) = ShowLive(items, 1, 3);
        using var drag = StartHeldDrag(window, list, 3, target);

        items.Insert(0, "new");
        items.Insert(0, "newer");

        var info = Assert.IsType<CollectionDragInfo>(drop.LastDragInfo);
        Assert.Equal([3, 5], info.Items.Select(x => x.Index));
        Assert.Equal(["b", "d"], info.Items.Select(x => items[x.Index!.Value]));
    }

    [AvaloniaFact]
    public void RemovingADraggedItemDuringTheDragForgetsItsIndex()
    {
        var items = new ObservableCollection<string> { "a", "b", "c", "d", "e" };
        var (window, list, target, drop) = ShowLive(items, 1, 3);
        using var drag = StartHeldDrag(window, list, 3, target);

        items.RemoveAt(1);

        Assert.Equal([null, 2], Assert.IsType<CollectionDragInfo>(drop.LastDragInfo).Items.Select(x => x.Index));
    }

    [AvaloniaFact]
    public void ACollectionThatDoesNotNotifyKeepsItsIndexes()
    {
        var items = new List<string> { "a", "b", "c", "d", "e" };
        var (window, list, target, drop) = ShowSelection(items, 1, 3);
        using var drag = StartHeldDrag(window, list, 3, target);

        items.Insert(0, "new");

        Assert.Equal([1, 3], Assert.IsType<CollectionDragInfo>(drop.LastDragInfo).Items.Select(x => x.Index));
    }

    [AvaloniaFact]
    public void ARowInsertedAboveDuringADragKeepsDraggingOnTheDraggedRows()
    {
        var items = new ObservableCollection<string>(Enumerable.Range(0, 200).Select(x => $"item {x}"));
        var (window, list, target, _) = ShowLive(items, 0, 1, 100);
        using var drag = StartHeldDrag(window, list, 1, target);

        items.Insert(0, "new");
        items.Insert(0, "newer");
        window.UpdateLayout();
        Assert.Equal(["item 0", "item 1"], DraggingRows(list));

        list.ScrollIntoView(items.IndexOf("item 100"));
        window.UpdateLayout();
        Assert.Equal(["item 100"], DraggingRows(list));

        drag.Release();
        Assert.Empty(DraggingRows(list));
    }

    [AvaloniaFact]
    public void DraggingEndsWhenTheDropBegins()
    {
        var items = new ObservableCollection<string>(Enumerable.Range(0, 10).Select(x => $"item {x}"));
        var (window, list, target, drop) = ShowLive(items, 1, 3);
        string[]? draggingAtDrop = null;
        drop.PayloadCommand = new RelayCommand(_ => draggingAtDrop = DraggingRows(list));
        using var drag = StartHeldDrag(window, list, 3, target);
        Assert.Equal(["item 1", "item 3"], DraggingRows(list));

        drag.Release();

        Assert.Equal([], draggingAtDrop!);
    }

    [AvaloniaFact]
    public void DraggedItemsDefaultsToSelectedItems() => Assert.Equal(DraggedItems.SelectedItems, new CollectionDragOperation().DraggedItems);

    [AvaloniaFact]
    public void CollectionSwapOnDropDefaultsToFalse() => Assert.False(new CollectionDragOperation().SwapOnDrop);

    [AvaloniaFact]
    public void ADragFromAFilteredViewRecordsCollectionIndexes()
    {
        var items = new List<string> { "a", "b", "c", "d", "e" };
        var list = new ListBox
        {
            ItemsSource = new List<string> { "b", "d" },
            Width = 150,
            Height = 250,
            ItemTemplate = new FuncDataTemplate<string>((_, _) => new TextBlock { Height = 30 })
        };
        DragDrop.SetDragOperation(list, new CollectionDragOperation { SourceCollection = items });
        var target = new Border { Background = Brushes.Blue, Width = 100, Height = 100 };
        var drop = new RecordingDropOperation();
        DragDrop.SetDropOperation(target, drop);
        var window = TestWindow.Show(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 50, VerticalAlignment = VerticalAlignment.Top, Children = { list, target } });

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(1)!), window.PointIn(target));

        var item = Assert.Single(Assert.IsType<CollectionDragInfo>(drop.LastDragInfo).Items);
        Assert.Equal("d", item.Item);
        Assert.Same(items, item.Collection);
        Assert.Equal(3, item.Index);
    }

    [AvaloniaFact]
    public void ASelectionFromAFilteredViewIsMappedInOneCall()
    {
        var items = new List<string> { "a", "b", "c", "d", "e", "f" };
        var (window, list, target, drop) = ShowSelection(items);
        list.ItemsSource = new List<string> { "b", "d", "f" };
        var operation = new MappingCountingDragOperation { SourceCollection = items };
        DragDrop.SetDragOperation(list, operation);
        window.UpdateLayout();
        list.Selection.Select(0);
        list.Selection.Select(2);

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(2)!), window.PointIn(target));

        var info = Assert.IsType<CollectionDragInfo>(drop.LastDragInfo);
        Assert.Equal([1, 5], info.Items.Select(x => x.Index));
        Assert.NotEmpty(operation.Calls);
        Assert.All(operation.Calls, call => Assert.Equal([0, 2], call));
    }

    [AvaloniaFact]
    public void ADragStartResolvesItsItemsOnce()
    {
        var items = new List<string> { "a", "b", "c", "d", "e", "f" };
        var (window, list, target, drop) = ShowSelection(items);
        list.ItemsSource = new List<string> { "b", "d", "f" };
        var operation = new MappingCountingDragOperation { SourceCollection = items };
        DragDrop.SetDragOperation(list, operation);
        window.UpdateLayout();
        list.Selection.Select(0);
        list.Selection.Select(2);

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(2)!), window.PointIn(target));
        Assert.Single(operation.Calls);

        list.Selection.Deselect(0);
        window.MouseDrag(window.PointIn(list.ContainerFromIndex(1)!), window.PointIn(target));
        Assert.Equal([[0, 2], [1]], operation.Calls);
        Assert.Equal(["d"], drop.LastPayloads);
    }

    [AvaloniaFact]
    public void ByDefaultTheSourceTunnelsAndIgnoresHandledPresses()
    {
        var operation = new CollectionDragOperation();

        Assert.Equal(RoutingStrategies.Tunnel, operation.Routing);
        Assert.False(operation.HandledEventsToo);
    }

    [AvaloniaTheory]
    [InlineData(null, null)]
    [InlineData(true, "b")]
    public void AnAncestorThatHandlesTunnelingPressesKeepsTheGesture(bool? handledEventsToo, string? expected)
    {
        var operation = new CollectionDragOperation();
        if (handledEventsToo is { } value)
            operation.HandledEventsToo = value;
        var items = new List<string> { "a", "b", "c" };
        var list = new ListBox
        {
            ItemsSource = items,
            Width = 150,
            Height = 250,
            ItemTemplate = new FuncDataTemplate<string>((_, _) => new TextBlock { Height = 30 })
        };
        operation.SourceCollection = items;
        DragDrop.SetDragOperation(list, operation);
        var gestureHost = new Border { Child = list };
        gestureHost.AddHandler(InputElement.PointerPressedEvent, (_, e) => e.Handled = true, RoutingStrategies.Tunnel);

        var target = new Border { Background = Brushes.Blue, Width = 100, Height = 100 };
        var drop = new RecordingDropOperation();
        DragDrop.SetDropOperation(target, drop);
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 50, VerticalAlignment = VerticalAlignment.Top, Children = { gestureHost, target } };
        var window = TestWindow.Show(panel);

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(1)!), window.PointIn(target));

        Assert.Equal(expected, drop.PayloadTarget);
    }

    private sealed class MappingCountingDragOperation : CollectionDragOperation
    {
        public List<int[]> Calls { get; } = [];

        protected override IReadOnlyList<int?> ResolveSourceIndexes(IList collection, IReadOnlyList<int> displayIndexes)
        {
            Calls.Add([.. displayIndexes]);
            return base.ResolveSourceIndexes(collection, displayIndexes);
        }
    }

    private sealed class RemovalRecordingDragOperation : CollectionDragOperation
    {
        public List<(object Collection, int[] Indexes, object?[] Items)> Calls { get; } = [];

        protected override void RemoveOriginals(IList collection, IReadOnlyList<int> indexes)
        {
            Calls.Add((collection, [.. indexes], [.. indexes.Select(i => collection[i])]));
            base.RemoveOriginals(collection, indexes);
        }
    }

    private static (Window, ListBox, Border, PayloadsRecordingDropOperation) ShowLive(ObservableCollection<string> items, params int[] selected)
    {
        var (window, list, target, drop) = ShowSelection([]);
        list.ItemsSource = items;
        list.AutoScrollToSelectedItem = false;
        DragDrop.SetDragOperation(list, new CollectionDragOperation { SourceCollection = items });
        window.UpdateLayout();
        foreach (var index in selected)
            list.Selection.Select(index);

        return (window, list, target, drop);
    }

    // A held drag from the item at pressedIndex, moved over the target so its drag info has been seen
    private static HeldMouseDrag StartHeldDrag(Window window, ListBox list, int pressedIndex, Control target)
    {
        var pressed = list.ContainerFromIndex(pressedIndex)!;
        var drag = HeldMouseDrag.Start(window, window.PointIn(pressed), window.PointIn(pressed, new Point(60, 15)));
        drag.MoveTo(window.PointIn(target));
        return drag;
    }

    private static string[] DraggingRows(ListBox list) =>
        [.. list.GetRealizedContainers().Where(x => x.IsVisible && x.Classes.Contains(":dragging")).Select(x => (string)x.DataContext!).Order()];

    private static (Window, ListBox, Border, PayloadsRecordingDropOperation) ShowSelection(List<string> items, params int[] selected)
    {
        var (window, list, target, _) = Show(items, SelectionMode.Multiple);
        var drop = new PayloadsRecordingDropOperation();
        DragDrop.SetDropOperation(target, drop);
        foreach (var index in selected)
            list.Selection.Select(index);

        return (window, list, target, drop);
    }

    private static (Window, Border, Border, CollectionDragOperation, RecordingDropOperation) ShowBorderSource()
    {
        var source = new Border { Background = Brushes.Red, Width = 100, Height = 100 };
        var operation = new CollectionDragOperation();
        DragDrop.SetDragOperation(source, operation);
        var target = new Border { Background = Brushes.Blue, Width = 100, Height = 100 };
        var drop = new RecordingDropOperation();
        DragDrop.SetDropOperation(target, drop);
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 50, VerticalAlignment = VerticalAlignment.Top, Children = { source, target } };
        return (TestWindow.Show(panel), source, target, operation, drop);
    }

    private static (Window, ListBox, Border, RecordingDropOperation) Show(List<string> items, SelectionMode selectionMode = SelectionMode.Single)
    {
        var list = new ListBox
        {
            SelectionMode = selectionMode,
            ItemsSource = items,
            Width = 150,
            Height = 250,
            ItemTemplate = new FuncDataTemplate<string>((_, _) => new TextBlock { Height = 30 })
        };
        DragDrop.SetDragOperation(list, new CollectionDragOperation { SourceCollection = items });

        var target = new Border { Background = Brushes.Blue, Width = 100, Height = 100 };
        var drop = new RecordingDropOperation();
        DragDrop.SetDropOperation(target, drop);

        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 50, VerticalAlignment = VerticalAlignment.Top, Children = { list, target } };
        return (TestWindow.Show(panel), list, target, drop);
    }
}
