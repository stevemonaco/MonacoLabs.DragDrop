using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace MonacoLabs.DragDrop;

internal static class CollectionReorder
{
    private static readonly ConcurrentDictionary<Type, MethodInfo?> MoveMethods = new();

    /// <summary>
    /// Plans the moves that put the items at <paramref name="origins"/> consecutively, in that order, where an insertion at
    /// <paramref name="insertionIndex"/> would land them, and the index the first lands at. Both indexes are before any move; no move is a no-op.
    /// </summary>
    public static (IReadOnlyList<(int From, int To)> Moves, int FirstIndex) Plan(IReadOnlyList<int> origins, int insertionIndex, int count)
    {
        var positions = origins.ToArray();
        var dragged = origins.ToHashSet();
        var anchor = insertionIndex;
        while (anchor < count && dragged.Contains(anchor))
            anchor++;

        // Places each item, last first, just before the first item at or after the insertion that stays, then just before the item placed last
        var moves = new List<(int From, int To)>();
        var next = anchor;
        for (var k = positions.Length - 1; k >= 0; k--)
        {
            var from = positions[k];
            var to = from < next ? next - 1 : next;
            if (from != to)
            {
                moves.Add((from, to));
                Shift(positions, from, to);
                positions[k] = to;
            }

            next = to;
        }

        return (moves, positions[0]);
    }

    /// <summary>
    /// The collection's public instance <c>Move(int, int)</c>, or null when its type has none or trimming left it unreachable.
    /// </summary>
    public static Action<int, int>? FindMove(IList collection) =>
        MoveMethods.GetOrAdd(collection.GetType(), FindMoveMethod) is { } method
            ? (from, to) => method.Invoke(collection, BindingFlags.DoNotWrapExceptions, null, [from, to], null)
            : null;

    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Move is optional: when trimming or NativeAOT hides it from reflection, a reorder inserts and removes instead, with the same result.")]
    private static MethodInfo? FindMoveMethod(Type type) => type.GetMethod("Move", BindingFlags.Public | BindingFlags.Instance, [typeof(int), typeof(int)]);

    private static void Shift(int[] positions, int from, int to)
    {
        for (var i = 0; i < positions.Length; i++)
        {
            if (from < to && positions[i] > from && positions[i] <= to)
                positions[i]--;
            else if (to < from && positions[i] >= to && positions[i] < from)
                positions[i]++;
        }
    }
}
