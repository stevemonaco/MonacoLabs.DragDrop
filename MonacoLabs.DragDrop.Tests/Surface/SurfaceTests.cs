using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using System.Collections.ObjectModel;
using Xunit;

namespace MonacoLabs.DragDrop.Tests;

public class SurfaceTests
{
    private static readonly Point OnBackground = new(350, 250);

    [AvaloniaFact]
    public void ThePressedSlotsPayloadIsDragged()
    {
        var strip = new CellStrip("Red", "Blue", null, null);
        var drag = new StripDragOperation();
        DragDrop.SetDragOperation(strip, drag);
        var target = new Border { Background = Brushes.Gray, Width = 100, Height = 100 };
        var drop = new RecordingDropOperation();
        DragDrop.SetDropOperation(target, drop);
        var window = Show(strip, target);

        using (var held = HeldMouseDrag.Start(window, window.PointIn(strip, new Point(50, 15)), window.PointIn(target)))
        {
            held.MoveTo(window.PointIn(target));

            Assert.Equal(1, drag.DraggedSlot);
            var info = Assert.IsType<SlotDragInfo>(drop.LastDragInfo);
            Assert.Equal(1, info.Slot);
            Assert.Equal(["Blue"], info.Payloads);
            Assert.Equal(new Point(10, 15), info.GrabOffset);
            Assert.DoesNotContain(":dragging", strip.Classes);

            var preview = AdornerLayer.GetAdornerLayer(strip)!.Children.OfType<DragPreviewAdorner>().Single();
            var snapshot = (Bitmap)preview.GetVisualDescendants().OfType<Image>().Single().Source!;
            Assert.Equal(PixelSize.FromSize(new Size(40, 40), window.RenderScaling), snapshot.PixelSize);
            Assert.Equal(Colors.Blue, WindowSnapshot.Of(snapshot)[1, 1]);
            Assert.Equal(Colors.Blue, WindowSnapshot.Of(snapshot)[38, 38]);
            held.Cancel();
        }

        Assert.Null(drag.DraggedSlot);
    }

    [AvaloniaFact]
    public void APressOnNoSlotOrAnEmptySlotStartsNoDrag()
    {
        var strip = new CellStrip("Red", "Blue", null, null);
        DragDrop.SetDragOperation(strip, new StripDragOperation());
        var target = new Border { Background = Brushes.Gray, Width = 100, Height = 100 };
        var drop = new RecordingDropOperation();
        DragDrop.SetDropOperation(target, drop);
        var window = Show(strip, target);

        window.MouseDrag(window.PointIn(strip, new Point(170, 20)), window.PointIn(target));
        window.MouseDrag(window.PointIn(strip, new Point(100, 20)), window.PointIn(target));

        Assert.Null(drop.LastDragInfo);
    }

    [AvaloniaFact]
    public void TheHoveredSlotIsOutlinedAndValidated()
    {
        var strip = new CellStrip(null, null, null, "Aqua");
        var drop = new StripDropOperation();
        DragDrop.SetDropOperation(strip, drop);
        var source = new Border { Background = Brushes.Green, Width = 100, Height = 100 };
        DragDrop.SetDragOperation(source, new ItemDragOperation { Payload = "Green" });
        var window = Show(source, strip);
        using var effects = new ReportedEffects(window);

        using var held = HeldMouseDrag.Start(window, window.PointIn(source), window.PointIn(strip, new Point(60, 20)));
        held.MoveTo(window.PointIn(strip, new Point(60, 20)));

        var region = drop.SlotDropAdorner!;
        Assert.True(region.IsAttached);
        Assert.Same(strip, region.TargetControl);
        Assert.Equal(new Rect(40, 0, 40, 40), region.Region);
        Assert.True(region.IsDropValid);
        Assert.False(drop.DropAdorner!.IsAttached);
        Assert.Equal(DragDropEffects.Move, effects.Last);

        held.MoveTo(window.PointIn(strip, new Point(140, 20)));

        Assert.Equal(new Rect(120, 0, 40, 40), region.Region);
        Assert.False(region.IsDropValid);
        Assert.Equal("Not on water", drop.ErrorMessage);
        Assert.True(drop.DropAdorner.IsAttached);
        Assert.True(region.IsAttached);
        Assert.Equal(DragDropEffects.None, effects.Last);

        held.MoveTo(window.PointIn(strip, new Point(170, 20)));

        Assert.False(region.IsAttached);
        Assert.Equal(DragDropEffects.None, effects.Last);

        held.Cancel();
        Assert.False(region.IsAttached);
    }

