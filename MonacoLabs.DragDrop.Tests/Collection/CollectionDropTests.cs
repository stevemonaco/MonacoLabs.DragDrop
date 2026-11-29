using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Xunit;
using AvaDragDrop = Avalonia.Input.DragDrop;

namespace MonacoLabs.DragDrop.Tests;

public class CollectionDropTests
{
    private static readonly string[] DropClasses = [":dropover", ":dropbefore", ":dropafter", ":droptop", ":dropbottom", ":dropleft", ":dropright", ":dropinside"];

    private static readonly string[] ZoneClasses = [":dropbefore", ":dropafter", ":dropinside"];

    [AvaloniaFact]
    public void ItemsCanBeReorderedWithinOneList()
    {
        var items = new ObservableCollection<string> { "a", "b", "c" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        DragDrop.SetDragOperation(list, new CollectionDragOperation { SourceCollection = items });

        window.MouseDrag(window.PointIn(Container(list, 2)), Top(window, Container(list, 0)));

        Assert.Equal(["c", "a", "b"], items);
    }

    [AvaloniaFact]
    public void ReorderingAnObservableCollectionMovesTheItem()
    {
        var items = new ObservableCollection<string> { "a", "b", "c" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        var changes = RecordChanges(items);
        var source = new RecordingCollectionDragOperation { SourceCollection = items };
        using var drag = window.SimulateDrag(Reorder(source, ("c", 2)));

        drag.Enter(Top(window, Container(list, 0)));
        drag.Drop(Top(window, Container(list, 0)));

        Assert.Equal(["c", "a", "b"], items);
        var change = Assert.Single(changes);
        Assert.Equal(NotifyCollectionChangedAction.Move, change.Action);
        Assert.Equal((2, 0), (change.OldStartingIndex, change.NewStartingIndex));
        var info = Assert.IsType<CollectionDropInfo>(Assert.Single(source.Completions).DropInfo);
        Assert.True(info.MovedWithinCollection);
        Assert.Equal(0, info.TargetIndex);
        Assert.Equal(1, info.TargetCount);
    }

    [AvaloniaFact]
    public void ReorderingASelectionMovesEachItemOnce()
    {
        var items = new ObservableCollection<string> { "a", "b", "c", "d", "e" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        var changes = RecordChanges(items);
        var source = new RecordingCollectionDragOperation { SourceCollection = items };
        using var drag = window.SimulateDrag(Reorder(source, ("b", 1), ("d", 3)));

        drag.Enter(Top(window, Container(list, 0)));
        drag.Drop(Top(window, Container(list, 0)));

        Assert.Equal(["b", "d", "a", "c", "e"], items);
        Assert.Equal([NotifyCollectionChangedAction.Move, NotifyCollectionChangedAction.Move], changes.Select(x => x.Action));
        var info = Assert.IsType<CollectionDropInfo>(Assert.Single(source.Completions).DropInfo);
        Assert.Equal(0, info.TargetIndex);
        Assert.Equal(2, info.TargetCount);
    }

    [AvaloniaTheory]
    [InlineData(1, 0.25)]
    [InlineData(0, 0.75)]
    public void DroppingAnItemWhereItIsChangesNothing(int container, double height)
    {
        var items = new ObservableCollection<string> { "a", "b", "c" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        var changes = RecordChanges(items);
        var source = new RecordingCollectionDragOperation { SourceCollection = items };
        var point = window.PointIn(Container(list, container), new Point(10, Container(list, container).Bounds.Height * height));
        using var drag = window.SimulateDrag(Reorder(source, ("b", 1)));

        drag.Enter(point);
        Assert.Equal(DragDropEffects.Move, drag.Drop(point));

        Assert.Equal(["a", "b", "c"], items);
        Assert.Empty(changes);
        var info = Assert.IsType<CollectionDropInfo>(Assert.Single(source.Completions).DropInfo);
        Assert.True(info.MovedWithinCollection);
        Assert.Equal(1, info.TargetIndex);
    }

    [AvaloniaFact]
    public void ADropReadsEachDraggedItemAFixedNumberOfTimes()
    {
        const int Dragged = 200;
        var source = Enumerable.Range(0, Dragged).Select(i => $"s{i}").ToList();
        var target = new ObservableCollection<string> { "a" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = target }, target);
        var operation = new CollectionDragOperation { SourceCollection = source };
        var origins = new CountingDragItems(source.Select((x, i) => new CollectionDragItem(x, source, i, null)));
        using var drag = window.SimulateDrag(DragData.For(operation, [.. source],
            new CollectionDragInfo { DragOperation = operation, Formats = [.. operation.Formats], Items = origins }));
        drag.Enter(Top(window, Container(list, 0)));
        var before = origins.Reads;

        drag.Drop(Top(window, Container(list, 0)));

        Assert.Equal(Dragged + 1, target.Count);
        Assert.InRange(origins.Reads - before, Dragged, 10 * Dragged);
    }

    [AvaloniaFact]
    public void ACollectionWithoutMoveStillInsertsAndRemoves()
    {
        var items = new List<string> { "a", "b", "c" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        var source = new RecordingCollectionDragOperation { SourceCollection = items };
        using var drag = window.SimulateDrag(Reorder(source, ("c", 2)));

        drag.Enter(Top(window, Container(list, 0)));
        drag.Drop(Top(window, Container(list, 0)));

        Assert.Equal(["c", "a", "b"], items);
        var info = Assert.IsType<CollectionDropInfo>(Assert.Single(source.Completions).DropInfo);
        Assert.False(info.MovedWithinCollection);
    }

    [AvaloniaFact]
    public void AStaleOriginIndexFallsBackToInsertAndRemove()
    {
        var items = new ObservableCollection<string> { "a", "b", "c" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        var changes = RecordChanges(items);
        var source = new RecordingCollectionDragOperation { SourceCollection = items };
        using var drag = window.SimulateDrag(Reorder(source, ("c", 0)));

        drag.Enter(Top(window, Container(list, 0)));
        drag.Drop(Top(window, Container(list, 0)));

        Assert.Equal(["c", "a", "b"], items);
        Assert.Equal([NotifyCollectionChangedAction.Add, NotifyCollectionChangedAction.Remove], changes.Select(x => x.Action));
        var info = Assert.IsType<CollectionDropInfo>(Assert.Single(source.Completions).DropInfo);
        Assert.False(info.MovedWithinCollection);
    }

    [AvaloniaFact]
    public void ADropOnAFilteredViewInsertsBeforeTheShownItemInTheCollection()
    {
        var items = new List<string> { "a", "b", "c", "d", "e" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, new List<string> { "b", "d" });

        DropOn(window, Top(window, Container(list, 1)));

        Assert.Equal(["a", "b", "c", "x", "d", "e"], items);
    }

    [AvaloniaFact]
    public void ADropAfterTheLastShownItemInsertsAfterItInTheCollection()
    {
        var items = new List<string> { "a", "b", "c", "d", "e" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, new List<string> { "b", "d" });

        DropOn(window, Bottom(window, Container(list, 1)));

        Assert.Equal(["a", "b", "c", "d", "x", "e"], items);
    }

    [AvaloniaFact]
    public void AListBoundToItsTargetKeepsDisplayIndexes()
    {
        var items = new List<string> { "a", "b", "c" };
        var (window, list) = ShowList(new IndexMappingSpyDropOperation { TargetCollection = items }, items);

        DropOn(window, Top(window, Container(list, 2)));

        Assert.Equal(["a", "b", "x", "c"], items);
        Assert.Empty(((IndexMappingSpyDropOperation)DragDrop.GetDropOperation(list)!).Mapped);
    }

    [AvaloniaFact]
    public void HoveringOneRowMapsItOnce()
    {
        var items = new List<string> { "a", "b", "c", "d", "e" };
        var operation = new IndexMappingSpyDropOperation { TargetCollection = items };
        var (window, list) = ShowList(operation, new List<string> { "b", "d" });
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(Top(window, Container(list, 1)));
        drag.Over(Top(window, Container(list, 1)));
        drag.Over(Top(window, Container(list, 1)));
        drag.Drop(Top(window, Container(list, 1)));

        Assert.Equal([1], operation.Mapped);
        Assert.Equal(["a", "b", "c", "x", "d", "e"], items);
    }

    [AvaloniaFact]
    public void ReturningToARowReusesItsMapping()
    {
        var items = new List<string> { "a", "b", "c", "d", "e" };
        var operation = new IndexMappingSpyDropOperation { TargetCollection = items };
        var (window, list) = ShowList(operation, new List<string> { "b", "d" });
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(Top(window, Container(list, 1)));
        drag.Over(Top(window, Container(list, 0)));
        drag.Over(Top(window, Container(list, 1)));
        drag.Over(Top(window, Container(list, 0)));

        Assert.Equal([1, 0], operation.Mapped);
    }

    [AvaloniaFact]
    public void ANewHoverMapsAgain()
    {
        var items = new List<string> { "a", "b", "c", "d", "e" };
        var operation = new IndexMappingSpyDropOperation { TargetCollection = items };
        var (window, list) = ShowList(operation, new List<string> { "b", "d" });
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(Top(window, Container(list, 1)));
        drag.Leave(Top(window, Container(list, 1)));
        drag.Enter(Top(window, Container(list, 1)));

        Assert.Equal([1, 1], operation.Mapped);
    }

    [AvaloniaFact]
    public void AChangeToTheCollectionDuringAHoverMapsAgain()
    {
        var items = new ObservableCollection<string> { "a", "b", "c", "d", "e" };
        var operation = new IndexMappingSpyDropOperation { TargetCollection = items };
        var (window, list) = ShowList(operation, new List<string> { "b", "d" });
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(Top(window, Container(list, 1)));
        items.Move(4, 0);
        drag.Drop(Top(window, Container(list, 1)));

        Assert.Equal([1, 1], operation.Mapped);
        Assert.Equal(["e", "a", "b", "c", "x", "d"], items);
    }

    [AvaloniaFact]
    public void AChangeToTheShownItemsDuringAHoverMapsAgain()
    {
        var items = new List<string> { "a", "b", "c", "d", "e" };
        var shown = new ObservableCollection<string> { "b", "d" };
        var operation = new IndexMappingSpyDropOperation { TargetCollection = items };
        var (window, list) = ShowList(operation, shown);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        var point = Top(window, Container(list, 1));
        drag.Enter(point);
        shown[1] = "e";
        window.UpdateLayout();
        drag.Drop(point);

        Assert.Equal([1, 1], operation.Mapped);
        Assert.Equal(["a", "b", "c", "d", "x", "e"], items);
    }

    [AvaloniaFact]
    public void ACountChangeInACollectionThatDoesNotNotifyMapsAgain()
    {
        var items = new List<string> { "a", "b", "c", "d", "e" };
        var operation = new IndexMappingSpyDropOperation { TargetCollection = items };
        var (window, list) = ShowList(operation, new List<string> { "b", "d" });
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(Top(window, Container(list, 1)));
        items.Insert(0, "z");
        drag.Drop(Top(window, Container(list, 1)));

        Assert.Equal([1, 1], operation.Mapped);
        Assert.Equal(["z", "a", "b", "c", "x", "d", "e"], items);
    }

    [AvaloniaFact]
    public void ASortedTargetAppendsAndShowsNoInsertionLine()
    {
        var items = new List<string> { "a", "b", "c" };
        var operation = new CollectionDropOperation { TargetCollection = items, ItemOrder = ItemOrder.Sorted };
        var (window, list) = ShowList(operation, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(Top(window, Container(list, 1)));

        Assert.True(operation.DropAdorner!.IsAttached);
        Assert.False(operation.ItemDropAdorner!.IsAttached);
        Assert.All(Containers(list), c => Assert.DoesNotContain(c.Classes, x => x.StartsWith(":drop")));

        drag.Drop(Top(window, Container(list, 1)));
        Assert.Equal(["a", "b", "c", "x"], items);
    }

    [AvaloniaFact]
    public void ASortedTargetIsNotMeantForItsOwnDrags()
    {
        var items = new ObservableCollection<string> { "a", "b", "c" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items, ItemOrder = ItemOrder.Sorted }, items);
        DragDrop.SetDragOperation(list, new CollectionDragOperation { SourceCollection = items });

        window.MouseDrag(window.PointIn(Container(list, 0)), Bottom(window, Container(list, 2)));

        Assert.Equal(["a", "b", "c"], items);
    }

    [AvaloniaFact]
    public void ItemOrderDefaultsToPositional() => Assert.Equal(ItemOrder.Positional, new CollectionDropOperation().ItemOrder);

    [AvaloniaFact]
    public void ItemFlowDefaultsToAuto() => Assert.Equal(ItemFlow.Auto, new CollectionDropOperation().ItemFlow);

    [AvaloniaFact]
    public void DropModeDefaultsToInsert() => Assert.Equal(DropMode.Insert, new CollectionDropOperation().DropMode);

    [AvaloniaFact]
    public void OntoActionDefaultsToCommand() => Assert.Equal(OntoAction.Command, new CollectionDropOperation().OntoAction);

    [AvaloniaFact]
    public void TheFlowPropertyOverridesTheInferredFlow()
    {
        var operation = new CollectionDropOperation();
        var (_, list) = ShowList(operation, new List<string> { "a", "b" });
        list.ItemsPanel = new FuncTemplate<Panel?>(() => new VirtualizingStackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal });
        list.UpdateLayout();
        Assert.Equal(ItemFlow.Horizontal, operation.ResolveItemFlow());

        operation.ItemFlow = ItemFlow.VerticalWrap;

        Assert.Equal(ItemFlow.VerticalWrap, operation.ResolveItemFlow());
    }

    [AvaloniaFact]
    public void InsertingBeforeTheSelectedItemKeepsTheContainersInStep()
    {
        var items = new ObservableCollection<string> { "a", "b", "c" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        DragDrop.SetDragOperation(list, new CollectionDragOperation { SourceCollection = items, AllowedEffects = DragDropEffects.Move | DragDropEffects.Copy });

        window.MouseDrag(window.PointIn(Container(list, 2)), Top(window, Container(list, 0)), RawInputModifiers.Control);
        window.UpdateLayout();

        Assert.Equal(["c", "a", "b", "c"], items);
        Assert.Equal(items, ShownItems(list));
    }

    [AvaloniaFact]
    public void ADropLeavesAutoScrollToSelectedItemAsItWas()
    {
        var items = new ObservableCollection<string> { "a", "b", "c" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        DragDrop.SetDragOperation(list, new CollectionDragOperation { SourceCollection = items });

        window.MouseDrag(window.PointIn(Container(list, 2)), Top(window, Container(list, 0)));

        Assert.True(list.AutoScrollToSelectedItem);
        Assert.False(list.IsSet(SelectingItemsControl.AutoScrollToSelectedItemProperty));
    }

    [AvaloniaFact]
    public void TheHoveredContainerIsTheItemContainerUnderThePointer()
    {
        var items = new List<string> { "a", "b", "c" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(window.PointIn(Container(list, 1)));
        Assert.Contains(":dropover", Container(list, 1).Classes);

        drag.Over(Below(window, list));
        Assert.All(Containers(list), c => Assert.DoesNotContain(":dropover", c.Classes));
        Assert.Contains(":dropover", list.Classes);
    }

    [AvaloniaFact]
    public void TheTopHalfOfAContainerIsBeforeItAndTheBottomHalfAfterIt()
    {
        var items = new List<string> { "a", "b", "c" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        var container = Container(list, 1);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(window.PointIn(container, new Point(10, container.Bounds.Height / 2 - 1)));
        Assert.Contains(":droptop", container.Classes);

        drag.Over(window.PointIn(container, new Point(10, container.Bounds.Height / 2 + 1)));
        Assert.Contains(":dropbottom", container.Classes);
        Assert.DoesNotContain(":droptop", container.Classes);
    }

    [AvaloniaTheory]
    [InlineData(0.25, 0.9, "a,x,b,c")]
    [InlineData(0.75, 0.1, "a,b,x,c")]
    public void AHorizontalListSplitsItemsLeftAndRight(double fromLeft, double fromTop, string expected)
    {
        var items = new List<string> { "a", "b", "c" };
        var (window, list) = ShowFlowList(new CollectionDropOperation { TargetCollection = items }, items, () => new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal });
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(OnScreen(window, Container(list, 1), fromLeft, fromTop));
        drag.Drop(OnScreen(window, Container(list, 1), fromLeft, fromTop));

        Assert.Equal(expected, string.Join(",", items));
    }

    [AvaloniaTheory]
    [InlineData(0.75, 0.9, "a,x,b,c")]
    [InlineData(0.25, 0.1, "a,b,x,c")]
    public void RightToLeftMirrorsTheZones(double fromLeft, double fromTop, string expected)
    {
        var items = new List<string> { "a", "b", "c" };
        var (window, list) = ShowFlowList(new CollectionDropOperation { TargetCollection = items }, items, () => new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal });
        list.FlowDirection = FlowDirection.RightToLeft;
        window.UpdateLayout();
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(OnScreen(window, Container(list, 1), fromLeft, fromTop));
        drag.Drop(OnScreen(window, Container(list, 1), fromLeft, fromTop));

        Assert.Equal(expected, string.Join(",", items));
    }

    [AvaloniaTheory]
    [InlineData(Avalonia.Layout.Orientation.Horizontal, 0.75, 0.1, "a,b,x,c")]
    [InlineData(Avalonia.Layout.Orientation.Horizontal, 0.25, 0.9, "a,x,b,c")]
    [InlineData(Avalonia.Layout.Orientation.Vertical, 0.1, 0.75, "a,b,x,c")]
    [InlineData(Avalonia.Layout.Orientation.Vertical, 0.9, 0.25, "a,x,b,c")]
    public void AWrappingListSplitsItemsAlongTheLine(Avalonia.Layout.Orientation orientation, double fromLeft, double fromTop, string expected)
    {
        var items = new List<string> { "a", "b", "c" };
        var (window, list) = ShowFlowList(new CollectionDropOperation { TargetCollection = items }, items, () => new WrapPanel { Orientation = orientation });
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(OnScreen(window, Container(list, 1), fromLeft, fromTop));
        drag.Drop(OnScreen(window, Container(list, 1), fromLeft, fromTop));

        Assert.Equal(expected, string.Join(",", items));
    }

    [AvaloniaTheory]
    [InlineData(Avalonia.Layout.Orientation.Horizontal, 0.25)]
    [InlineData(Avalonia.Layout.Orientation.Horizontal, 0.75)]
    [InlineData(Avalonia.Layout.Orientation.Vertical, 0.25)]
    [InlineData(Avalonia.Layout.Orientation.Vertical, 0.75)]
    public void TheGapBetweenTwoItemsInsertsBetweenThem(Avalonia.Layout.Orientation orientation, double fraction)
    {
        var items = new List<string> { "a", "b", "c" };
        var (window, list) = ShowFlowList(new CollectionDropOperation { TargetCollection = items }, items, () => new StackPanel { Orientation = orientation, Spacing = 20 });
        var a = ScreenBounds(window, Container(list, 0));
        var b = ScreenBounds(window, Container(list, 1));

        DropOn(window, orientation == Avalonia.Layout.Orientation.Horizontal
            ? new Point(a.Right + (b.X - a.Right) * fraction, a.Center.Y)
            : new Point(a.Center.X, a.Bottom + (b.Y - a.Bottom) * fraction));

        Assert.Equal(["a", "x", "b", "c"], items);
    }

    [AvaloniaTheory]
    [InlineData(0.25, "a,x,b,c,d")]
    [InlineData(0.75, "a,b,c,x,d")]
    public void TheGapBetweenLinesUsesTheNearestLine(double fraction, string expected)
    {
        var items = new List<string> { "a", "b", "c", "d" };
        var (window, list) = ShowFlowList(new CollectionDropOperation { TargetCollection = items }, items, () => new WrapPanel { ItemWidth = 70, LineSpacing = 20 });
        var a = ScreenBounds(window, Container(list, 0));
        var c = ScreenBounds(window, Container(list, 2));

        DropOn(window, new Point(a.X + a.Width * 0.75, a.Bottom + (c.Y - a.Bottom) * fraction));

        Assert.Equal(expected, string.Join(",", items));
    }

    [AvaloniaTheory]
    [InlineData(1.5, 0.5)]
    [InlineData(1.5, 1.8)]
    public void PastTheLastItemAppends(double fromLeft, double fromTop)
    {
        var items = new List<string> { "a", "b", "c" };
        DropEventArgs? args = null;
        var operation = new CollectionDropOperation { TargetCollection = items, PayloadCommand = Record(a => args = a) };
        var (window, list) = ShowFlowList(operation, items, () => new WrapPanel { ItemWidth = 70, LineSpacing = 20 });

        DropOn(window, OnScreen(window, Container(list, 2), fromLeft, fromTop));

        Assert.Null(args?.Location?.Index);
        Assert.Equal(["a", "b", "c", "x"], items);
    }

    [AvaloniaTheory]
    [InlineData(false, 0.2, ":dropbefore")]
    [InlineData(false, 0.5, ":dropinside")]
    [InlineData(false, 0.8, ":dropafter")]
    [InlineData(true, 0.2, ":dropbefore")]
    [InlineData(true, 0.5, ":dropinside")]
    [InlineData(true, 0.8, ":dropafter")]
    public void InsertOrOntoSplitsItemsIntoQuarters(bool horizontal, double fraction, string expected)
    {
        var items = new List<string> { "a", "b", "c" };
        var operation = new CollectionDropOperation { TargetCollection = items, DropMode = DropMode.InsertOrOnto, PayloadCommand = new RelayCommand(_ => { }) };
        var orientation = horizontal ? Avalonia.Layout.Orientation.Horizontal : Avalonia.Layout.Orientation.Vertical;
        var (window, list) = ShowFlowList(operation, items, () => new StackPanel { Orientation = orientation });
        var container = Container(list, 1);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(horizontal ? OnScreen(window, container, fraction, 0.5) : OnScreen(window, container, 0.5, fraction));

        Assert.Equal([expected], container.Classes.Where(ZoneClasses.Contains));
    }

    [AvaloniaTheory]
    [InlineData(0.05)]
    [InlineData(0.5)]
    [InlineData(0.95)]
    public void OntoModeMakesTheWholeItemOnto(double fraction)
    {
        var items = new List<string> { "a", "b", "c" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items, DropMode = DropMode.Onto, PayloadCommand = new RelayCommand(_ => { }) }, items);
        var container = Container(list, 1);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(OnScreen(window, container, 0.5, fraction));

        Assert.Equal([":dropinside"], container.Classes.Where(ZoneClasses.Contains));
    }

    [AvaloniaTheory]
    [InlineData(DropMode.Onto, 0.25)]
    [InlineData(DropMode.Onto, 0.75)]
    [InlineData(DropMode.InsertOrOnto, 0.25)]
    [InlineData(DropMode.InsertOrOnto, 0.75)]
    public void TheGapsBetweenItemsStillInsertInOntoModes(DropMode mode, double fraction)
    {
        var items = new List<string> { "a", "b", "c", "d" };
        var operation = new CollectionDropOperation { TargetCollection = items, DropMode = mode };
        var (window, list) = ShowFlowList(operation, items, () => new WrapPanel { ItemWidth = 70, LineSpacing = 20 });
        var a = ScreenBounds(window, Container(list, 0));
        var c = ScreenBounds(window, Container(list, 2));

        // Along the line, inside the middle zone InsertOrOnto would make onto over an item
        DropOn(window, new Point(a.X + a.Width * 0.4, a.Bottom + (c.Y - a.Bottom) * fraction));

        Assert.Equal(fraction < 0.5 ? "x,a,b,c,d" : "a,b,x,c,d", string.Join(",", items));
    }

    [AvaloniaFact]
    public void AnOntoLocationCarriesTheHoveredItemAndItsIndex()
    {
        var items = new List<string> { "a", "b", "c", "d" };
        DropEventArgs? args = null;
        var operation = new CollectionDropOperation { TargetCollection = items, DropMode = DropMode.Onto, PayloadCommand = Record(a => args = a) };
        var (window, list) = ShowList(operation, new List<string> { "b", "d" });

        DropOn(window, window.PointIn(Container(list, 1)));

        Assert.Equal(DropTargetOffset.OnTarget, args?.Offset);
        Assert.Equal(3, args?.Location?.Index);
        Assert.Equal("d", args?.Location?.Item);
    }

    [AvaloniaFact]
    public void AnInsertLocationHasNoItem()
    {
        var items = new List<string> { "a", "b" };
        DropEventArgs? args = null;
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items, PayloadCommand = Record(a => args = a) }, items);

        DropOn(window, Top(window, Container(list, 1)));

        Assert.Equal(1, args?.Location?.Index);
        Assert.Null(args?.Location?.Item);
    }

    [AvaloniaFact]
    public void DroppingAnItemOntoItselfIsRejected()
    {
        var items = new List<string> { "a", "b", "c" };
        var source = new CollectionDragOperation { SourceCollection = items };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items, DropMode = DropMode.Onto, PayloadCommand = new RelayCommand(_ => { }) }, items);
        using var drag = window.SimulateDrag(Reorder(source, ("b", 1)));

        Assert.Equal(DragDropEffects.None, drag.Enter(window.PointIn(Container(list, 1))));
        Assert.Equal(DragDropEffects.Move, drag.Over(window.PointIn(Container(list, 0))));
    }

    [AvaloniaFact]
    public void AnOntoCommandDropTransfersNothingAndRunsTheCommand()
    {
        var items = new List<string> { "a", "b", "c" };
        DropEventArgs? args = null;
        var operation = new CollectionDropOperation { TargetCollection = items, DropMode = DropMode.Onto, PayloadCommand = Record(a => args = a) };
        var (window, list) = ShowList(operation, items);
        var source = new RecordingCollectionDragOperation();
        using var drag = window.SimulateDrag(DragData.For(source, "x"));

        drag.Enter(window.PointIn(Container(list, 1)));
        Assert.Equal(DragDropEffects.Move, drag.Drop(window.PointIn(Container(list, 1))));

        Assert.Equal(["a", "b", "c"], items);
        Assert.Equal(["x"], args?.Items);
        Assert.Equal("b", args?.Location?.Item);
        var info = Assert.IsType<CollectionDropInfo>(Assert.Single(source.Completions).DropInfo);
        Assert.Same(items, info.TargetCollection);
        Assert.Equal(1, info.TargetIndex);
        Assert.Equal(0, info.TargetCount);
    }

    [AvaloniaFact]
    public void AReplaceDropReplacesTheItemAndReportsIt()
    {
        var items = new ObservableCollection<string> { "a", "b", "c" };
        DropEventArgs? args = null;
        var operation = new CollectionDropOperation { TargetCollection = items, DropMode = DropMode.Onto, OntoAction = OntoAction.Replace, PayloadCommand = Record(a => args = a) };
        var (window, list) = ShowList(operation, items);
        var source = new RecordingCollectionDragOperation();
        using var drag = window.SimulateDrag(DragData.For(source, "x"));

        drag.Enter(window.PointIn(Container(list, 1)));
        Assert.Equal(DragDropEffects.Move, drag.Drop(window.PointIn(Container(list, 1))));

        Assert.Equal(["a", "x", "c"], items);
        Assert.Equal("b", args?.Location?.Item);
        var info = Assert.IsType<CollectionDropInfo>(Assert.Single(source.Completions).DropInfo);
        Assert.True(info.IsReplace);
        Assert.Equal("b", info.ReplacedPayload);
        Assert.Equal(1, info.TargetIndex);
        Assert.Equal(1, info.TargetCount);
        Assert.Same(list, info.HoveredControl);
        Assert.Null(info.TargetContainer);
    }

    [AvaloniaFact]
    public void ReplaceRejectsSeveralPayloadsOverAnItem()
    {
        var items = new List<string> { "a", "b", "c" };
        var operation = new CollectionDropOperation { TargetCollection = items, DropMode = DropMode.InsertOrOnto, OntoAction = OntoAction.Replace };
        var (window, list) = ShowList(operation, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), ["x", "y"]));

