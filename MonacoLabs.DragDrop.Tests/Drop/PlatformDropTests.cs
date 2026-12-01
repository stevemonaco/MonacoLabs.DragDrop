using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Xunit;

namespace MonacoLabs.DragDrop.Tests;

public class PlatformDropTests
{
    [AvaloniaFact]
    public void ATargetAcceptingThePlatformTextFormatTakesTextFromAnotherApp()
    {
        var operation = new ItemDropOperation { AcceptedFormats = [PlatformFormats.Text], PayloadCommand = Record(_ => { }) };
        var (window, target) = Show(operation);
        using var drag = window.SimulateDrag(PlatformData(text: "hello"));

        Assert.Equal(DragDropEffects.Copy, drag.Enter(window.PointIn(target)));
        Assert.Equal(DragDropEffects.Copy, drag.Drop(window.PointIn(target)));
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void APlatformDropWithoutACommandThatCanExecuteShowsNone(bool hasCommand)
    {
        var operation = new ItemDropOperation { AcceptedFormats = [PlatformFormats.Text] };
        if (hasCommand)
            operation.PayloadCommand = new RelayCommand(_ => { }, _ => false);
        var (window, target) = Show(operation);
        using var drag = window.SimulateDrag(PlatformData(text: "hello"));

        Assert.Equal(DragDropEffects.None, drag.Enter(window.PointIn(target)));
        Assert.Equal(DragDropEffects.None, drag.Drop(window.PointIn(target)));
    }

    [AvaloniaFact]
    public void ADragFromThisAppOfferingOnlyAPlatformFormatTheTargetAcceptsIsAPlatformDrop()
    {
        DropEventArgs? args = null;
        var operation = new ItemDropOperation { AcceptedFormats = [PlatformFormats.Text], PayloadCommand = Record(a => args = a) };
        var (window, target) = Show(operation);
        using var drag = window.SimulateDrag(DragData.For(new ItemDragOperation { Formats = ["notes", PlatformFormats.Text] }, "hello"));

        Assert.Equal(DragDropEffects.Copy, drag.Enter(window.PointIn(target)));
        Assert.Equal(DragDropEffects.Copy, drag.Drop(window.PointIn(target)));

        Assert.True(args?.IsPlatformDrop);
        Assert.Equal(["hello"], args?.Items);
    }

    [AvaloniaFact]
    public void AMatchingInProcessFormatMakesTheDropInProcess()
    {
        DropEventArgs? args = null;
        var operation = new ItemDropOperation { AcceptedFormats = ["notes", PlatformFormats.Text], PayloadCommand = Record(a => args = a) };
        var (window, target) = Show(operation);
        using var drag = window.SimulateDrag(DragData.For(new ItemDragOperation { Formats = ["notes", PlatformFormats.Text] }, "hello"));

        drag.Enter(window.PointIn(target));
        Assert.Equal(DragDropEffects.Move, drag.Drop(window.PointIn(target)));

        Assert.False(args?.IsPlatformDrop);
        Assert.Equal("hello", operation.PayloadTarget);
    }

    [AvaloniaFact]
    public async Task APlatformDropOfFilesPassesTheStorageItems()
    {
        DropEventArgs? args = null;
        var operation = new ItemDropOperation { AcceptedFormats = [PlatformFormats.Files], PayloadCommand = Record(a => args = a) };
        var (window, target) = Show(operation);
        var first = await TestFiles.CreateAsync(window, "a.txt");
        var second = await TestFiles.CreateAsync(window, "b.txt");
        using var drag = window.SimulateDrag(PlatformData([first, second]));

        drag.Enter(window.PointIn(target));
        drag.Drop(window.PointIn(target));

        Assert.Equal([first, second], args?.Items);
    }

    [AvaloniaFact]
    public async Task ADragOfSeveralFilesFromThisAppPassesEveryFile()
    {
        DropEventArgs? args = null;
        var operation = new ItemDropOperation { AcceptedFormats = [PlatformFormats.Files], PayloadCommand = Record(a => args = a) };
        var (window, target) = Show(operation);
        var first = await TestFiles.CreateAsync(window, "a.txt");
        var second = await TestFiles.CreateAsync(window, "b.txt");
        using var drag = window.SimulateDrag(DragData.For(new CollectionDragOperation { Formats = ["files", PlatformFormats.Files] }, [first, second]));

        Assert.Equal(DragDropEffects.Copy, drag.Enter(window.PointIn(target)));
        drag.Drop(window.PointIn(target));

        Assert.True(args?.IsPlatformDrop);
        Assert.Equal([first, second], args?.Items);
    }

    [AvaloniaFact]
    public void APlatformDropOfTextPassesTheTextAsTheOnlyItem()
    {
        DropEventArgs? args = null;
        var operation = new ItemDropOperation { AcceptedFormats = [PlatformFormats.Files, PlatformFormats.Text], PayloadCommand = Record(a => args = a) };
        var (window, target) = Show(operation);
        using var drag = window.SimulateDrag(PlatformData(text: "hello"));

        drag.Enter(window.PointIn(target));
        drag.Drop(window.PointIn(target));

        Assert.Equal(["hello"], args?.Items);
    }

    [AvaloniaFact]
    public async Task FilesWinOverTextWhenTheTargetListsBoth()
    {
        DropEventArgs? args = null;
        var operation = new ItemDropOperation { AcceptedFormats = [PlatformFormats.Text, PlatformFormats.Files], PayloadCommand = Record(a => args = a) };
        var (window, target) = Show(operation);
        var file = await TestFiles.CreateAsync(window, "a.txt");
        using var drag = window.SimulateDrag(PlatformData([file], "hello"));

        drag.Enter(window.PointIn(target));
        drag.Drop(window.PointIn(target));

        Assert.Equal([file], args?.Items);
    }

    [AvaloniaFact]
    public void APlatformDropLeavesPayloadTargetAndNeverCompletesTheDrag()
    {
        DropEventArgs? args = null;
        var source = new RecordingDragOperation { Formats = ["notes", PlatformFormats.Text] };
        var operation = new ItemDropOperation { AcceptedFormats = [PlatformFormats.Text], PayloadTarget = "old", PayloadCommand = Record(a => args = a) };
        var (window, target) = Show(operation);
        using var drag = window.SimulateDrag(DragData.For(source, "hello"));

        drag.Enter(window.PointIn(target));
        drag.Drop(window.PointIn(target));

        Assert.Equal("old", operation.PayloadTarget);
        Assert.Empty(source.Completions);
        Assert.True(args?.IsPlatformDrop);
        Assert.Equal(["hello"], args?.Items);
    }

    [AvaloniaFact]
    public void APlatformFormatWhoseResolverReturnsNullCarriesNoData()
    {
        var ids = new List<string> { PlatformFormats.Text, PlatformFormats.Files };

        IDataTransfer withText = DragData.For(new ItemDragOperation { Formats = ids }, "hello");
        IDataTransfer withoutText = DragData.For(new NoTextDragOperation { Formats = ids }, "hello");

        Assert.True(withText.Contains(DataFormat.Text));
        Assert.False(withText.Contains(DataFormat.File));
        Assert.False(withoutText.Contains(DataFormat.Text));
    }

    [AvaloniaFact]
    public async Task FilesThatCannotBeReadUntilTheDropAreAcceptedWhileHoveringAndPassedOnTheDrop()
    {
        DropEventArgs? args = null;
        var operation = new ItemDropOperation { AcceptedFormats = [PlatformFormats.Files], PayloadCommand = Record(a => args = a) };
        var (window, target) = Show(operation);
        var file = await TestFiles.CreateAsync(window, "a.txt");
        var data = new PendingDataTransfer(DataFormat.File, file);
        using var drag = window.SimulateDrag(data);

        Assert.Equal(DragDropEffects.Copy, drag.Enter(window.PointIn(target)));
        Assert.Equal(DragDropEffects.Copy, drag.Over(window.PointIn(target)));

        data.Release();
        Assert.Equal(DragDropEffects.Copy, drag.Drop(window.PointIn(target)));
        Assert.True(args?.IsPlatformDrop);
        Assert.Equal([file], args?.Items);
    }

    [AvaloniaFact]
    public void PendingPlatformDataWithoutACommandShowsNone()
    {
        var operation = new ItemDropOperation { AcceptedFormats = [PlatformFormats.Text] };
        var (window, target) = Show(operation);
        using var drag = window.SimulateDrag(new PendingDataTransfer(DataFormat.Text, "hello"));

        Assert.Equal(DragDropEffects.None, drag.Enter(window.PointIn(target)));
    }

    [AvaloniaFact]
    public void PlatformDataStillUnreadableOnTheDropReportsNone()
    {
        var ran = false;
        var operation = new ItemDropOperation { AcceptedFormats = [PlatformFormats.Text], PayloadCommand = Record(_ => ran = true) };
        var (window, target) = Show(operation);
        using var drag = window.SimulateDrag(new PendingDataTransfer(DataFormat.Text, "hello"));

        Assert.Equal(DragDropEffects.Copy, drag.Enter(window.PointIn(target)));
        Assert.Equal(DragDropEffects.None, drag.Drop(window.PointIn(target)));
        Assert.False(ran);
    }

    private static (Window, Border) Show(ItemDropOperation operation)
    {
        var target = new Border { Background = Brushes.Blue, Width = 100, Height = 100 };
        DragDrop.SetDropOperation(target, operation);
        return (TestWindow.Show(target), target);
    }

    private static DataTransfer PlatformData(IReadOnlyList<IStorageItem>? files = null, string? text = null)
    {
        var data = new DataTransfer();
        foreach (var file in files ?? [])
        {
            var item = new DataTransferItem();
            item.SetFile(file);
            data.Add(item);
        }

        if (text is not null)
        {
            var item = new DataTransferItem();
            item.SetText(text);
            data.Add(item);
        }

        return data;
    }

    private static RelayCommand Record(Action<DropEventArgs?> record) => new(a => record(a as DropEventArgs));

    // Lists its format but hides the value until released, as a browser does until the drop
    private sealed class PendingDataTransfer(DataFormat format, object value) : IDataTransfer, IDataTransferItem
    {
        private bool _released;

        public IReadOnlyList<DataFormat> Formats => [format];
        public IReadOnlyList<IDataTransferItem> Items => [this];

        public void Release() => _released = true;

        public object? TryGetRaw(DataFormat requested) => _released && requested.Equals(format) ? value : null;

        public void Dispose() { }
    }

    private sealed class NoTextDragOperation : ItemDragOperation
    {
        protected override string? ResolvePlatformText(IReadOnlyList<object> payloads) => null;
    }
}
