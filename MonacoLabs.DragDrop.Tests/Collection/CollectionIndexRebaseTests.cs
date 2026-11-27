using System.Collections.Specialized;
using Xunit;

namespace MonacoLabs.DragDrop.Tests;

public class CollectionIndexRebaseTests
{
    [Theory]
    [InlineData("add", 0, 1, 0, 3, 4)]
    [InlineData("add", 3, 2, 0, 3, 5)]
    [InlineData("add", 4, 1, 0, 3, 3)]
    [InlineData("add", -1, 1, 0, 3, null)]
    [InlineData("remove", 0, 1, 0, 3, 2)]
    [InlineData("remove", 2, 2, 0, 3, null)]
    [InlineData("remove", 3, 1, 0, 3, null)]
    [InlineData("remove", 4, 1, 0, 3, 3)]
    [InlineData("remove", -1, 1, 0, 3, null)]
    [InlineData("replace", 3, 1, 0, 3, null)]
    [InlineData("replace", 1, 1, 0, 3, 3)]
    [InlineData("move", 3, 1, 0, 3, 0)]
    [InlineData("move", 2, 2, 5, 3, 6)]
    [InlineData("move", 0, 1, 5, 3, 2)]
    [InlineData("move", 5, 1, 0, 3, 4)]
    [InlineData("move", 5, 1, 3, 3, 4)]
    [InlineData("move", 1, 1, 2, 3, 3)]
    [InlineData("reset", 0, 0, 0, 3, null)]
    public void AnIndexFollowsTheChangeOrIsForgotten(string action, int start, int count, int to, int index, int? expected) =>
        Assert.Equal(expected, CollectionIndexRebase.Rebase(index, Change(action, start, count, to)));

    [Fact]
    public void RebasingMatchesWhereTheItemEndsUp()
    {
        var list = Enumerable.Range(0, 8).Select(x => $"item {x}").ToList();
        var original = list[5];
        var index = 5;
        (string Action, int Start, int Count, int To)[] changes = [("add", 0, 2, 0), ("move", 1, 1, 6), ("remove", 3, 1, 0), ("move", 6, 1, 0)];

        foreach (var (action, start, count, to) in changes)
        {
            Apply(list, action, start, count, to);
            index = CollectionIndexRebase.Rebase(index, Change(action, start, count, to))!.Value;
            Assert.Same(original, list[index]);
        }
    }

    private static NotifyCollectionChangedEventArgs Change(string action, int start, int count, int to)
    {
        var items = Enumerable.Range(0, count).Select(x => (object)$"changed {x}").ToList();
        return action switch
        {
            "add" => new(NotifyCollectionChangedAction.Add, items, start),
            "remove" => new(NotifyCollectionChangedAction.Remove, items, start),
            "replace" => new(NotifyCollectionChangedAction.Replace, items, items, start),
            "move" => new(NotifyCollectionChangedAction.Move, items, to, start),
            _ => new(NotifyCollectionChangedAction.Reset)
        };
    }

    private static void Apply(List<string> list, string action, int start, int count, int to)
    {
        if (action == "add")
        {
            list.InsertRange(start, Enumerable.Range(0, count).Select(x => $"added {x}"));
        }
        else if (action == "remove")
        {
            list.RemoveRange(start, count);
        }
        else if (action == "move")
        {
            var moved = list.GetRange(start, count);
            list.RemoveRange(start, count);
            list.InsertRange(to, moved);
        }
    }
}
