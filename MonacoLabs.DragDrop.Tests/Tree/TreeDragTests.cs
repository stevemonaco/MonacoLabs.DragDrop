using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using System.Collections;
using System.Collections.ObjectModel;
using Xunit;

namespace MonacoLabs.DragDrop.Tests;

public class TreeDragTests
{
    [AvaloniaFact]
    public void TheSourceCollectionIsTheParentsItemsSource()
    {
        var child = new Node("child");
        var parent = new Node("parent", new Node("first"), child);
        var (window, tree, target, drop) = Show(new Node[] { parent });
        Expand(tree, parent);

        window.MouseDrag(window.PointIn(TreeDragOperation.FindHeader(Item(tree, child))), window.PointIn(target));

        var item = Assert.Single(Assert.IsType<CollectionDragInfo>(drop.LastDragInfo).Items);
        Assert.Same(parent.Children, item.Collection);
        Assert.Equal(1, item.Index);
        Assert.Same(child, drop.PayloadTarget);
    }

    [AvaloniaFact]
    public void ThePressedContainerIsTheNearestTreeViewItemAtAnyDepth()
    {
        var grandchild = new Node("grandchild");
        var child = new Node("child", grandchild);
        var root = new Node("root", child);
        var (window, tree, target, drop) = Show(new Node[] { root });
        Expand(tree, root);
        Expand(tree, child);
        var item = Item(tree, grandchild);

        window.MouseDrag(window.PointIn(TreeDragOperation.FindHeader(item)), window.PointIn(target));

        var info = Assert.IsType<CollectionDragInfo>(drop.LastDragInfo);
        Assert.Same(item, info.PressedContainer);
        Assert.Same(item, Assert.Single(info.Items).Container);
        Assert.Same(grandchild, drop.PayloadTarget);
    }

    [AvaloniaFact]
    public void TheDragVisualIsTheNodesHeaderRow()
    {
        var child = new Node("child");
        var parent = new Node("parent", child);
        var (window, tree, target, drop) = Show(new Node[] { parent });
        Expand(tree, parent);
        var item = Item(tree, parent);
        var header = TreeDragOperation.FindHeader(item);
        var dragging = new List<bool>();
        drop.Probe = _ => dragging.AddRange([header.Classes.Contains(":dragging"), item.Classes.Contains(":dragging")]);

        window.MouseDrag(window.PointIn(header), window.PointIn(target));

        Assert.NotSame(item, header);
        Assert.Equal([true, false], dragging.Take(2));
    }

    [AvaloniaFact]
    public void ScrollingAVirtualizedTreeDuringADragMovesDraggingWithTheNodes()
    {
        var roots = Enumerable.Range(0, 100).Select(x => new Node($"node {x}")).ToArray();
        var (window, tree, target, _) = ShowSelection(roots, [], roots[0], roots[1]);
        tree.ItemsPanel = new FuncTemplate<Panel?>(() => new VirtualizingStackPanel());
        tree.AutoScrollToSelectedItem = false;
        window.UpdateLayout();
        var pressed = TreeDragOperation.FindHeader(Item(tree, roots[1]));
        using var drag = HeldMouseDrag.Start(window, window.PointIn(pressed), window.PointIn(pressed, new Point(60, 12)));
        drag.MoveTo(window.PointIn(target));

        tree.ScrollIntoView(60);
        window.UpdateLayout();
        Assert.DoesNotContain(Headers(tree), x => x.Classes.Contains(":dragging") && !IsDragged(x));

        tree.ScrollIntoView(0);
        window.UpdateLayout();
        Assert.All(roots[..2], node => Assert.Contains(":dragging", TreeDragOperation.FindHeader(Item(tree, node)).Classes));
        Assert.DoesNotContain(Headers(tree), x => x.Classes.Contains(":dragging") && !IsDragged(x));

        drag.Release();
        Assert.DoesNotContain(Headers(tree), x => x.Classes.Contains(":dragging"));

        bool IsDragged(Control header) => header.DataContext == roots[0] || header.DataContext == roots[1];
    }

    [AvaloniaFact]
    public void WithoutAHeaderPartTheDragVisualIsTheWholeItem()
    {
        var node = new Node("node");
        var (window, tree, target, drop) = Show(new Node[] { node });
        tree.ItemContainerTheme = HeaderlessItemTheme();
        Dispatcher.UIThread.RunJobs();
        var item = Item(tree, node);
        bool? dragging = null;
        drop.Probe = _ => dragging ??= item.Classes.Contains(":dragging");

        window.MouseDrag(window.PointIn(item), window.PointIn(target));

        Assert.Same(item, TreeDragOperation.FindHeader(item));
        Assert.True(dragging);
    }

    [AvaloniaFact]
    public void DraggingSelectedNodesCarriesThemTopToBottomWithTheirOwnCollections()
    {
        var c2 = new Node("c2");
        var d1 = new Node("d1");
        var p = new Node("p", new Node("c1"), c2);
        var q = new Node("q", d1);
        var (window, tree, target, drop) = ShowSelection([p, q], [p, q], d1, c2);

        window.MouseDrag(window.PointIn(TreeDragOperation.FindHeader(Item(tree, d1))), window.PointIn(target));

        var info = Assert.IsType<CollectionDragInfo>(drop.LastDragInfo);
        Assert.Equal([c2, d1], info.Payloads);
        Assert.Equal([new CollectionDragItem(c2, p.Children, 1, Item(tree, c2)), new CollectionDragItem(d1, q.Children, 0, Item(tree, d1))], info.Items);
    }