        Assert.Equal(DragDropEffects.None, drag.Enter(window.PointIn(Container(list, 1))));
        Assert.Null(operation.ErrorMessage);
        Assert.Equal(DragDropEffects.Move, drag.Over(OnScreen(window, Container(list, 1), 0.5, 0.1)));
    }

    [AvaloniaFact]
    public void AnInsertIsNotAReplace()
    {
        var items = new List<string> { "a", "b" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items, DropMode = DropMode.InsertOrOnto, OntoAction = OntoAction.Replace }, items);
        var source = new RecordingCollectionDragOperation();
        using var drag = window.SimulateDrag(DragData.For(source, "x"));

        drag.Enter(OnScreen(window, Container(list, 1), 0.5, 0.1));
        drag.Drop(OnScreen(window, Container(list, 1), 0.5, 0.1));

        Assert.Equal(["a", "x", "b"], items);
        var info = Assert.IsType<CollectionDropInfo>(Assert.Single(source.Completions).DropInfo);
        Assert.False(info.IsReplace);
        Assert.Null(info.ReplacedPayload);
    }

    [AvaloniaFact]
    public void AValidDropOntoAnItemOutlinesOnlyTheItem()
    {
        var items = new List<string> { "a", "b", "c" };
        var operation = new CollectionDropOperation { TargetCollection = items, DropMode = DropMode.InsertOrOnto, PayloadCommand = new RelayCommand(_ => { }) };
        var (window, list) = ShowList(operation, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(window.PointIn(Container(list, 1)));
        Assert.False(operation.DropAdorner!.IsAttached);
        Assert.True(operation.ItemDropAdorner!.IsAttached);

        drag.Over(OnScreen(window, Container(list, 1), 0.5, 0.1));
        Assert.True(operation.DropAdorner.IsAttached);
    }

    [AvaloniaFact]
    public void ARejectedDropOntoAnItemKeepsTheTargetsErrorHighlight()
    {
        var items = new List<string> { "a", "b", "c" };
        var operation = new ProbingCollectionDropOperation { TargetCollection = items, DropMode = DropMode.Onto, PayloadCommand = new RelayCommand(_ => { }), Rejection = "No" };
        var (window, list) = ShowList(operation, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(window.PointIn(Container(list, 1)));

        Assert.True(operation.DropAdorner!.IsAttached);
        Assert.Contains(":error", operation.DropAdorner.Classes);
    }

    [AvaloniaFact]
    public void AnOntoDropWithoutACommandIsInvalid()
    {
        var items = new List<string> { "a", "b", "c" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items, DropMode = DropMode.InsertOrOnto }, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        Assert.Equal(DragDropEffects.None, drag.Enter(window.PointIn(Container(list, 1))));
        Assert.Equal(DragDropEffects.Move, drag.Over(OnScreen(window, Container(list, 1), 0.5, 0.1)));
    }

    [AvaloniaFact]
    public void WithoutAHoveredContainerTheDropAppendsAfterTheItems()
    {
        var items = new List<string> { "a", "b" };
        DropEventArgs? args = null;
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items, PayloadCommand = Record(a => args = a) }, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(Below(window, list));
        drag.Drop(Below(window, list));

        Assert.Equal(DropTargetOffset.AfterTarget, args?.Offset);
        Assert.Null(args?.Location?.Index);
        Assert.Equal(["a", "b", "x"], items);
    }

    [AvaloniaFact]
    public void TheHoveredContainerHasTheDropPseudoClassesOnlyWhileTheDropIsValid()
    {
        var items = new List<string> { "a", "b", "c" };
        var operation = new ProbingCollectionDropOperation { TargetCollection = items, Rejection = "No" };
        var (window, list) = ShowList(operation, items);
        var container = Container(list, 1);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(Top(window, container));
        Assert.DoesNotContain(container.Classes, DropClasses.Contains);

        operation.Rejection = null;
        drag.Over(Top(window, container));
        Assert.Equal([":dropbefore", ":dropover", ":droptop"], container.Classes.Where(DropClasses.Contains).Order());
    }

    [AvaloniaTheory]
    [InlineData(false, 0.25, ":dropbefore,:dropleft,:dropover")]
    [InlineData(false, 0.75, ":dropafter,:dropover,:dropright")]
    [InlineData(true, 0.25, ":dropafter,:dropleft,:dropover")]
    [InlineData(true, 0.75, ":dropbefore,:dropover,:dropright")]
    public void HorizontalFlowsSetBeforeAfterAndPhysicalClasses(bool rightToLeft, double fromLeft, string expected)
    {
        var items = new List<string> { "a", "b", "c" };
        var operation = new CollectionDropOperation { TargetCollection = items };
        var (window, list) = ShowFlowList(operation, items, () => new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal });
        if (rightToLeft)
        {
            list.FlowDirection = FlowDirection.RightToLeft;
            window.UpdateLayout();
        }
        var container = Container(list, 1);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(OnScreen(window, container, fromLeft, 0.5));

        Assert.Equal(expected, string.Join(",", container.Classes.Where(DropClasses.Contains).Order()));
        Assert.Equal(ItemFlow.Horizontal, operation.ItemDropAdorner?.Flow);
    }

    [AvaloniaFact]
    public void MovingToAnotherContainerClearsThePreviousOne()
    {
        var items = new List<string> { "a", "b", "c" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(Top(window, Container(list, 0)));
        drag.Over(Bottom(window, Container(list, 2)));

        Assert.DoesNotContain(Container(list, 0).Classes, DropClasses.Contains);
        Assert.Contains(":dropbottom", Container(list, 2).Classes);
    }

    [AvaloniaFact]
    public void TheInsertionAdornerFollowsTheHoveredContainer()
    {
        var items = new List<string> { "a", "b", "c" };
        var operation = new ProbingCollectionDropOperation { TargetCollection = items };
        var (window, list) = ShowList(operation, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));
        var adorner = operation.ItemDropAdorner!;

        drag.Enter(Top(window, Container(list, 0)));
        Assert.Same(Container(list, 0), adorner.TargetControl);
        Assert.Equal(DropTargetOffset.BeforeTarget, adorner.Offset);
        Assert.True(adorner.IsAttached);
        Assert.True(adorner.IsDropValid);

        operation.Rejection = "No";
        drag.Over(Bottom(window, Container(list, 2)));
        Assert.Same(Container(list, 2), adorner.TargetControl);
        Assert.Equal(DropTargetOffset.AfterTarget, adorner.Offset);
        Assert.True(adorner.IsAttached);
        Assert.False(adorner.IsDropValid);
    }

    [AvaloniaFact]
    public void AttachingWithoutAnItemAdornerCreatesAnInsertionAdorner()
    {
        var created = new CollectionDropOperation();
        var custom = new DropInsertionAdorner();
        var given = new CollectionDropOperation { ItemDropAdorner = custom };

        created.Attach(new ListBox());
        given.Attach(new ListBox());

        Assert.IsType<DropInsertionAdorner>(created.ItemDropAdorner);
        Assert.Same(custom, given.ItemDropAdorner);
    }

    [AvaloniaFact]
    public void EnterAndOverBothRunTheHoverAndAreHandledOnlyWhenValid()
    {
        var items = new List<string> { "a", "b", "c" };
        var operation = new ProbingCollectionDropOperation { TargetCollection = items };
        var (window, list) = ShowList(operation, items);
        var handled = new List<bool>();
        foreach (var routedEvent in new[] { AvaDragDrop.DragEnterEvent, AvaDragDrop.DragOverEvent })
            window.AddHandler(routedEvent, (_, e) => handled.Add(e.Handled), handledEventsToo: true);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        drag.Enter(Top(window, Container(list, 0)));
        Assert.Contains(":droptop", Container(list, 0).Classes);

        drag.Over(Top(window, Container(list, 1)));
        Assert.Contains(":droptop", Container(list, 1).Classes);

        operation.Rejection = "No";
        drag.Over(Top(window, Container(list, 1)));

        Assert.Equal([true, true, false], handled);
    }

    [AvaloniaFact]
    public void TheLocationIsInTheTargetCollection()
    {
        var target = new List<string>();
        DropEventArgs? args = null;
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = target, PayloadCommand = Record(a => args = a) }, new List<string> { "a" });

        DropOn(window, Top(window, Container(list, 0)));

        Assert.Same(target, args?.Location?.Collection);
    }

    [AvaloniaFact]
    public void WithoutATargetCollectionNothingIsInsertedAndTheLocationIsInTheItemsSource()
    {
        var items = new List<string> { "a" };
        DropEventArgs? args = null;
        var (window, list) = ShowList(new CollectionDropOperation { PayloadCommand = Record(a => args = a) }, items);

        DropOn(window, Top(window, Container(list, 0)));

        Assert.Equal(["a"], items);
        Assert.Same(items, args?.Location?.Collection);
    }

    [AvaloniaFact]
    public void WithoutAnyListThereIsNoLocation()
    {
        DropEventArgs? args = null;
        var (window, list) = ShowList(new CollectionDropOperation { PayloadCommand = Record(a => args = a) }, Enumerate("a"));

        DropOn(window, Top(window, Container(list, 0)));

        Assert.NotNull(args);
        Assert.Null(args.Location);
    }

    [AvaloniaTheory]
    [InlineData(0.25, 1)]
    [InlineData(0.75, 2)]
    public void TheLocationIndexIsTheContainersIndexOrTheNextOne(double height, int index)
    {
        var items = new List<string> { "a", "b", "c" };
        DropEventArgs? args = null;
        var (window, list) = ShowList(new CollectionDropOperation { PayloadCommand = Record(a => args = a) }, items);
        var container = Container(list, 1);

        DropOn(window, window.PointIn(container, new Point(10, container.Bounds.Height * height)));

        Assert.Equal(index, args?.Location?.Index);
    }

    [AvaloniaFact]
    public void TheStructuralCheckRunsFirstAndItsMessageWins()
    {
        var items = new List<string> { "a" };
        var operation = new ProbingCollectionDropOperation { TargetCollection = items, StructuralRejection = "Not at this spot", AcceptsAll = true };
        var (window, list) = ShowList(operation, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        Assert.Equal(DragDropEffects.None, drag.Enter(Top(window, Container(list, 0))));
        Assert.Equal("Not at this spot", operation.ErrorMessage);
        Assert.Equal(0, operation.CanDropCalls);

        operation.StructuralRejection = null;
        operation.AcceptsAll = false;
        operation.Rejection = "Not this item";
        Assert.Equal(DragDropEffects.None, drag.Over(Top(window, Container(list, 0))));
        Assert.Equal("Not this item", operation.ErrorMessage);
    }

    [AvaloniaTheory]
    [InlineData(0.25, new[] { "a", "x", "b" }, 1)]
    [InlineData(-1, new[] { "a", "b", "x" }, 2)]
    public void AnAcceptedDropInsertsThenCompletesWithWhereItLanded(double height, string[] expected, int index)
    {
        var items = new ObservableCollection<string> { "a", "b" };
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        var container = Container(list, 1);
        var source = new InsertionCheckingDragOperation(items);
        var point = height < 0 ? Below(window, list) : window.PointIn(container, new Point(10, container.Bounds.Height * height));
        using var drag = window.SimulateDrag(DragData.For(source, "x"));

        drag.Enter(point);
        drag.Drop(point);

        Assert.Equal(expected, items);
        var info = Assert.IsType<CollectionDropInfo>(Assert.Single(source.Completions).DropInfo);
        Assert.True(source.InsertedBeforeCompletion);
        Assert.Same(items, info.TargetCollection);
        Assert.Equal(index, info.TargetIndex);
        Assert.Same(height < 0 ? null : container, info.TargetContainer);
        Assert.Null(info.TargetParent);
    }

    [AvaloniaFact]
    public void ASubclassCanTransferWithoutATargetCollection()
    {
        var items = new List<string> { "a" };
        var (window, list) = ShowList(new TransferringCollectionDropOperation(), items);

        DropOn(window, Top(window, Container(list, 0)));

        Assert.Equal(["x", "a"], items);
    }

    [AvaloniaFact]
    public void ATransferringDropAlsoRunsTheCommandWithThePayloadOffsetAndLocation()
    {
        var items = new List<string> { "a", "b" };
        DropEventArgs? args = null;
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items, PayloadCommand = Record(a => args = a) }, items);

        DropOn(window, Top(window, Container(list, 1)));

        Assert.Equal(["a", "x", "b"], items);
        Assert.Equal(["x"], args?.Items);
        Assert.Equal(DropTargetOffset.BeforeTarget, args?.Offset);
        Assert.Equal(1, args?.Location?.Index);
        Assert.False(args?.IsPlatformDrop);
    }

    [AvaloniaFact]
    public void APlatformDropRunsTheCommandAtTheItemsSourceLocationAndInsertsNothing()
    {
        var items = new List<string> { "a", "b" };
        DropEventArgs? args = null;
        var operation = new CollectionDropOperation { AcceptedFormats = [PlatformFormats.Text], PayloadCommand = Record(a => args = a) };
        var (window, list) = ShowList(operation, items);
        var item = new DataTransferItem();
        item.SetText("hello");
        var data = new DataTransfer();
        data.Add(item);
        using var drag = window.SimulateDrag(data);

        drag.Enter(Top(window, Container(list, 1)));
        drag.Drop(Top(window, Container(list, 1)));

        Assert.True(args?.IsPlatformDrop);
        Assert.Equal(["hello"], args?.Items);
        Assert.Equal(DropTargetOffset.BeforeTarget, args?.Offset);
        Assert.Same(items, args?.Location?.Collection);
        Assert.Equal(1, args?.Location?.Index);
        Assert.Equal(["a", "b"], items);
    }

    [AvaloniaFact]
    public void ADropClearsTheHoverAndTheAdorners()
    {
        var items = new List<string> { "a", "b" };
        var operation = new ProbingCollectionDropOperation { TargetCollection = items };
        var (window, list) = ShowList(operation, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));
        drag.Enter(Top(window, Container(list, 1)));

        drag.Drop(Top(window, Container(list, 1)));

        AssertCleared(operation, list);
    }

    [AvaloniaFact]
    public void ALeaveClearsTheHoverAndTheAdorners()
    {
        var items = new List<string> { "a", "b" };
        var operation = new ProbingCollectionDropOperation { TargetCollection = items };
        var (window, list) = ShowList(operation, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));
        drag.Enter(Top(window, Container(list, 1)));
        Assert.NotNull(operation.Location);

        drag.Leave(Top(window, Container(list, 1)));

        AssertCleared(operation, list);
    }

    [AvaloniaFact]
    public void ADragThatStopsBeingMeantForTheTargetClearsTheHover()
    {
        var items = new List<string> { "a", "b" };
        var operation = new ProbingCollectionDropOperation { TargetCollection = items };
        var (window, list) = ShowList(operation, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));
        drag.Enter(Top(window, Container(list, 1)));

        using var other = window.SimulateDrag(DragData.For(new CollectionDragOperation { Formats = ["other"] }, "x"));
        Assert.Equal(DragDropEffects.None, other.Over(Top(window, Container(list, 1))));

        AssertCleared(operation, list);
    }

    [AvaloniaFact]
    public void ADragOverTheTargetsOwnSurfaceIsAccepted()
    {
        var items = new List<string>();
        var target = new Border { Width = 200, Height = 200, Background = Brushes.Blue, Child = new Border { Width = 40, Height = 40 } };
        DragDrop.SetDropOperation(target, new CollectionDropOperation { TargetCollection = items });
        var window = TestWindow.Show(target);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "A"));
        var background = window.PointIn(target, new Point(10, 10));

        Assert.Equal(DragDropEffects.Move, drag.Enter(background));
        Assert.Equal(DragDropEffects.Move, drag.Drop(background));
        Assert.Equal(["A"], items);
    }

    [AvaloniaFact]
    public void ACopyDropInsertsTheCreatedCopy()
    {
        var (window, target, items, commandItems) = ShowCopyingTarget();
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "A"), DragDropEffects.Copy | DragDropEffects.Move);

        drag.Enter(window.PointIn(target), RawInputModifiers.Control);
        Assert.Equal(DragDropEffects.Copy, drag.Drop(window.PointIn(target), RawInputModifiers.Control));

        Assert.Equal(["A copy"], items);
        Assert.Equal(["A copy"], commandItems());
    }

    [AvaloniaFact]
    public void ACopyDropCopiesEachPayload()
    {
        var (window, target, items, commandItems) = ShowCopyingTarget();
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), ["A", "B"]), DragDropEffects.Copy | DragDropEffects.Move);

        drag.Enter(window.PointIn(target), RawInputModifiers.Control);
        Assert.Equal(DragDropEffects.Copy, drag.Drop(window.PointIn(target), RawInputModifiers.Control));

        Assert.Equal(["A copy", "B copy"], items);
        Assert.Equal(["A copy", "B copy"], commandItems());
    }

    [AvaloniaTheory]
    [InlineData(0.25, new[] { "a", "x", "y", "b" }, 1)]
    [InlineData(-1, new[] { "a", "b", "x", "y" }, 2)]
    public void SeveralPayloadsAreInsertedTogetherInOrder(double height, string[] expected, int index)
    {
        var items = new ObservableCollection<string> { "a", "b" };
        DropEventArgs? args = null;
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items, PayloadCommand = Record(a => args = a) }, items);
        var container = Container(list, 1);
        var source = new RecordingDragOperation();
        var point = height < 0 ? Below(window, list) : window.PointIn(container, new Point(10, container.Bounds.Height * height));
        using var drag = window.SimulateDrag(DragData.For(source, ["x", "y"]));

        drag.Enter(point);
        drag.Drop(point);

        Assert.Equal(expected, items);
        Assert.Equal(["x", "y"], args?.Items);
        var info = Assert.IsType<CollectionDropInfo>(Assert.Single(source.Completions).DropInfo);
        Assert.Equal(index, info.TargetIndex);
        Assert.Equal(2, info.TargetCount);
    }

    [AvaloniaFact]
    public void ATargetThatRefusesSeveralPayloadsIsNotMeantForTheirDrag()
    {
        var items = new List<string> { "a" };
        var operation = new CollectionDropOperation { TargetCollection = items, AcceptsMultiplePayloads = false };
        var (window, target) = ShowTarget(operation);

        using (var several = window.SimulateDrag(DragData.For(new CollectionDragOperation(), ["x", "y"])))
        {
            Assert.Equal(DragDropEffects.None, several.Enter(window.PointIn(target)));
            Assert.False(operation.DropAdorner!.IsAttached);
            Assert.Equal(DragDropEffects.None, several.Drop(window.PointIn(target)));
        }

        using (var one = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x")))
        {
            Assert.Equal(DragDropEffects.Move, one.Enter(window.PointIn(target)));
            one.Drop(window.PointIn(target));
        }

        Assert.Equal(["a", "x"], items);
    }

    [AvaloniaFact]
    public void AMoveDropIgnoresCreateCopy()
    {
        var (window, target, items, commandItems) = ShowCopyingTarget();
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "A"), DragDropEffects.Copy | DragDropEffects.Move);

        drag.Enter(window.PointIn(target));
        Assert.Equal(DragDropEffects.Move, drag.Drop(window.PointIn(target)));

        Assert.Equal(["A"], items);
        Assert.Equal(["A"], commandItems());
    }

    [AvaloniaFact]
    public void ACommandOnlyTargetCompletesAMove()
    {
        var source = new List<string> { "A", "B" };
        DropEventArgs? args = null;
        var (window, target) = ShowTarget(new CollectionDropOperation { PayloadCommand = new RelayCommand(a => args = (DropEventArgs?)a) });
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation { SourceCollection = source }, "A"));

        drag.Enter(window.PointIn(target));
        Assert.Equal(DragDropEffects.Move, drag.Drop(window.PointIn(target)));

        Assert.Equal(["A"], args?.Items);
        Assert.Equal(["B"], source);
    }

    [AvaloniaFact]
    public void ADropThatNeitherTransfersNorRunsACommandShowsAndReportsNone()
    {
        var source = new List<string> { "A", "B" };
        var (window, target) = ShowTarget(new CollectionDropOperation());
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation { SourceCollection = source }, "A"));

        Assert.Equal(DragDropEffects.None, drag.Enter(window.PointIn(target)));
        Assert.Equal(DragDropEffects.None, drag.Drop(window.PointIn(target)));

        Assert.Equal(["A", "B"], source);
    }

    [AvaloniaFact]
    public void ACommandOnlyListShowsNoneWhereItsCommandCannotExecuteTheLocation()
    {
        var items = new List<string> { "a", "b", "c" };
        var operation = new CollectionDropOperation { PayloadCommand = new RelayCommand(_ => { }, a => (a as DropEventArgs)?.Location?.Index == 0) };
        var (window, list) = ShowList(operation, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        Assert.Equal(DragDropEffects.Move, drag.Enter(Top(window, Container(list, 0))));
        Assert.Equal(DragDropEffects.None, drag.Over(Top(window, Container(list, 2))));
        Assert.Contains(":error", operation.ItemDropAdorner!.Classes);
    }

    [AvaloniaFact]
    public void AReadOnlyTargetCollectionIsInvalidWithoutACommand()
    {
        var items = new ReadOnlyObservableCollection<string>(["a", "b"]);
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        Assert.Equal(DragDropEffects.None, drag.Enter(Top(window, Container(list, 1))));
        Assert.Equal(DragDropEffects.None, drag.Drop(Top(window, Container(list, 1))));

        Assert.Equal(["a", "b"], items);
    }

    [AvaloniaFact]
    public void AFixedSizeTargetCollectionIsInvalidWithoutACommand()
    {
        string[] items = ["a", "b"];
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        Assert.Equal(DragDropEffects.None, drag.Enter(Top(window, Container(list, 1))));
        Assert.Equal(DragDropEffects.None, drag.Drop(Top(window, Container(list, 1))));

        Assert.Equal(["a", "b"], items);
    }

    [AvaloniaFact]
    public void AReadOnlyTargetCollectionRunsTheCommandInstead()
    {
        var items = new ReadOnlyObservableCollection<string>(["a", "b"]);
        var source = new List<string> { "x", "y" };
        DropEventArgs? args = null;
        var operation = new CollectionDropOperation { TargetCollection = items, PayloadCommand = new RelayCommand(a => args = (DropEventArgs?)a) };
        var (window, list) = ShowList(operation, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation { SourceCollection = source }, "x"));

        Assert.Equal(DragDropEffects.Move, drag.Enter(Top(window, Container(list, 1))));
        Assert.Equal(DragDropEffects.Move, drag.Drop(Top(window, Container(list, 1))));

        Assert.Equal(["a", "b"], items);
        Assert.Same(items, args?.Location?.Collection);
        Assert.Equal(1, args?.Location?.Index);
        Assert.Equal(["y"], source);
    }

    [AvaloniaFact]
    public void AFixedSizeListTakesAReplaceButNoInsert()
    {
        string[] items = ["a", "b", "c"];
        var operation = new CollectionDropOperation { TargetCollection = items, DropMode = DropMode.InsertOrOnto, OntoAction = OntoAction.Replace };
        var (window, list) = ShowList(operation, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));

        Assert.Equal(DragDropEffects.None, drag.Enter(window.PointIn(Container(list, 1), new Point(10, 2))));
        Assert.Equal(DragDropEffects.Move, drag.Over(window.PointIn(Container(list, 1))));
        Assert.Equal(DragDropEffects.Move, drag.Drop(window.PointIn(Container(list, 1))));

        Assert.Equal(["a", "x", "c"], items);
    }

    [AvaloniaFact]
    public void AMoveOutOfAFixedSizeSourceIsTransferredAndEmptiesTheSlot()
    {
        var items = new List<string> { "a" };
        string?[] source = ["x"];
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation { SourceCollection = source }, "x"));

        Assert.Equal(DragDropEffects.Move, drag.Enter(Top(window, Container(list, 0))));
        Assert.Equal(DragDropEffects.Move, drag.Drop(Top(window, Container(list, 0))));

        Assert.Equal(["x", "a"], items);
        Assert.Equal([null], source.AsEnumerable());
    }

    [AvaloniaFact]
    public void AMoveOutOfAnArrayOfValuesIsStillInvalidWithoutACommand()
    {
        var items = new List<int> { 1 };
        int[] source = [2];
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation { SourceCollection = source }, 2));

        Assert.Equal(DragDropEffects.None, drag.Enter(Top(window, Container(list, 0))));
        Assert.Equal(DragDropEffects.None, drag.Drop(Top(window, Container(list, 0))));

        Assert.Equal([1], items);
        Assert.Equal([2], source);
    }

    [AvaloniaFact]
    public void AMoveOutOfAReadOnlySourceIsInvalidWithoutACommand()
    {
        var items = new List<string> { "a" };
        var source = new ReadOnlyObservableCollection<string>(["x"]);
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation { SourceCollection = source }, "x"));

        Assert.Equal(DragDropEffects.None, drag.Enter(Top(window, Container(list, 0))));
        Assert.Equal(DragDropEffects.None, drag.Drop(Top(window, Container(list, 0))));

        Assert.Equal(["a"], items);
        Assert.Equal(["x"], source);
    }

    [AvaloniaFact]
    public void ACopyOutOfAReadOnlySourceIsInserted()
    {
        var items = new List<string> { "a" };
        var source = new ReadOnlyObservableCollection<string>(["x"]);
        var (window, list) = ShowList(new CollectionDropOperation { TargetCollection = items }, items);
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation { SourceCollection = source }, "x"));

        Assert.Equal(DragDropEffects.Copy, drag.Enter(Top(window, Container(list, 0)), RawInputModifiers.Control));
        Assert.Equal(DragDropEffects.Copy, drag.Drop(Top(window, Container(list, 0)), RawInputModifiers.Control));

        Assert.Equal(["x", "a"], items);
    }

    [AvaloniaFact]
    public void ACommandOnlyMoveOutOfAReadOnlySourceRunsTheCommand()
    {
        var source = new ReadOnlyObservableCollection<string>(["x"]);
        DropEventArgs? args = null;
        var (window, target) = ShowTarget(new CollectionDropOperation { PayloadCommand = new RelayCommand(a => args = (DropEventArgs?)a) });
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation { SourceCollection = source }, "x"));

        Assert.Equal(DragDropEffects.Move, drag.Enter(window.PointIn(target)));
        Assert.Equal(DragDropEffects.Move, drag.Drop(window.PointIn(target)));

        Assert.Equal(DragDropEffects.Move, args?.Effect);
        Assert.Equal(["x"], source);
    }

    [AvaloniaFact]
    public void ACommandWhoseCanExecuteIsFalseReportsNone()
    {
        var source = new List<string> { "A", "B" };
        var executed = false;
        var (window, target) = ShowTarget(new CollectionDropOperation { PayloadCommand = new RelayCommand(_ => executed = true, _ => false) });
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation { SourceCollection = source }, "A"));

        drag.Enter(window.PointIn(target));
        Assert.Equal(DragDropEffects.None, drag.Drop(window.PointIn(target)));

        Assert.False(executed);
        Assert.Equal(["A", "B"], source);
    }

    [AvaloniaFact]
    public void DetachingMidDragClearsTheHoveredContainer()
    {
        var items = new List<string> { "a", "b", "c" };
        var operation = new CollectionDropOperation { TargetCollection = items };
        var (window, list) = ShowList(operation, items);
        var container = list.ContainerFromIndex(1)!;
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));
        drag.Enter(window.PointIn(container));
        Assert.Contains(":dropover", container.Classes);
        Assert.True(operation.ItemDropAdorner!.IsAttached);

        DragDrop.SetDropOperation(list, null);

        Assert.DoesNotContain(container.Classes, DropClasses.Contains);
        Assert.DoesNotContain(":dropover", list.Classes);
        Assert.False(operation.ItemDropAdorner.IsAttached);
        Assert.False(operation.DropAdorner!.IsAttached);
    }

    // Counts every item read, by index or by enumeration
    private sealed class CountingDragItems(IEnumerable<CollectionDragItem> items) : IReadOnlyList<CollectionDragItem>
    {
        private readonly List<CollectionDragItem> _items = [.. items];

        public int Reads { get; private set; }

        public int Count => _items.Count;

        public CollectionDragItem this[int index]
        {
            get
            {
                Reads++;
                return _items[index];
            }
        }

        public IEnumerator<CollectionDragItem> GetEnumerator()
        {
            foreach (var item in _items)
            {
                Reads++;
                yield return item;
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private static (Window, ListBox) ShowList(CollectionDropOperation operation, IEnumerable items)
    {
        var list = new ListBox
        {
            ItemsSource = items,
            Width = 150,
            Height = 250,
            ItemTemplate = new FuncDataTemplate<object>((_, _) => new TextBlock { Height = 30 })
        };
        DragDrop.SetDropOperation(list, operation);
        return (TestWindow.Show(list), list);
    }

    // Items 40 by 30 DIPs in the given panel, so a 150-wide list fits three to a horizontal line
    private static (Window, ListBox) ShowFlowList(CollectionDropOperation operation, IEnumerable items, Func<Panel> panel)
    {
        var list = new ListBox
        {
            ItemsSource = items,
            Width = 150,
            Height = 250,
            ItemsPanel = new FuncTemplate<Panel?>(panel),
            ItemTemplate = new FuncDataTemplate<object>((_, _) => new Border { Width = 40, Height = 30 })
        };
        DragDrop.SetDropOperation(list, operation);
        return (TestWindow.Show(list), list);
    }

    // A window point at fractions of the container's on-screen extent, measured from its visual left and top whatever the flow direction
    private static Point OnScreen(Window window, Control container, double fromLeft, double fromTop)
    {
        var bounds = ScreenBounds(window, container);
        return new Point(bounds.X + bounds.Width * fromLeft, bounds.Y + bounds.Height * fromTop);
    }

    private static Rect ScreenBounds(Window window, Control control) =>
        new Rect(window.PointIn(control, new Point(0, 0)), window.PointIn(control, new Point(control.Bounds.Width, control.Bounds.Height))).Normalize();

    private static Control Container(ListBox list, int index) => list.ContainerFromIndex(index)!;

    private static IEnumerable<Control> Containers(ListBox list) => list.GetRealizedContainers();

    // Reads the panel's visible children rather than the realized containers, so a container the panel lost track of still shows up
    private static IEnumerable<object?> ShownItems(ListBox list) =>
        list.GetVisualDescendants().OfType<VirtualizingStackPanel>().Single().Children
            .OfType<ListBoxItem>().Where(x => x.IsVisible).OrderBy(x => x.Bounds.Y).Select(x => x.Content);

    private static Point Top(Window window, Control container) => window.PointIn(container, new Point(10, container.Bounds.Height / 4));

    private static Point Bottom(Window window, Control container) => window.PointIn(container, new Point(10, container.Bounds.Height * 3 / 4));

    // Below the last item and outside the auto-scroll margin
    private static Point Below(Window window, ListBox list) => window.PointIn(list, new Point(10, list.Bounds.Height - 50));

    private static void DropOn(Window window, Point point)
    {
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation(), "x"));
        drag.Enter(point);
        drag.Drop(point);
    }

    private static void AssertCleared(ProbingCollectionDropOperation operation, ListBox list)
    {
        Assert.All(Containers(list), c => Assert.DoesNotContain(c.Classes, DropClasses.Contains));
        Assert.DoesNotContain(":dropover", list.Classes);
        Assert.Null(operation.Location);
        Assert.False(operation.ItemDropAdorner!.IsAttached);
        Assert.False(operation.DropAdorner!.IsAttached);
    }

    private static IEnumerable<string> Enumerate(params string[] items)
    {
        foreach (var item in items)
            yield return item;
    }

    private static RelayCommand Record(Action<DropEventArgs?> record) => new(a => record(a as DropEventArgs));

    private static List<NotifyCollectionChangedEventArgs> RecordChanges(INotifyCollectionChanged collection)
    {
        var changes = new List<NotifyCollectionChangedEventArgs>();
        collection.CollectionChanged += (_, e) => changes.Add(e);
        return changes;
    }

    // A drag out of the source's collection with the recorded index of each payload
    private static DataTransfer Reorder(CollectionDragOperation source, params (string Item, int Index)[] origins) =>
        DragData.For(source, [.. origins.Select(x => (object)x.Item)], new CollectionDragInfo
        {
            DragOperation = source,
            Formats = [.. source.Formats],
            Items = [.. origins.Select(x => new CollectionDragItem(x.Item, source.SourceCollection, x.Index, null))]
        });

    private static (Window, Border) ShowTarget(CollectionDropOperation operation)
    {
        var target = new Border { Width = 200, Height = 200, Background = Brushes.Blue };
        DragDrop.SetDropOperation(target, operation);
        return (TestWindow.Show(target), target);
    }

    private static (Window, Border, List<string>, Func<IReadOnlyList<object>?>) ShowCopyingTarget()
    {
        var items = new List<string>();
        DropEventArgs? args = null;
        var target = new Border { Width = 200, Height = 200, Background = Brushes.Blue };
        var operation = new CopyingCollectionDropOperation { TargetCollection = items, PayloadCommand = new RelayCommand(a => args = (DropEventArgs?)a) };
        DragDrop.SetDropOperation(target, operation);
        return (TestWindow.Show(target), target, items, () => args?.Items);
    }

    private sealed class CopyingCollectionDropOperation : CollectionDropOperation
    {
        protected override object CreateCopy(object payload) => $"{payload} copy";
    }

    private sealed class RecordingCollectionDragOperation : CollectionDragOperation
    {
        public List<(DragDropEffects Effect, DropInfo DropInfo)> Completions { get; } = [];

        public override void DropCompleted(DragDropEffects effect, DragInfo dragInfo, DropInfo dropInfo)
        {
            Completions.Add((effect, dropInfo));
            base.DropCompleted(effect, dragInfo, dropInfo);
        }
    }

    private sealed class TransferringCollectionDropOperation : CollectionDropOperation
    {
        protected override bool TransfersPayload => true;
    }

    private sealed class IndexMappingSpyDropOperation : CollectionDropOperation
    {
        public List<int> Mapped { get; } = [];

        protected override int? ResolveTargetIndex(IList collection, int displayIndex)
        {
            Mapped.Add(displayIndex);
            return base.ResolveTargetIndex(collection, displayIndex);
        }
    }

    private sealed class ProbingCollectionDropOperation : CollectionDropOperation
    {
        public string? Rejection { get; set; }
        public string? StructuralRejection { get; set; }
        public bool AcceptsAll { get; set; }
        public int CanDropCalls { get; private set; }
        public CollectionDropLocation? Location => DropLocation;

        protected override bool CanDropAtLocation(DragEventArgs e) => StructuralRejection is null || Reject(StructuralRejection);

        protected override bool CanDrop(DragEventArgs e)
        {
            CanDropCalls++;
            if (AcceptsAll)
                return true;

            return Rejection is null ? base.CanDrop(e) : Reject(Rejection);
        }
    }

    private sealed class InsertionCheckingDragOperation(IList target) : RecordingDragOperation
    {
        public bool InsertedBeforeCompletion { get; private set; }

        public override void DropCompleted(DragDropEffects effect, DragInfo dragInfo, DropInfo dropInfo)
        {
            InsertedBeforeCompletion = target.Contains("x");
            base.DropCompleted(effect, dragInfo, dropInfo);
        }
    }
}
