using Avalonia.Collections;
using System.Collections.ObjectModel;
using Xunit;

namespace MonacoLabs.DragDrop.Tests;

public class CollectionReorderTests
{
    [Theory]
    [InlineData("abcd", new[] { 2 }, 0, "cabd", 1)]
    [InlineData("abcd", new[] { 0 }, 3, "bcad", 1)]
    [InlineData("abcd", new[] { 0 }, 4, "bcda", 1)]
    [InlineData("abcd", new[] { 1 }, 1, "abcd", 0)]
    [InlineData("abcd", new[] { 1 }, 2, "abcd", 0)]
    [InlineData("abcd", new[] { 0, 2 }, 4, "bdac", 2)]
    [InlineData("abcd", new[] { 0, 2 }, 2, "bacd", 1)]
    [InlineData("abcd", new[] { 2, 0 }, 0, "cabd", 1)]
    [InlineData("abcd", new[] { 1, 2 }, 1, "abcd", 0)]
    [InlineData("abcd", new[] { 1, 2 }, 3, "abcd", 0)]
    [InlineData("abcde", new[] { 1, 3 }, 0, "bdace", 2)]
    [InlineData("abcde", new[] { 3, 1 }, 5, "acedb", 2)]
    public void ThePlannedMovesPutTheItemsConsecutivelyInPayloadOrderAtTheInsertionIndex(
        string items, int[] origins, int insertionIndex, string expected, int moveCount)
    {
        var list = items.ToList();

        var (moves, firstIndex) = CollectionReorder.Plan(origins, insertionIndex, list.Count);
        foreach (var (from, to) in moves)
        {
            var item = list[from];
            list.RemoveAt(from);
            list.Insert(to, item);
        }

        Assert.Equal(expected, new string([.. list]));
        Assert.Equal(moveCount, moves.Count);
        Assert.All(moves, x => Assert.NotEqual(x.From, x.To));
        Assert.Equal(items[origins[0]], list[firstIndex]);
    }

    [Fact]
    public void MoveIsFoundOnCollectionsWithAPublicMoveMethod()
    {
        Assert.NotNull(CollectionReorder.FindMove(new ObservableCollection<string>()));
        Assert.NotNull(CollectionReorder.FindMove(new AvaloniaList<string>()));
        Assert.Null(CollectionReorder.FindMove(new List<string>()));
        Assert.Null(CollectionReorder.FindMove(new string[1]));
    }

    [Fact]
    public void TheFoundMoveMovesTheItem()
    {
        var items = new ObservableCollection<string> { "a", "b", "c" };

        CollectionReorder.FindMove(items)!(0, 2);

        Assert.Equal(["b", "c", "a"], items);
    }
}