    [AvaloniaFact]
    public void ASelectedNodeUnderASelectedAncestorIsNotCarried()
    {
        var c1 = new Node("c1");
        var p = new Node("p", c1);
        var q = new Node("q");
        var (window, tree, target, drop) = ShowSelection([p, q], [p], c1, p, q);

        window.MouseDrag(window.PointIn(TreeDragOperation.FindHeader(Item(tree, c1))), window.PointIn(target));

        Assert.Equal([p, q], drop.LastPayloads);
    }

    [AvaloniaFact]
    public void ASelectedNodeUnderACollapsedNodeIsNotCarried()
    {
        var c1 = new Node("c1");
        var p = new Node("p", c1);
        var q = new Node("q");
        var r = new Node("r");
        var (window, tree, target, drop) = ShowSelection([p, q, r], [p], c1, q, r);
        Item(tree, p).IsExpanded = false;
        Dispatcher.UIThread.RunJobs();

        window.MouseDrag(window.PointIn(TreeDragOperation.FindHeader(Item(tree, q))), window.PointIn(target));

        Assert.Equal([q, r], drop.LastPayloads);
    }

    [AvaloniaFact]
    public void MovingNodesFromTwoParentsCallsTheRemovalCallOncePerParent()
    {
        var c1 = new Node("c1");
        var c3 = new Node("c3");
        var d1 = new Node("d1");
        var p = new Node("p", c1, new Node("c2"), c3);
        var q = new Node("q", d1);
        var (window, tree, target, drop) = ShowSelection([p, q], [p, q], c1, c3, d1);
        var operation = new RemovalRecordingTreeDragOperation();
        DragDrop.SetDragOperation(tree, operation);
        drop.PayloadCommand = new RelayCommand(_ => { });

        window.MouseDrag(window.PointIn(TreeDragOperation.FindHeader(Item(tree, c3))), window.PointIn(target));

        Assert.Collection(operation.Calls,
            call => { Assert.Same(p.Children, call.Collection); Assert.Equal([0, 2], call.Indexes); },
            call => { Assert.Same(q.Children, call.Collection); Assert.Equal([0], call.Indexes); });
        Assert.Equal(["c2"], p.Children.Select(x => x.Name));
        Assert.Empty(q.Children);
    }

    private sealed class RemovalRecordingTreeDragOperation : TreeDragOperation
    {
        public List<(object Collection, int[] Indexes)> Calls { get; } = [];

        protected override void RemoveOriginals(IList collection, IReadOnlyList<int> indexes)
        {
            Calls.Add((collection, [.. indexes]));
            base.RemoveOriginals(collection, indexes);
        }
    }

    private static (Window, TreeView, Border, PayloadsRecordingDropOperation) ShowSelection(Node[] roots, Node[] expanded, params Node[] selected)
    {
        var (window, tree, target, _) = Show(roots);
        tree.SelectionMode = SelectionMode.Multiple;
        var drop = new PayloadsRecordingDropOperation();
        DragDrop.SetDropOperation(target, drop);
        foreach (var node in expanded)
            Expand(tree, node);
        foreach (var node in selected)
            tree.SelectedItems.Add(node);

        return (window, tree, target, drop);
    }

    private static (Window, TreeView, Border, RecordingDropOperation) Show(Node[] roots)
    {
        var tree = new TreeView
        {
            ItemsSource = new ObservableCollection<Node>(roots),
            Width = 200,
            Height = 250,
            ItemTemplate = new FuncTreeDataTemplate<Node>((_, _) => new TextBlock { Height = 24 }, n => n.Children)
        };
        DragDrop.SetDragOperation(tree, new TreeDragOperation());
        var target = new Border { Background = Brushes.Blue, Width = 100, Height = 100 };
        var drop = new RecordingDropOperation();
        DragDrop.SetDropOperation(target, drop);
        var window = TestWindow.Show(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 50, VerticalAlignment = VerticalAlignment.Top, Children = { tree, target } });
        return (window, tree, target, drop);
    }

    private static TreeViewItem Item(TreeView tree, Node node) =>
        tree.GetVisualDescendants().OfType<TreeViewItem>().Single(x => ReferenceEquals(x.DataContext, node));

    private static IEnumerable<Control> Headers(TreeView tree) =>
        tree.GetRealizedContainers().OfType<TreeViewItem>().Where(x => x.IsVisible).Select(TreeDragOperation.FindHeader);

    private static void Expand(TreeView tree, Node node)
    {
        Item(tree, node).IsExpanded = true;
        Dispatcher.UIThread.RunJobs();
    }

    private static ControlTheme HeaderlessItemTheme() => new(typeof(TreeViewItem))
    {
        Setters =
        {
            new Setter(Panel.BackgroundProperty, Brushes.Transparent),
            new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<TreeViewItem>((item, _) => new StackPanel
            {
                Background = Brushes.Transparent,
                Children =
                {
                    new ContentPresenter { Name = "PART_HeaderPresenter", Height = 24, [!ContentPresenter.ContentProperty] = item[!HeaderedItemsControl.HeaderProperty] },
                    new ItemsPresenter { Name = "PART_ItemsPresenter" }
                }
            }))
        }
    };

    private sealed class Node(string name, params Node[] children)
    {
        public string Name { get; } = name;
        public ObservableCollection<Node> Children { get; } = [.. children];
    }
}
