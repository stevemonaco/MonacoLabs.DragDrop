using Xunit;

namespace MonacoLabs.DragDrop.Tests;

public class DragDropFormatsTests
{
    [Theory]
    [InlineData("app:message", ":drag-app-message")]
    [InlineData("platform:files", ":drag-platform-files")]
    [InlineData("my.id v2", ":drag-my-id-v2")]
    [InlineData("guid_list-a", ":drag-guid_list-a")]
    public void AFormatsPseudoClassReplacesWhatAPseudoClassCantHoldWithHyphens(string interactionId, string pseudoClass) =>
        Assert.Equal(pseudoClass, DragDropFormats.WindowPseudoClass(interactionId));
}
