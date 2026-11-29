using Avalonia.Headless.XUnit;
using Avalonia.Input;
using MonacoLabs.DragDrop.Abstractions;
using Xunit;

namespace MonacoLabs.DragDrop.Tests;

public class FormatTests
{
    [Fact]
    public void TheFilesFormatMapsToThePlatformFileDataFormat() =>
        Assert.Equal(DataFormat.File, DragDropFormats.DataFormatFor(PlatformFormats.Files));

    [Fact]
    public void TheTextFormatMapsToThePlatformTextDataFormat() =>
        Assert.Equal(DataFormat.Text, DragDropFormats.DataFormatFor(PlatformFormats.Text));

    [Theory]
    [InlineData("app:default")]
    [InlineData("workers")]
    [InlineData("platform:other")]
    public void OtherFormatsMapToAnInProcessDataFormat(string id)
    {
        var format = DragDropFormats.DataFormatFor(id);

        Assert.Equal(DataFormatKind.InProcess, format.Kind);
        Assert.Equal(DataFormat.CreateInProcessFormat<object>(id), format);
    }

    [Fact]
    public void TheDataFormatForAFormatIsCreatedOnce() =>
        Assert.Same(DragDropFormats.PayloadDataFormat("workers"), DragDropFormats.PayloadDataFormat("workers"));

    [AvaloniaFact]
    public void DragOperationsDefaultToTheAppDefaultFormat() =>
        Assert.All(
            new IDragOperation[] { new ItemDragOperation(), new CollectionDragOperation(), new TreeDragOperation() },
            op => Assert.Equal(["app:default"], op.Formats));

    [AvaloniaFact]
    public void DropOperationsAcceptTheAppDefaultFormatByDefault() =>
        Assert.All(
            new IDropOperation[] { new ItemDropOperation(), new CollectionDropOperation(), new TreeDropOperation() },
            op => Assert.Equal(["app:default"], op.AcceptedFormats));
}
