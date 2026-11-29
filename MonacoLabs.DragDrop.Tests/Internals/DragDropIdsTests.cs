using Xunit;

namespace MonacoLabs.DragDrop.Tests;

public class DragDropIdsTests
{
    [Theory]
    [InlineData("app:message", ":drag-app-message")]
    [InlineData("platform:files", ":drag-platform-files")]
    [InlineData("my.id v2", ":drag-my-id-v2")]
    [InlineData("guid_list-a", ":drag-guid_list-a")]
    public void AnInteractionIdsPseudoClassReplacesWhatAPseudoClassCantHoldWithHyphens(string interactionId, string pseudoClass) =>
        Assert.Equal(pseudoClass, DragDropIds.WindowPseudoClass(interactionId));
}
