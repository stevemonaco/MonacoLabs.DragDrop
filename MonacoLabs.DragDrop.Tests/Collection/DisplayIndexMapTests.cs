using System.Collections;
using System.Collections.ObjectModel;
using Xunit;

namespace MonacoLabs.DragDrop.Tests;

public class DisplayIndexMapTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 2)]
    [InlineData(5, 5)]
    public void AViewOfTheWholeCollectionMapsEachIndexToItself(int displayIndex, int expected) =>
        Assert.Equal(expected, Map("a,b,c,d,e", "a,b,c,d,e", displayIndex));

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 3)]
    public void AShownItemMapsToItsIndexInTheCollection(int displayIndex, int expected) =>
        Assert.Equal(expected, Map("a,b,c,d,e", "b,d", displayIndex));

    [Fact]
    public void ThePositionAfterTheLastShownItemMapsJustAfterItInTheCollection() =>
        Assert.Equal(4, Map("a,b,c,d,e", "b,d", 2));

    [Fact]
    public void AnEmptyViewMapsToNull() =>
        Assert.Null(Map("a,b,c", "", 0));

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void AShownItemTheCollectionDoesNotContainMapsToNull(int displayIndex) =>
        Assert.Null(Map("a,b,c", "b,x", displayIndex));

    [Theory]
    [InlineData("x,x,c,x", 0, 1)]
    [InlineData("x,x,c,x", 1, 3)]
    [InlineData("x,x,c,x", 2, 4)]
    [InlineData("x,x,c,x", 3, 5)]
    [InlineData("c,x,x,x", 1, 1)]
    [InlineData("c,x,x,x", 3, 5)]
    public void EqualItemsAreMatchedByOccurrence(string view, int displayIndex, int expected) =>
        Assert.Equal(expected, Map("a,x,b,x,c,x", view, displayIndex));

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void AnIndexOutsideTheViewMapsToNull(int displayIndex) =>
        Assert.Null(Map("a,b,c", "a,b", displayIndex));

    [Theory]
    [InlineData("a,b,c,d,e", "a,b,c,d,e")]
    [InlineData("a,b,c,d,e", "b,d")]
    [InlineData("c,a,e,b,d", "a,b,c,d,e")]
    [InlineData("a,x,b,x,c,x", "x,x,c,x")]
    [InlineData("a,x,b,x,c,x", "c,x,x,x")]
    [InlineData("a,x,b,x,c,x", "x,c,x,b,x")]
    [InlineData("a,b,c", "b,y,c")]
    [InlineData("a,b,c", "")]
    public void ABatchMapsEachIndexAsItWouldAlone(string collection, string view)
    {
        var shown = Split(view);
        var list = Split(collection).ToList();
        int[] displayIndexes = [.. Enumerable.Range(-1, shown.Length + 3).Reverse(), 0, shown.Length];

        var batch = DisplayIndexMap.ToCollectionIndexes(shown, list, displayIndexes);

        Assert.Equal(displayIndexes.Select(x => DisplayIndexMap.ToCollectionIndex(shown, list, x)), batch);
    }

    [Fact]
    public void ABatchReadsTheViewAndTheCollectionOnce()
    {
        var collection = new CountingList(Enumerable.Range(0, 1_000).Select(x => (object?)$"item {x % 400}"));
        var view = new CountingList(collection.All.Where((_, i) => i % 2 == 0));
        int[] displayIndexes = [.. Enumerable.Range(0, 100).Select(x => x * 5)];

        DisplayIndexMap.ToCollectionIndexes(view, collection, displayIndexes);

        Assert.InRange(view.Reads, 1, view.Count + displayIndexes.Length);
        Assert.InRange(collection.Reads, 1, collection.Count);
    }

    private static int? Map(string collection, string view, int displayIndex) =>
        DisplayIndexMap.ToCollectionIndex(Split(view), Split(collection).ToList(), displayIndex);

    // Counts reads by index through either interface the mapping reads a list by
    private sealed class CountingList(IEnumerable<object?> items) : Collection<object?>(items.ToList()), IReadOnlyList<object?>, IList
    {
        public int Reads { get; private set; }

        public IEnumerable<object?> All => Items;

        object? IReadOnlyList<object?>.this[int index] => Read(index);

        object? IList.this[int index]
        {
            get => Read(index);
            set => throw new NotSupportedException();
        }

        private object? Read(int index)
        {
            Reads++;
            return this[index];
        }
    }

    private static object?[] Split(string items) => items.Length == 0 ? [] : items.Split(',');
}
