using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using MonacoLabs.DragDrop;
using System.Collections;
using System.Collections.ObjectModel;
using DragDrop = MonacoLabs.DragDrop.DragDrop;

// Runs real headless drags through the library's trim-sensitive paths and exits with the number that failed.
// Publish it with NativeAOT and run it: dotnet publish MonacoLabs.DragDrop.AotProbe -c Release -r win-x64
AppBuilder.Configure<ProbeApp>()
    .UseSkia()
    .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
    .SetupWithoutStarting();

var failures = 0;

Check("Reordering an ObservableCollection<string>", () =>
{
    var items = new ObservableCollection<string>(["a", "b", "c", "d"]);
    var (window, list) = ShowList(items, items, items);
    window.Drag(window.In(list.ContainerFromIndex(0)!, 0.5, 0.5), window.In(list.ContainerFromIndex(2)!, 0.5, 0.8));
    return Expect(items, "b", "c", "a", "d");
});

Check("Reordering an ObservableCollection<int>", () =>
{
    var items = new ObservableCollection<int>([1, 2, 3, 4]);
    var (window, list) = ShowList(items, items, items);
    window.Drag(window.In(list.ContainerFromIndex(0)!, 0.5, 0.5), window.In(list.ContainerFromIndex(2)!, 0.5, 0.8));
    return Expect(items, 2, 3, 1, 4);
});

Check("Moving between two lists", () =>
{
    var left = new ObservableCollection<string>(["a", "b"]);
    var right = new ObservableCollection<string>(["x"]);
    var (window, from, to) = ShowLists(left, left, null, right, null, right);
    window.Drag(window.In(from.ContainerFromIndex(0)!, 0.5, 0.5), window.In(to, 0.5, 0.9));
    return Expect(left, "b") ?? Expect(right, "x", "a");
});

Check("Moving out of a fixed-size array of references empties the slot", () =>
{
    string?[] slots = ["a", "b", "c"];
    var target = new ObservableCollection<string>();
    var (window, from, to) = ShowLists(slots, slots, null, target, null, target);
    window.Drag(window.In(from.ContainerFromIndex(1)!, 0.5, 0.5), window.In(to, 0.5, 0.5));
    return Expect(target, "b") ?? Expect(slots, "a", null, "c");
});

Check("Moving out of a fixed-size array of values transfers nothing", () =>
{
    int[] slots = [1, 2, 3];
    var target = new ObservableCollection<int>();
    var (window, from, to) = ShowLists(slots, slots, null, target, null, target);
    window.Drag(window.In(from.ContainerFromIndex(1)!, 0.5, 0.5), window.In(to, 0.5, 0.5));
    return Expect(target) ?? Expect(slots, 1, 2, 3);
});

Check("Moving a tree node into another node", () =>
{
    var a1 = new Node("a1");
    var a = new Node("a", a1, new Node("a2"));
    var b = new Node("b", new Node("b1"));
    var tree = new TreeView
    {
        ItemsSource = new ObservableCollection<Node>([a, b]),
        ItemTemplate = new FuncTreeDataTemplate<Node>((node, _) => new TextBlock { Text = node.Name, Height = 24 }, node => node.Children),
    };
    DragDrop.SetDragOperation(tree, new TreeDragOperation());
    DragDrop.SetDropOperation(tree, new TreeDropOperation());
    var window = Show(tree);
    ((TreeViewItem)tree.ContainerFromItem(a)!).IsExpanded = true;
    Dispatcher.UIThread.RunJobs();

    var source = (Control)((TreeViewItem)tree.ContainerFromItem(a)!).ContainerFromItem(a1)!;
    window.Drag(window.In(source, 0.5, 0.5), window.In(tree.ContainerFromItem(b)!, 0.5, 0.5));
    return Expect(a.Children.Select(x => x.Name), "a2") ?? Expect(b.Children.Select(x => x.Name), "b1", "a1");
});

