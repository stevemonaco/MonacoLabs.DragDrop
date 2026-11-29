using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.VisualTree;
using System.Collections.Specialized;
using Xunit;
using AvaDragDrop = Avalonia.Input.DragDrop;

namespace MonacoLabs.DragDrop.Tests;

public class DragSessionTests
{
    [AvaloniaFact]
    public void EndingTheDragDisposesThePreview()
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A" });
        DragPreviewAdorner? preview = null;
        var layer = AdornerLayer.GetAdornerLayer(scene.Source)!;
        NotifyCollectionChangedEventHandler capture = (_, e) => preview ??= e.NewItems?.OfType<DragPreviewAdorner>().FirstOrDefault();
        layer.Children.CollectionChanged += capture;

        scene.Window.MouseDrag(scene.InSource, scene.InTarget);
        layer.Children.CollectionChanged -= capture;

        Assert.NotNull(preview);
        Assert.DoesNotContain(preview, layer.Children);
        Assert.True(preview.IsDisposed);
    }

    [AvaloniaTheory]
    [InlineData(Outcome.DropOnTarget)]
    [InlineData(Outcome.DropOnBackground)]
    [InlineData(Outcome.Cancel)]
    public void TheDragVisualIsDraggingUntilTheDragEndsWhateverTheOutcome(Outcome outcome)
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A", RemoveOnDropOutside = true });

        using (var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget))
        {
            drag.MoveTo(outcome == Outcome.DropOnBackground ? scene.OnBackground : scene.InTarget);
            Assert.Contains(":dragging", scene.Source.Classes);

            if (outcome == Outcome.Cancel)
                drag.Cancel();
        }

        Assert.DoesNotContain(":dragging", scene.Source.Classes);
    }

    [AvaloniaTheory]
    [InlineData(Outcome.DropOnTarget, true)]
    [InlineData(Outcome.DropOnBackground, true)]
    [InlineData(Outcome.Cancel, true)]
    [InlineData(Outcome.DropOnTarget, false)]
    public void TheWindowIsDragActiveWhileADragRuns(Outcome outcome, bool showPreview)
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A", ShowDragPreview = showPreview, RemoveOnDropOutside = outcome == Outcome.DropOnBackground });
        Assert.DoesNotContain(":dragactive", scene.Window.Classes);

        using (var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget))
        {
            drag.MoveTo(outcome == Outcome.DropOnBackground ? scene.OnBackground : scene.InTarget);
            Assert.Contains(":dragactive", scene.Window.Classes);

            if (outcome == Outcome.Cancel)
                drag.Cancel();
        }

        Assert.DoesNotContain(":dragactive", scene.Window.Classes);
    }

    [AvaloniaTheory]
    [InlineData(Outcome.DropOnTarget)]
    [InlineData(Outcome.DropOnBackground)]
    [InlineData(Outcome.Cancel)]
    public void TheWindowHasAPseudoClassPerInteractionIdWhileTheDragRuns(Outcome outcome)
    {
        var operation = new ItemDragOperation
        {
            Payload = "A",
            InteractionIds = ["app:default", "platform:text"],
            RemoveOnDropOutside = outcome == Outcome.DropOnBackground
        };
        var scene = Scene.Show(operation);
        Assert.Empty(DragClasses(scene.Window));

        using (var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget))
        {
            drag.MoveTo(outcome == Outcome.DropOnBackground ? scene.OnBackground : scene.InTarget);
            Assert.Equal([":drag-app-default", ":drag-platform-text"], DragClasses(scene.Window));
            Assert.Contains(":dragactive", scene.Window.Classes);

            if (outcome == Outcome.Cancel)
                drag.Cancel();
        }

        Assert.Empty(DragClasses(scene.Window));
    }

    [AvaloniaFact]
    public void TheInteractionIdPseudoClassesAreRemovedAfterAFailedDrag()
    {
        var drop = new ThrowingDropOperation();
        var operation = new ItemDragOperation { Payload = "A" };
        Exception? failure = null;
        operation.DragFailed += (_, e) => failure = e.Exception;
        var scene = Scene.Show(operation, drop: drop);
        using var log = RecordingLogSink.Install();

        scene.Window.MouseDrag(scene.InSource, scene.InTarget);
        // The registry would offer later tests' drags to it until it is collected
        DragDrop.SetDropOperation(scene.Target, null);

        Assert.True(drop.WindowHadPseudoClass);
        Assert.IsType<InvalidOperationException>(failure);
        Assert.Empty(DragClasses(scene.Window));
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ThePreviewIsAddedToTheSourcesAdornerLayerWhenShown(bool showPreview)
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A", ShowDragPreview = showPreview });

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);

        Assert.Equal(showPreview, scene.Preview is not null);
    }

    [AvaloniaFact]
    public void AVisualWithoutSizeHasNoPreview() => Assert.Null(DragPreviewAdorner.Create(new Border(), default));

    [AvaloniaFact]
    public void TheSnapshotShowsTheVisualsNormalLook()
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A" }, new Border { Name = "source", Width = 100, Height = 100 });
        scene.Window.Styles.Add(new Style(x => x.OfType<Border>().Name("source")) { Setters = { new Setter(Border.BackgroundProperty, Brushes.Red) } });
        scene.Window.Styles.Add(new Style(x => x.OfType<Border>().Name("source").Class(":dragging")) { Setters = { new Setter(Border.BackgroundProperty, Brushes.Lime) } });

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);

        Assert.Equal(Brushes.Lime, ((Border)scene.Source).Background);
        Assert.Equal(Colors.Red, WindowSnapshot.Of(SnapshotOf(scene.Preview!))[50, 50]);
    }

    [AvaloniaFact]
    public void TheSnapshotUsesTheRenderScalingAndKeepsABordersCornerRadius()
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A" }, new Border { Background = Brushes.Red, Width = 100, Height = 80, CornerRadius = new CornerRadius(8) });

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);

        Assert.Equal(PixelSize.FromSize(new Size(100, 80), scene.Window.RenderScaling), SnapshotOf(scene.Preview!).PixelSize);
        Assert.Equal(new CornerRadius(8), scene.Preview!.CornerRadius);
    }

    [AvaloniaTheory]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void TheSnapshotShowsTheWholeVisualAtItsSizeAtAnyScaling(double scaling)
    {
        var corner = new Border { Width = 10, Height = 10, Background = Brushes.Blue, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
        var source = new Border { Width = 100, Height = 50, Background = Brushes.Red, Child = corner, HorizontalAlignment = HorizontalAlignment.Left };
        var image = new Image { Width = 100, Height = 50, HorizontalAlignment = HorizontalAlignment.Left };
        var window = TestWindow.Show(new StackPanel { Children = { source, image } });

        image.Source = VisualSnapshot.Take(source, scaling);
        var snapshot = WindowSnapshot.Take(window);

        Assert.Equal(Colors.Red, snapshot[5, 55]);
        Assert.Equal(Colors.Blue, snapshot[95, 95]);
    }

    [AvaloniaFact]
    public void TheSnapshotKeepsATemplatedControlsCornerRadius()
    {
        var source = new ContentControl { Background = Brushes.Red, Width = 100, Height = 100, CornerRadius = new CornerRadius(5) };
        var scene = Scene.Show(new ItemDragOperation { Payload = "A" }, source);

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);

        Assert.Equal(new CornerRadius(5), scene.Preview!.CornerRadius);
    }

    [AvaloniaFact]
    public void ATransparentVisualShowsTheNearestOpaqueBackgroundBehindIt()
    {
        var source = new Border { Background = Brushes.Transparent, Width = 100, Height = 100 };
        var translucent = new Border { Background = new SolidColorBrush(Color.Parse("#80FFFF00")), Child = source };
        var opaque = new Border { Background = Brushes.Yellow, Child = translucent };
        var scene = Scene.Show(new ItemDragOperation { Payload = "A" }, source, opaque);

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);

        Assert.Equal(Brushes.Yellow, BackdropOf(scene.Preview!));
    }

    [AvaloniaFact]
    public void ANonSolidBackgroundCountsAsOpaque()
    {
        var gradient = new LinearGradientBrush { GradientStops = { new GradientStop(Colors.Yellow, 0), new GradientStop(Colors.Transparent, 1) } };
        var source = new Border { Background = Brushes.Transparent, Width = 100, Height = 100 };
        var scene = Scene.Show(new ItemDragOperation { Payload = "A" }, source, new Border { Background = gradient, Child = source });

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);

        Assert.Same(gradient, BackdropOf(scene.Preview!));
    }

    [AvaloniaFact]
    public void ThePreviewIsHiddenUntilTheDragReachesTheWindowThenFollowsThePointer()
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A" });
        var press = scene.Window.PointIn(scene.Source, new Point(30, 40));

        using var drag = HeldMouseDrag.Start(scene.Window, press, scene.InTarget);
        var preview = scene.Preview!;
        Assert.False(preview.IsVisible);

        var pointer = scene.Window.PointIn(scene.Target, new Point(20, 25));
        drag.MoveTo(pointer);

        var layer = AdornerLayer.GetAdornerLayer(scene.Source)!;
        var inLayer = scene.Window.TranslatePoint(pointer, layer)!.Value;
        Assert.True(preview.IsVisible);
        Assert.Equal(inLayer.X - 30, Canvas.GetLeft(preview));
        Assert.Equal(inLayer.Y - 40, Canvas.GetTop(preview));
    }

    [AvaloniaFact]
    public void ThePreviewHidesWhenTheDragLeavesTheWindow()
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A" });

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);
        drag.MoveTo(scene.InTarget);
        Assert.True(scene.Preview!.IsVisible);

        drag.MoveTo(new Point(600, 600));
        Assert.False(scene.Preview!.IsVisible);

        drag.MoveTo(scene.InTarget);
        Assert.True(scene.Preview!.IsVisible);
    }

    [AvaloniaFact]
    public void ThePreviewHidesOnDropAndLeavesTheLayer()
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A" });
        var layer = AdornerLayer.GetAdornerLayer(scene.Source)!;
        var visibility = new List<bool>();

        using (var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget))
        {
            var preview = scene.Preview!;
            preview.PropertyChanged += (_, e) => { if (e.Property == Visual.IsVisibleProperty && preview.Parent is not null) visibility.Add(preview.IsVisible); };
            drag.MoveTo(scene.InTarget);
            drag.Release();
        }

        Assert.Equal([true, false], visibility);
        Assert.Empty(layer.Children.OfType<DragPreviewAdorner>());
    }

    [AvaloniaFact]
    public void ThePreviewShowsWhetherTheDropWouldCopyOrRemove()
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A", AllowedEffects = DragDropEffects.Copy | DragDropEffects.Move, RemoveOnDropOutside = true });

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);
        drag.MoveTo(scene.InTarget);
        Assert.Empty(EffectClasses(scene.Preview!));

        drag.MoveTo(scene.InTarget, RawInputModifiers.Control);
        Assert.Equal([":copy"], EffectClasses(scene.Preview!));

        drag.MoveTo(scene.OnBackground, RawInputModifiers.Control);
        Assert.Equal([":remove"], EffectClasses(scene.Preview!));
    }

    [AvaloniaFact]
    public void ThePreviewShowsNoDropWhereNothingAcceptsTheDrag()
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A" });

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);
        drag.MoveTo(scene.OnBackground);

        Assert.Equal([":nodrop"], EffectClasses(scene.Preview!));
    }

    [AvaloniaTheory]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public void TheSessionAllowsDropsOnTheWindowOnlyForTheDrag(bool showPreview, bool removeOnDropOutside, bool allowsDrops)
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A", ShowDragPreview = showPreview, RemoveOnDropOutside = removeOnDropOutside });

        using (HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget))
            Assert.Equal(allowsDrops, AvaDragDrop.GetAllowDrop(scene.Window));

        Assert.False(scene.Window.IsSet(AvaDragDrop.AllowDropProperty));
    }

    [AvaloniaFact]
    public void AWindowThatAlreadyAllowsDropsKeepsIt()
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A" });
        AvaDragDrop.SetAllowDrop(scene.Window, true);

        scene.Window.MouseDrag(scene.InSource, scene.InTarget);

        Assert.True(AvaDragDrop.GetAllowDrop(scene.Window));
    }

    [AvaloniaTheory]
    [InlineData(false, DragDropEffects.Move, DragDropEffects.None)]
    [InlineData(true, DragDropEffects.Copy | DragDropEffects.Move, DragDropEffects.Move)]
    [InlineData(true, DragDropEffects.Copy | DragDropEffects.Link, DragDropEffects.Copy)]
    [InlineData(true, DragDropEffects.Link, DragDropEffects.Link)]
    public void WhereNothingAllowsDropsTheSessionReportsNoneOrTheRemoveEffect(bool removeOnDropOutside, DragDropEffects allowed, DragDropEffects reported)
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A", AllowedEffects = allowed, RemoveOnDropOutside = removeOnDropOutside });
        using var effects = new ReportedEffects(scene.Window);

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);
        drag.MoveTo(scene.OnBackground);

        Assert.Equal(reported, effects.Last);
    }

    [AvaloniaFact]
    public void OverAnElementThatAllowsDropsTheSessionLeavesTheEffectAlone()
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A" });
        using var effects = new ReportedEffects(scene.Window);

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);
        drag.MoveTo(scene.InTarget);

        Assert.Equal(DragDropEffects.Move, effects.Last);
    }

    [AvaloniaTheory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void ADropWhereNothingAllowsDropsIsOutsideAnyTargetWithRemoveOnDropOutside(bool removeOnDropOutside, int calls)
    {
        var operation = new OutsideRecordingDragOperation { Payload = "A", RemoveOnDropOutside = removeOnDropOutside };
        var scene = Scene.Show(operation);

        scene.Window.MouseDrag(scene.InSource, scene.OnBackground);

        Assert.Equal(calls, operation.Outside.Count);
    }

    [AvaloniaFact]
    public void ADropOnATargetIsNotOutside()
    {
        var operation = new OutsideRecordingDragOperation { Payload = "A", RemoveOnDropOutside = true };
        var scene = Scene.Show(operation);

        scene.Window.MouseDrag(scene.InSource, scene.InTarget);

        Assert.Empty(operation.Outside);
    }

    [AvaloniaFact]
    public void AWindowThatAllowsDropsItselfStillHasAreasOutsideAnyTarget()
    {
        var operation = new OutsideRecordingDragOperation { Payload = "A", RemoveOnDropOutside = true };
        var scene = Scene.Show(operation);
        AvaDragDrop.SetAllowDrop(scene.Window, true);
        using var effects = new ReportedEffects(scene.Window);

        using (var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.OnBackground))
        {
            drag.MoveTo(scene.OnBackground);
            Assert.Equal(DragDropEffects.Move, effects.Last);
            Assert.Equal([":remove"], EffectClasses(scene.Preview!));
            drag.Release();
        }

        Assert.Single(operation.Outside);
        Assert.Null(operation.Payload);
    }

    [AvaloniaFact]
    public void AnAreaWhoseDragEventsTheAppHandlesIsNotOutsideAnyTarget()
    {
        var operation = new OutsideRecordingDragOperation { Payload = "A", AllowedEffects = DragDropEffects.Copy | DragDropEffects.Move, RemoveOnDropOutside = true };
        var scene = Scene.Show(operation);
        AvaDragDrop.SetAllowDrop(scene.Window, true);
        var appDrops = 0;
        scene.Window.AddHandler(AvaDragDrop.DragEnterEvent, AcceptAsCopy);
        scene.Window.AddHandler(AvaDragDrop.DragOverEvent, AcceptAsCopy);
        scene.Window.AddHandler(AvaDragDrop.DropEvent, (s, e) => { appDrops++; AcceptAsCopy(s, e); });
        using var effects = new ReportedEffects(scene.Window);

        using (var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.OnBackground))
        {
            drag.MoveTo(scene.OnBackground);
            Assert.Equal(DragDropEffects.Copy, effects.Last);
            Assert.Equal([":copy"], EffectClasses(scene.Preview!));
            drag.Release();
        }

        Assert.Equal(1, appDrops);
        Assert.Empty(operation.Outside);
        Assert.Equal("A", operation.Payload);

        static void AcceptAsCopy(object? sender, DragEventArgs e)
        {
            e.DragEffects = DragDropEffects.Copy;
            e.Handled = true;
        }
    }

    [AvaloniaTheory]
    [InlineData(Outcome.Cancel)]
    [InlineData(Outcome.DropOutsideTheWindow)]
    public void ACanceledDragOrADropOutsideTheWindowIsNeverOutsideAnyTarget(Outcome outcome)
    {
        var operation = new OutsideRecordingDragOperation { Payload = "A", RemoveOnDropOutside = true };
        var scene = Scene.Show(operation);

        using (var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget))
        {
            drag.MoveTo(scene.OnBackground);
            if (outcome == Outcome.Cancel)
                drag.Cancel();
            else
                drag.MoveTo(new Point(600, 600));
        }

        Assert.Empty(operation.Outside);
        Assert.Equal("A", operation.Payload);
    }

    [AvaloniaFact]
    public void ThePreviewIsPassiveTranslucentShadowedAndOnTop()
    {
        var source = new Border { Background = Brushes.Red, Width = 50, Height = 50 };
        TestWindow.Show(source);

        using var preview = DragPreviewAdorner.Create(source, default)!;

        Assert.False(preview.IsHitTestVisible);
        Assert.Equal(0.6, preview.Opacity);
        Assert.Equal(BoxShadows.Parse("0 8 20 0 #40000000"), preview.BoxShadow);
        Assert.Equal(int.MaxValue, preview.ZIndex);
    }

    [AvaloniaFact]
    public void APreviewOfSeveralPayloadsShowsTheirCount()
    {
        var items = new List<string> { "a", "b", "c" };
        var list = new ListBox
        {
            SelectionMode = SelectionMode.Multiple,
            ItemsSource = items,
            Width = 150,
            Height = 200,
            HorizontalAlignment = HorizontalAlignment.Left,
            ItemTemplate = new FuncDataTemplate<string>((_, _) => new TextBlock { Height = 30 })
        };
        DragDrop.SetDragOperation(list, new CollectionDragOperation { SourceCollection = items });
        var window = TestWindow.Show(list);
        list.Selection.Select(0);
        list.Selection.Select(2);
        using var single = DragPreviewAdorner.Create(list, default)!;

        using (var drag = HeldMouseDrag.Start(window, window.PointIn(list.ContainerFromIndex(0)!), new Point(300, 100)))
        {
            drag.MoveTo(new Point(310, 110));

            var preview = AdornerLayer.GetAdornerLayer(list)!.Children.OfType<DragPreviewAdorner>().Single();
            Assert.Equal(2, preview.PayloadCount);
            Assert.Contains(":multiple", preview.Classes);
            var count = preview.GetVisualDescendants().OfType<TextBlock>().Single();
            Assert.Equal("2", count.Text);
            Assert.Equal((12, FontWeight.SemiBold, Colors.White), (count.FontSize, count.FontWeight, ((ISolidColorBrush)count.Foreground!).Color));
            var badge = (Border)count.Parent!;
            Assert.Equal(Color.Parse("#0078D4"), ((ISolidColorBrush)badge.Background!).Color);
            Assert.Equal((20, new CornerRadius(10)), (badge.Height, badge.CornerRadius));
            Assert.Equal((HorizontalAlignment.Right, VerticalAlignment.Top), (badge.HorizontalAlignment, badge.VerticalAlignment));
            Assert.Equal(new Thickness(0, -8, -8, 0), badge.Margin);
            drag.Cancel();
        }

        Assert.Equal(1, single.PayloadCount);
        Assert.DoesNotContain(":multiple", single.Classes);
        Assert.Empty(single.GetVisualDescendants().OfType<TextBlock>());
    }

    [AvaloniaFact]
    public void AContentPreviewShowsItsContentWithTheStatesAndBadgeOfASnapshot()
    {
        var content = new Border { Width = 80, Height = 30 };

        using var preview = DragPreviewAdorner.ForContent(content, new RelativePoint(10, 5, RelativeUnit.Absolute), payloadCount: 3);
        preview.MoveTo(new Point(100, 100));
        preview.SetEffect(DragDropEffects.None, isRemoving: false);

        Assert.Contains(content, preview.GetVisualDescendants());
        Assert.Equal((90d, 95d), (Canvas.GetLeft(preview), Canvas.GetTop(preview)));
        Assert.Equal([":nodrop"], EffectClasses(preview));
        Assert.Equal(3, preview.PayloadCount);
        Assert.Contains(":multiple", preview.Classes);
        Assert.Equal("3", preview.GetVisualDescendants().OfType<TextBlock>().Single().Text);
        Assert.False(preview.IsHitTestVisible);
        Assert.Equal(0.6, preview.Opacity);
        Assert.Equal(BoxShadows.Parse("0 8 20 0 #40000000"), preview.BoxShadow);
        Assert.Equal(int.MaxValue, preview.ZIndex);
    }

    [AvaloniaFact]
    public void AContentPreviewPaintsNoBackdropAndKeepsNoCornerRadius()
    {
        var content = new Border { Background = Brushes.Transparent, CornerRadius = new CornerRadius(8), Width = 80, Height = 30 };

        using var preview = DragPreviewAdorner.ForContent(content, default);

        Assert.Same(content, preview.Child);
        Assert.Equal(default, preview.CornerRadius);
    }

    [AvaloniaFact]
    public void DisposingAContentPreviewReleasesItsContentForReuse()
    {
        var content = new Border { Width = 80, Height = 30 };
        var single = DragPreviewAdorner.ForContent(content, default);
        single.Dispose();
        var several = DragPreviewAdorner.ForContent(content, default, payloadCount: 2);
        several.Dispose();

        using var again = DragPreviewAdorner.ForContent(content, default);

        Assert.Same(again, content.Parent);
        Assert.True(single.IsDisposed && several.IsDisposed);
    }

    [AvaloniaFact]
    public void TheSessionShowsThePreviewCreateDragPreviewReturns()
    {
        var content = new Border { Width = 40, Height = 20 };
        var operation = new PreviewingDragOperation { Payload = "A", Build = (_, _, offset) => DragPreviewAdorner.ForContent(content, new RelativePoint(offset, RelativeUnit.Absolute)) };
        var scene = Scene.Show(operation);

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);

        Assert.Same(content, scene.Preview?.Child);
        var call = Assert.Single(operation.Calls);
        Assert.Equal("A", call.Info.Payload);
        Assert.Same(scene.Source, call.Visual);
        Assert.Equal(scene.Window.TranslatePoint(scene.InSource, scene.Source), call.Offset);
        drag.Cancel();
    }

    [AvaloniaFact]
    public void ANullPreviewShowsNone()
    {
        var scene = Scene.Show(new PreviewingDragOperation { Payload = "A", Build = (_, _, _) => null });

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);
        Assert.Null(scene.Preview);
        drag.MoveTo(scene.Window.PointIn(scene.Target, new Point(40, 40)));
        drag.Release();

        Assert.Equal("A", scene.Drop.PayloadTarget);
    }

    [AvaloniaFact]
    public void CreateDragPreviewRunsBeforeTheVisualIsDragging()
    {
        var operation = new PreviewingDragOperation { Payload = "A", Build = (_, visual, offset) => DragPreviewAdorner.Create(visual!, offset) };
        var scene = Scene.Show(operation);

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);

        Assert.False(Assert.Single(operation.Calls).VisualWasDragging);
        Assert.Contains(":dragging", scene.Source.Classes);
        drag.Cancel();
    }

    [AvaloniaFact]
    public void WithoutADragVisualThePreviewUsesTheAttachedControlsLayer()
    {
        var operation = new PreviewingDragOperation { Payload = "A", HasDragVisual = false, Build = (_, _, offset) => DragPreviewAdorner.ForContent(new Border(), new RelativePoint(offset, RelativeUnit.Absolute)) };
        var scene = Scene.Show(operation);

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);

        Assert.NotNull(scene.Preview);
        var call = Assert.Single(operation.Calls);
        Assert.Null(call.Visual);
        Assert.Equal(scene.Window.TranslatePoint(scene.InSource, scene.Source), call.Offset);
        drag.Cancel();
    }

    [AvaloniaFact]
    public void WithoutShowDragPreviewCreateDragPreviewIsNotCalled()
    {
        var operation = new PreviewingDragOperation { Payload = "A", ShowDragPreview = false, Build = (_, visual, offset) => DragPreviewAdorner.Create(visual!, offset) };
        var scene = Scene.Show(operation);

        scene.Window.MouseDrag(scene.InSource, scene.InTarget);

        Assert.Empty(operation.Calls);
        Assert.Equal("A", scene.Drop.PayloadTarget);
    }

    [AvaloniaFact]
    public void DragPreviewTemplateDefaultsToNull() => Assert.Null(new ItemDragOperation().DragPreviewTemplate);

    [AvaloniaFact]
    public void DragPreviewGrabPointDefaultsToNull() => Assert.Null(new ItemDragOperation().DragPreviewGrabPoint);

    [AvaloniaFact]
    public void ATemplatePreviewShowsTheFirstPayloadThroughTheTemplate()
    {
        var operation = new SeveralPayloadsDragOperation(["A", "B"]) { DragPreviewTemplate = CardTemplate() };
        var scene = Scene.Show(operation);

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);

        var preview = scene.Preview!;
        var card = preview.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "card");
        Assert.Equal("A", card.DataContext);
        Assert.Equal("A", card.Text);
        Assert.Equal(2, preview.PayloadCount);
        drag.Cancel();
    }

    [AvaloniaFact]
    public void ATemplatePreviewKeepsThePressesRelativePoint()
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A", DragPreviewTemplate = CardTemplate() });
        var pointer = scene.Window.PointIn(scene.Target, new Point(40, 40));

        using var drag = HeldMouseDrag.Start(scene.Window, scene.Window.PointIn(scene.Source, new Point(25, 75)), scene.InTarget);
        drag.MoveTo(pointer);
        scene.Window.UpdateLayout();

        var inLayer = scene.Window.TranslatePoint(pointer, AdornerLayer.GetAdornerLayer(scene.Source)!)!.Value;
        Assert.Equal((inLayer.X - 0.25 * 40, inLayer.Y - 0.75 * 20), (Canvas.GetLeft(scene.Preview!), Canvas.GetTop(scene.Preview!)));
        drag.Cancel();
    }

    [AvaloniaFact]
    public void WithoutADragVisualATemplatePreviewIsCentered()
    {
        var scene = Scene.Show(new PreviewingDragOperation { Payload = "A", HasDragVisual = false, DragPreviewTemplate = CardTemplate(), Build = null });
        var pointer = scene.Window.PointIn(scene.Target, new Point(40, 40));

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);
        drag.MoveTo(pointer);
        scene.Window.UpdateLayout();

        var inLayer = scene.Window.TranslatePoint(pointer, AdornerLayer.GetAdornerLayer(scene.Source)!)!.Value;
        Assert.Equal((inLayer.X - 20, inLayer.Y - 10), (Canvas.GetLeft(scene.Preview!), Canvas.GetTop(scene.Preview!)));
        drag.Cancel();
    }

    [AvaloniaFact]
    public void ARelativeGrabPointHoldsATemplatePreviewAtThatFractionOfItsSize()
    {
        var operation = new ItemDragOperation { Payload = "A", DragPreviewTemplate = CardTemplate(), DragPreviewGrabPoint = RelativePoint.Center };
        DragInfo? started = null;
        operation.DragStarted += (_, e) => started = e.DragInfo;
        var scene = Scene.Show(operation);
        var pointer = scene.Window.PointIn(scene.Target, new Point(40, 40));

        using var drag = HeldMouseDrag.Start(scene.Window, scene.Window.PointIn(scene.Source, new Point(25, 75)), scene.InTarget);
        drag.MoveTo(pointer);
        scene.Window.UpdateLayout();

        var inLayer = scene.Window.TranslatePoint(pointer, AdornerLayer.GetAdornerLayer(scene.Source)!)!.Value;
        Assert.Equal((inLayer.X - 20, inLayer.Y - 10), (Canvas.GetLeft(scene.Preview!), Canvas.GetTop(scene.Preview!)));
        Assert.Equal(new Point(25, 75), started!.GrabOffset);
        drag.Cancel();
    }

    [AvaloniaFact]
    public void AnAbsoluteGrabPointHoldsATemplatePreviewThatManyDipsFromItsTopLeft()
    {
        var grabPoint = new RelativePoint(12, 6, RelativeUnit.Absolute);
        var scene = Scene.Show(new ItemDragOperation { Payload = "A", DragPreviewTemplate = CardTemplate(), DragPreviewGrabPoint = grabPoint });
        var pointer = scene.Window.PointIn(scene.Target, new Point(40, 40));

        using var drag = HeldMouseDrag.Start(scene.Window, scene.Window.PointIn(scene.Source, new Point(25, 75)), scene.InTarget);
        drag.MoveTo(pointer);
        scene.Window.UpdateLayout();

        var inLayer = scene.Window.TranslatePoint(pointer, AdornerLayer.GetAdornerLayer(scene.Source)!)!.Value;
        Assert.Equal((inLayer.X - 12, inLayer.Y - 6), (Canvas.GetLeft(scene.Preview!), Canvas.GetTop(scene.Preview!)));
        drag.Cancel();
    }

    [AvaloniaFact]
    public void AGrabPointAlsoPlacesASnapshot()
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A", DragPreviewGrabPoint = RelativePoint.Center });
        var pointer = scene.Window.PointIn(scene.Target, new Point(40, 40));

        using var drag = HeldMouseDrag.Start(scene.Window, scene.Window.PointIn(scene.Source, new Point(25, 75)), scene.InTarget);
        drag.MoveTo(pointer);

        Assert.NotNull(SnapshotOf(scene.Preview!));
        var inLayer = scene.Window.TranslatePoint(pointer, AdornerLayer.GetAdornerLayer(scene.Source)!)!.Value;
        Assert.Equal((inLayer.X - 50, inLayer.Y - 50), (Canvas.GetLeft(scene.Preview!), Canvas.GetTop(scene.Preview!)));
        drag.Cancel();
    }

    [AvaloniaFact]
    public void AContentPreviewResolvesARelativeGrabPointOnceLaidOut()
    {
        using var preview = DragPreviewAdorner.ForContent(new Border { Width = 80, Height = 30 }, RelativePoint.Center);
        preview.MoveTo(new Point(100, 100));

        var window = TestWindow.Show(new Canvas { Children = { preview } });
        window.UpdateLayout();

        Assert.Equal((60d, 85d), (Canvas.GetLeft(preview), Canvas.GetTop(preview)));
    }

    [AvaloniaFact]
    public void APreviewCanShowARegionOfTheDragVisual()
    {
        var quadrant = new Border { Width = 50, Height = 50, Background = Brushes.Blue, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
        var source = new Border { Width = 100, Height = 100, Background = Brushes.Red, Child = quadrant };
        var region = new Rect(50, 50, 50, 50);
        var scene = Scene.Show(new PreviewingDragOperation { Payload = "A", Build = (info, visual, offset) => DragPreviewAdorner.ForRegion(visual!, region, offset, info.Payloads.Count) }, source);
        var pointer = scene.Window.PointIn(scene.Target, new Point(40, 40));

        using var drag = HeldMouseDrag.Start(scene.Window, scene.Window.PointIn(source, new Point(60, 70)), scene.InTarget);
        drag.MoveTo(pointer);

        var snapshot = SnapshotOf(scene.Preview!);
        Assert.Equal(PixelSize.FromSize(region.Size, scene.Window.RenderScaling), snapshot.PixelSize);
        Assert.Equal(Colors.Blue, WindowSnapshot.Of(snapshot)[1, 1]);
        Assert.Equal(Colors.Blue, WindowSnapshot.Of(snapshot)[48, 48]);
        var inLayer = scene.Window.TranslatePoint(pointer, AdornerLayer.GetAdornerLayer(source)!)!.Value;
        Assert.Equal((inLayer.X - 10, inLayer.Y - 20), (Canvas.GetLeft(scene.Preview!), Canvas.GetTop(scene.Preview!)));
        drag.Cancel();
    }

    [AvaloniaFact]
    public void ATargetsPlacementPreviewReplacesTheFloatingPreview()
    {
        var drop = new PlacingDropOperation();
        var scene = Scene.Show(new ItemDragOperation { Payload = "A" }, drop: drop);
        var layer = AdornerLayer.GetAdornerLayer(scene.Source)!;

        using var drag = HeldMouseDrag.Start(scene.Window, scene.Window.PointIn(scene.Source, new Point(30, 40)), scene.InTarget);
        drag.MoveTo(scene.Window.PointIn(scene.Target, new Point(60, 70)));

        Assert.Equal(new Point(30, 40), drop.LastGrabOffset);
        var placed = scene.Target.TranslatePoint(new Point(25, 25), layer)!.Value;
        Assert.Equal((placed.X, placed.Y), (Canvas.GetLeft(scene.Preview!), Canvas.GetTop(scene.Preview!)));
        Assert.True(scene.Preview!.IsVisible);
        drag.Cancel();
    }

    [AvaloniaFact]
    public void LeavingTheTargetRestoresTheFloatingPreview()
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A" }, drop: new PlacingDropOperation());
        var layer = AdornerLayer.GetAdornerLayer(scene.Source)!;

        using var drag = HeldMouseDrag.Start(scene.Window, scene.Window.PointIn(scene.Source, new Point(30, 40)), scene.InTarget);
        drag.MoveTo(scene.Window.PointIn(scene.Target, new Point(60, 70)));
        drag.MoveTo(scene.OnBackground);

        var pointer = scene.Window.TranslatePoint(scene.OnBackground, layer)!.Value;
        Assert.Equal((pointer.X - 30, pointer.Y - 40), (Canvas.GetLeft(scene.Preview!), Canvas.GetTop(scene.Preview!)));
        drag.Cancel();
    }

    [AvaloniaFact]
    public void ARejectedDragKeepsTheFloatingPreview()
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A" }, drop: new PlacingDropOperation { Message = "No" });
        var layer = AdornerLayer.GetAdornerLayer(scene.Source)!;
        var over = scene.Window.PointIn(scene.Target, new Point(60, 70));

        using var drag = HeldMouseDrag.Start(scene.Window, scene.Window.PointIn(scene.Source, new Point(30, 40)), scene.InTarget);
        drag.MoveTo(over);

        var pointer = scene.Window.TranslatePoint(over, layer)!.Value;
        Assert.Equal((pointer.X - 30, pointer.Y - 40), (Canvas.GetLeft(scene.Preview!), Canvas.GetTop(scene.Preview!)));
        Assert.Contains(":nodrop", scene.Preview!.Classes);
        drag.Cancel();
    }

    [AvaloniaFact]
    public void ATemplateWinsOverTheSnapshot()
    {
        var scene = Scene.Show(new ItemDragOperation { Payload = "A", DragPreviewTemplate = CardTemplate() });

        using var drag = HeldMouseDrag.Start(scene.Window, scene.InSource, scene.InTarget);

        Assert.IsType<TextBlock>(scene.Preview!.Child);
        Assert.Empty(scene.Preview.GetVisualDescendants().OfType<Image>());
        drag.Cancel();
    }

    public enum Outcome { DropOnTarget, DropOnBackground, Cancel, DropOutsideTheWindow }

    private static FuncDataTemplate<object> CardTemplate() =>
        new((_, _) => new TextBlock { Name = "card", Width = 40, Height = 20, [!TextBlock.TextProperty] = new Avalonia.Data.Binding() });

    private static Bitmap SnapshotOf(DragPreviewAdorner preview) => (Bitmap)preview.GetVisualDescendants().OfType<Image>().Single().Source!;

    private static IBrush? BackdropOf(DragPreviewAdorner preview) => ((Border)preview.Child!).Background;

    private static string[] DragClasses(Window window) => [.. window.Classes.Where(c => c.StartsWith(":drag-", StringComparison.Ordinal)).Order()];

    private static string[] EffectClasses(DragPreviewAdorner preview) => [.. preview.Classes.Where(c => c is ":nodrop" or ":copy" or ":remove").Order()];

    private sealed record Scene(Window Window, Control Source, Border Target, RecordingDropOperation Drop)
    {
        public Point InSource => Window.PointIn(Source);
        public Point InTarget => Window.PointIn(Target);
        public Point OnBackground => new(350, 250);
        public DragPreviewAdorner? Preview => AdornerLayer.GetAdornerLayer(Source)!.Children.OfType<DragPreviewAdorner>().SingleOrDefault();

        public static Scene Show(ItemDragOperation operation, Control? source = null, Control? sourceHost = null, RecordingDropOperation? drop = null)
        {
            source ??= new Border { Background = Brushes.Red, Width = 100, Height = 100 };
            DragDrop.SetDragOperation(source, operation);
            var target = new Border { Background = Brushes.Blue, Width = 100, Height = 100 };
            drop ??= new RecordingDropOperation();
            DragDrop.SetDropOperation(target, drop);
            var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 50, VerticalAlignment = VerticalAlignment.Top, Children = { sourceHost ?? source, target } };
            return new Scene(TestWindow.Show(panel), source, target, drop);
        }
    }

    private sealed class PreviewingDragOperation : ItemDragOperation
    {
        // Null keeps the default preview
        public required Func<DragInfo, Control?, Point, DragPreviewAdorner?>? Build { get; init; }

        public bool HasDragVisual { get; init; } = true;

        public List<(DragInfo Info, Control? Visual, Point Offset, bool VisualWasDragging)> Calls { get; } = [];

        protected override Control? ResolveDragVisual(PointerPressedEventArgs pressedEventArgs) => HasDragVisual ? base.ResolveDragVisual(pressedEventArgs) : null;

        protected override DragPreviewAdorner? CreateDragPreview(DragInfo dragInfo, Control? dragVisual, Point grabOffset)
        {
            Calls.Add((dragInfo, dragVisual, grabOffset, dragVisual?.Classes.Contains(":dragging") ?? false));
            return Build is null ? base.CreateDragPreview(dragInfo, dragVisual, grabOffset) : Build(dragInfo, dragVisual, grabOffset);
        }
    }

    // Fails the drag inside its session: the availability check runs IsDropTargetFor when the drag starts
    private sealed class ThrowingDropOperation : RecordingDropOperation
    {
        public bool WindowHadPseudoClass { get; private set; }

        protected override bool IsDropTargetFor(DragEventArgs e)
        {
            WindowHadPseudoClass = TopLevel.GetTopLevel(AttachedControl)!.Classes.Contains(":drag-app-default");
            throw new InvalidOperationException("target failed");
        }
    }

    // Snaps the dragged object's top-left to a 25 DIP grid
    private sealed class PlacingDropOperation : RecordingDropOperation
    {
        public Point? LastGrabOffset { get; private set; }

        public string? Message { get; init; }

        protected override bool CanDrop(DragEventArgs e) => base.CanDrop(e) && (Message is null || Reject(Message));

        protected override Point? ResolvePlacement(Point position, Point grabOffset)
        {
            LastGrabOffset = grabOffset;
            return new Point(Math.Floor((position.X - grabOffset.X) / 25) * 25, Math.Floor((position.Y - grabOffset.Y) / 25) * 25);
        }
    }

    private sealed class SeveralPayloadsDragOperation(IReadOnlyList<object> payloads) : ItemDragOperation
    {
        protected override IReadOnlyList<object> ResolvePayloads(PointerPressedEventArgs pressedEventArgs) => payloads;
    }

    private sealed class OutsideRecordingDragOperation : ItemDragOperation
    {
        public List<DragInfo> Outside { get; } = [];

        protected override void OnDroppedOutside(DragInfo dragInfo)
        {
            Outside.Add(dragInfo);
            base.OnDroppedOutside(dragInfo);
        }
    }
}