    [AvaloniaFact]
    public void DroppingOnTheSourceSlotIsRejected()
    {
        var strip = new CellStrip("Red", "Blue", null, null);
        var drop = new StripDropOperation();
        DragDrop.SetDragOperation(strip, new StripDragOperation());
        DragDrop.SetDropOperation(strip, drop);
        var window = Show(strip);
        using var effects = new ReportedEffects(window);

        using (var held = HeldMouseDrag.Start(window, window.PointIn(strip, new Point(10, 20)), window.PointIn(strip, new Point(30, 20))))
        {
            held.MoveTo(window.PointIn(strip, new Point(90, 20)));
            Assert.Equal(DragDropEffects.Move, effects.Last);

            held.MoveTo(window.PointIn(strip, new Point(30, 20)));
            Assert.Equal(DragDropEffects.None, effects.Last);
            Assert.False(drop.SlotDropAdorner!.IsDropValid);
            Assert.Null(drop.ErrorMessage);

            held.Release();
        }

        Assert.Equal(new[] { "Red", "Blue", null, null }, strip.Cells);
    }

    [AvaloniaFact]
    public void AMoveRemovesFromTheSourceSlot()
    {
        var strip = new CellStrip("Red", "Blue", null, null);
        var drag = new StripDragOperation();
        DragDrop.SetDragOperation(strip, drag);
        DragDrop.SetDropOperation(strip, new StripDropOperation());
        var window = Show(strip);

        window.MouseDrag(window.PointIn(strip, new Point(20, 20)), window.PointIn(strip, new Point(100, 20)));

        Assert.Equal(new[] { null, "Blue", "Red", null }, strip.Cells);
        var (effect, dropInfo) = Assert.Single(drag.Completions);
        Assert.Equal(DragDropEffects.Move, effect);
        Assert.Equal(2, Assert.IsType<SlotDropInfo>(dropInfo).Slot);
        Assert.Null(dropInfo.ReplacedPayload);
        Assert.True(dropInfo.IsReplace);
    }

    [AvaloniaFact]
    public void ACopyLeavesTheSourceSlot()
    {
        var strip = new CellStrip("Red", "Blue", null, null);
        DragDrop.SetDragOperation(strip, new StripDragOperation { AllowedEffects = DragDropEffects.Copy | DragDropEffects.Move });
        DragDrop.SetDropOperation(strip, new StripDropOperation());
        var window = Show(strip);

        window.MouseDrag(window.PointIn(strip, new Point(20, 20)), window.PointIn(strip, new Point(100, 20)), RawInputModifiers.Control);

        Assert.Equal(new[] { "Red", "Blue", "Red", null }, strip.Cells);
    }

    [AvaloniaFact]
    public void SwapOnDropDefaultsToFalse() => Assert.False(new StripDragOperation().SwapOnDrop);

    [AvaloniaTheory]
    [InlineData(true, new[] { "Blue", "Red" })]
    [InlineData(false, new[] { null, "Red" })]
    public void SwapOnDropTradesTheTwoSlots(bool swap, string?[] expected)
    {
        var strip = new CellStrip("Red", "Blue", null, null);
        DragDrop.SetDragOperation(strip, new StripDragOperation { SwapOnDrop = swap });
        DragDrop.SetDropOperation(strip, new StripDropOperation());
        var window = Show(strip);

        window.MouseDrag(window.PointIn(strip, new Point(20, 20)), window.PointIn(strip, new Point(60, 20)));

        Assert.Equal(expected.Concat(new string?[] { null, null }), strip.Cells);
    }

    [AvaloniaFact]
    public void DroppingOffTheSurfaceRemovesFromTheSourceSlot()
    {
        var strip = new CellStrip("Red", "Blue", null, null);
        DragDrop.SetDragOperation(strip, new StripDragOperation { RemoveOnDropOutside = true });
        var window = Show(strip);

        window.MouseDrag(window.PointIn(strip, new Point(60, 20)), OnBackground);

        Assert.Equal(new[] { "Red", null, null, null }, strip.Cells);
    }

    [AvaloniaFact]
    public void ACommandOnlySurfaceReceivesTheSlot()
    {
        DropEventArgs? args = null;
        var strip = new CellStrip(null, null, null, null);
        DragDrop.SetDropOperation(strip, new CommandOnlyStripDropOperation { PayloadCommand = new RelayCommand(a => args = (DropEventArgs?)a) });
        var source = new Border { Background = Brushes.Green, Width = 100, Height = 100 };
        var drag = new RecordingDragOperation { Payload = "Green" };
        DragDrop.SetDragOperation(source, drag);
        var window = Show(source, strip);

        window.MouseDrag(window.PointIn(source), window.PointIn(strip, new Point(100, 30)));

        Assert.NotNull(args);
        Assert.Equal(2, args.Slot);
        Assert.Equal(["Green"], args.Items);
        Assert.Equal(new Point(100, 30), args.Position);
        Assert.Equal(new string?[4], strip.Cells);
        var (effect, dropInfo) = Assert.Single(drag.Completions);
        Assert.Equal(DragDropEffects.Move, effect);
        Assert.Equal(2, Assert.IsType<SlotDropInfo>(dropInfo).Slot);
        Assert.False(dropInfo.IsReplace);
    }