Check("Moving a single value between slots", () =>
{
    var drag = new ItemDragOperation { Payload = "apple" };
    var drop = new ItemDropOperation();
    var from = new Border { Background = Avalonia.Media.Brushes.Transparent, Height = 60 };
    var to = new Border { Background = Avalonia.Media.Brushes.Transparent, Height = 60 };
    DragDrop.SetDragOperation(from, drag);
    DragDrop.SetDropOperation(to, drop);
    var window = Show(new StackPanel { Spacing = 40, Children = { from, to } });
    window.Drag(window.In(from, 0.5, 0.5), window.In(to, 0.5, 0.5));
    return Equals(drop.PayloadTarget, "apple") && drag.Payload is null
        ? null
        : $"target holds {drop.PayloadTarget ?? "null"}, source holds {drag.Payload ?? "null"}";
});

Console.WriteLine(failures == 0 ? "All checks passed." : $"{failures} checks failed.");
return failures;

void Check(string name, Func<string?> run)
{
    string? problem;
    try
    {
        problem = run();
    }
    catch (Exception e)
    {
        problem = e.ToString();
    }

    Console.WriteLine(problem is null ? $"PASS {name}" : $"FAIL {name}: {problem}");
    if (problem is not null)
        failures++;
}

static string? Expect(IEnumerable actual, params object?[] expected)
{
    var items = actual.Cast<object?>().ToList();
    return items.SequenceEqual(expected) ? null : $"expected [{string.Join(", ", expected)}], got [{string.Join(", ", items)}]";
}

static ListBox List(IList items, IList? source, IList? target)
{
    var list = new ListBox
    {
        ItemsSource = items,
        ItemTemplate = new FuncDataTemplate<object?>((item, _) => new TextBlock { Text = item?.ToString() ?? "(empty)", Height = 24 }),
    };
    DragDrop.SetDragOperation(list, new CollectionDragOperation { SourceCollection = source });
    DragDrop.SetDropOperation(list, new CollectionDropOperation { TargetCollection = target, AutoScrollMargin = 0 });
    return list;
}

static (Window, ListBox) ShowList(IList items, IList source, IList target)
{
    var list = List(items, source, target);
    return (Show(list), list);
}

static (Window, ListBox, ListBox) ShowLists(IList leftItems, IList? leftSource, IList? leftTarget, IList rightItems, IList? rightSource, IList? rightTarget)
{
    var left = List(leftItems, leftSource, leftTarget);
    var right = List(rightItems, rightSource, rightTarget);
    Grid.SetColumn(right, 1);
    return (Show(new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), Children = { left, right } }), left, right);
}

static Window Show(Control content)
{
    var window = new Window { Width = 600, Height = 400, Content = content };
    window.Show();
    Dispatcher.UIThread.RunJobs();
    return window;
}

internal sealed class ProbeApp : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());
}

internal sealed class Node(string name, params Node[] children)
{
    public string Name { get; } = name;

    public ObservableCollection<Node> Children { get; } = new(children);
}

internal static class ProbeWindowExtensions
{
    public static Point In(this Window window, Control control, double x, double y) =>
        control.TranslatePoint(new Point(control.Bounds.Width * x, control.Bounds.Height * y), window)
        ?? throw new InvalidOperationException($"{control} is not in the window");

    /// <summary>
    /// Presses at <paramref name="from"/>, moves past the drag threshold and on to <paramref name="to"/> in steps, and releases there.
    /// </summary>
    public static void Drag(this Window window, Point from, Point to)
    {
        window.MouseDown(from, MouseButton.Left);
        var start = new Point(from.X, from.Y + 12);
        Move(start);
        for (var i = 1; i <= 8; i++)
            Move(start + (to - start) * (i / 8.0));
        Move(to);
        window.MouseUp(to, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        void Move(Point point)
        {
            window.MouseMove(point, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
        }
    }
}