    [AvaloniaFact]
    public void SwappingAListItemOntoAnOccupiedSlotTradesThem()
    {
        var items = new ObservableCollection<string> { "Lime", "Navy" };
        var list = new ListBox { ItemsSource = items, Width = 100, Height = 100, ItemTemplate = new FuncDataTemplate<string>((_, _) => new TextBlock { Height = 30 }) };
        DragDrop.SetDragOperation(list, new CollectionDragOperation { SourceCollection = items, SwapOnDrop = true });
        var strip = new CellStrip("Red", null);
        DragDrop.SetDropOperation(strip, new StripDropOperation());
        var window = Show(list, strip);

        window.MouseDrag(window.PointIn(list.ContainerFromIndex(0)!), window.PointIn(strip, new Point(20, 20)));

        Assert.Equal(["Lime", null], strip.Cells.AsEnumerable());
        Assert.Equal(["Red", "Navy"], items);
    }

    private static Window Show(params Control[] controls)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 50, VerticalAlignment = VerticalAlignment.Top };
        panel.Children.AddRange(controls);
        return TestWindow.Show(panel);
    }

    // Draws its cells itself, with no child per cell: a row of 40 DIP squares, then a 20 DIP margin that is no cell
    private sealed class CellStrip : Control
    {
        private const double CellSize = 40;

        public CellStrip(params string?[] cells)
        {
            Cells = cells;
            Width = cells.Length * CellSize + 20;
            Height = CellSize;
        }

        public string?[] Cells { get; }

        public static Rect CellBounds(object slot) => new((int)slot * CellSize, 0, CellSize, CellSize);

        public object? CellAt(Point point) =>
            point.X >= 0 && point.X < Cells.Length * CellSize && point.Y >= 0 && point.Y < CellSize ? (int)(point.X / CellSize) : null;

        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.White, new Rect(Bounds.Size));
            for (var i = 0; i < Cells.Length; i++)
            {
                if (Cells[i] is { } color)
                    context.FillRectangle(Brush.Parse(color), CellBounds(i));
            }
        }
    }

    private sealed class StripDragOperation : SlotDragOperation
    {
        private CellStrip Strip => (CellStrip)AttachedControl!;

        public List<(DragDropEffects Effect, DropInfo DropInfo)> Completions { get; } = [];

        protected override object? ResolveSlot(Point point) => Strip.CellAt(point);

        protected override Rect GetSlotBounds(object slot) => CellStrip.CellBounds(slot);

        protected override IReadOnlyList<object> ResolvePayloads(object slot) => Strip.Cells[(int)slot] is { } cell ? [cell] : [];

        protected override void RemoveFrom(object slot, IReadOnlyList<object> payloads, object? replacement) => Strip.Cells[(int)slot] = (string?)replacement;

        public override void DropCompleted(DragDropEffects effect, DragInfo dragInfo, DropInfo dropInfo)
        {
            Completions.Add((effect, dropInfo));
            base.DropCompleted(effect, dragInfo, dropInfo);
        }
    }

    // Takes one tile per cell, and no tile on water
    private sealed class StripDropOperation : SlotDropOperation
    {
        private CellStrip Strip => (CellStrip)AttachedControl!;

        protected override bool TransfersPayload => true;

        protected override object? ResolveSlot(Point point) => Strip.CellAt(point);

        protected override Rect GetSlotBounds(object slot) => CellStrip.CellBounds(slot);

        protected override bool CanDropAt(DragEventArgs e, object slot, IReadOnlyList<object> payloads) =>
            Strip.Cells[(int)slot] != "Aqua" || Reject("Not on water");

        protected override object? TransferTo(object slot, IReadOnlyList<object> values)
        {
            var replaced = Strip.Cells[(int)slot];
            Strip.Cells[(int)slot] = (string)values[0];
            return replaced;
        }
    }

    private sealed class CommandOnlyStripDropOperation : SlotDropOperation
    {
        protected override object? ResolveSlot(Point point) => ((CellStrip)AttachedControl!).CellAt(point);

        protected override Rect GetSlotBounds(object slot) => CellStrip.CellBounds(slot);
    }
}
