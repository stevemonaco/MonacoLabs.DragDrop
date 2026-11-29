using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace MonacoLabs.DragDrop;

internal static class CollectionRemoval
{
    private static readonly ConcurrentDictionary<Type, bool> AcceptsNullByType = new();

    /// <summary>
    /// Whether items can be inserted into and removed from <paramref name="collection"/>.
    /// </summary>
    public static bool CanChange(IList collection) => !collection.IsReadOnly && !collection.IsFixedSize;

    /// <summary>
    /// Whether an item of <paramref name="collection"/> can be replaced, which keeps its size: true for fixed-size lists such as arrays too.
    /// </summary>
    public static bool CanReplaceIn(IList collection) => !collection.IsReadOnly;

    /// <summary>
    /// Whether a moved original can leave <paramref name="collection"/>: removed from a changeable one, or its slot set to null in a fixed-size,
    /// writable one whose items can be null.
    /// </summary>
    public static bool CanRemoveFrom(IList collection) => CanChange(collection) || (CanReplaceIn(collection) && AcceptsNull(collection));

    /// <summary>
    /// The distinct collections of <paramref name="originals"/> that moved originals can't leave, which removal skips.
    /// </summary>
    public static IEnumerable<IList> UnchangeableCollections(IReadOnlyList<CollectionDragItem> originals) =>
        originals
            .Select(x => x.Collection)
            .OfType<IList>()
            .Where(x => !CanRemoveFrom(x))
            .Distinct(ReferenceEqualityComparer.Instance)
            .Cast<IList>();

    private static void Empty(IList collection, IReadOnlyList<int> indexes)
    {
        foreach (var index in indexes)
            collection[index] = null;
    }

    // A list of a non-nullable value type, such as an int[], has no empty slot
    private static bool AcceptsNull(IList collection) => AcceptsNullByType.GetOrAdd(collection.GetType(), AcceptsNullItems);

    [UnconditionalSuppressMessage("Trimming", "IL2070",
        Justification = "Arrays need no interface lookup. A list whose IList<T> was trimmed reads as non-generic, which accepts null like an ArrayList.")]
    private static bool AcceptsNullItems(Type type) =>
        (type.IsArray ? type.GetElementType() : ListItemType(type)) is not { IsValueType: true } element
        || Nullable.GetUnderlyingType(element) is not null;

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "See AcceptsNullItems.")]
    private static Type? ListItemType(Type type) =>
        type.GetInterfaces().FirstOrDefault(x => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IList<>))?.GetGenericArguments()[0];

    /// <summary>
    /// Removes moved originals from their collections. Each is removed at its recorded index, shifted past the insertion when the drop inserted
    /// into the same collection at or before it, if that index still holds an equal item; otherwise the first equal item outside the inserted range.
    /// <paramref name="target"/>, <paramref name="targetIndex"/> and <paramref name="insertedCount"/> describe the insertion, when known; when
    /// <paramref name="replaced"/>, the payloads replaced that range instead, so nothing shifts. <paramref name="remove"/> gets each collection's
    /// picked indexes, ascending; by default <see cref="RemoveOrEmpty"/>.
    /// </summary>
    public static void RemoveAfterDrop(IReadOnlyList<CollectionDragItem> originals, IList? target, int? targetIndex, int insertedCount,
        Action<IList, IReadOnlyList<int>>? remove = null, bool replaced = false)
    {
        foreach (var (source, group) in GroupByCollection(originals))
        {
            if (!ReferenceEquals(source, target) || insertedCount <= 0)
            {
                Remove(source, group, index => index, _ => false, remove ?? RemoveOrEmpty);
                continue;
            }

            var start = targetIndex ?? source.Count - insertedCount;
            var shift = replaced ? 0 : insertedCount;
            Remove(source, group,
                index => index >= start ? index + shift : index,
                index => index >= start && index < start + insertedCount,
                remove ?? RemoveOrEmpty);
        }
    }

    /// <summary>
    /// Removes originals dropped outside any target: at the recorded index if it still holds an equal item, otherwise the first equal item.
    /// </summary>
    public static void RemoveDroppedOutside(IReadOnlyList<CollectionDragItem> originals, Action<IList, IReadOnlyList<int>>? remove = null)
    {
        foreach (var (source, group) in GroupByCollection(originals))
            Remove(source, group, index => index, _ => false, remove ?? RemoveOrEmpty);
    }

    /// <summary>
    /// Empties the slots at <paramref name="indexes"/> of a fixed-size <paramref name="collection"/>, and otherwise removes them with
    /// <see cref="RemoveFromHighest"/>.
    /// </summary>
    public static void RemoveOrEmpty(IList collection, IReadOnlyList<int> indexes)
    {
        if (collection.IsFixedSize)
            Empty(collection, indexes);
        else
            RemoveFromHighest(collection, indexes);
    }

    /// <summary>
    /// Removes ascending <paramref name="indexes"/> from <paramref name="collection"/> with <see cref="IList.RemoveAt"/>, from the highest down,
    /// so earlier removals don't shift later ones.
    /// </summary>
    public static void RemoveFromHighest(IList collection, IReadOnlyList<int> indexes)
    {
        for (var i = indexes.Count - 1; i >= 0; i--)
            collection.RemoveAt(indexes[i]);
    }

    private static IEnumerable<(IList Source, IEnumerable<CollectionDragItem> Originals)> GroupByCollection(IReadOnlyList<CollectionDragItem> originals) =>
        originals
            .Where(x => x.Collection is not null && CanRemoveFrom(x.Collection))
            .GroupBy(x => (object)x.Collection!, ReferenceEqualityComparer.Instance)
            .Select(g => ((IList)g.Key, (IEnumerable<CollectionDragItem>)g));

    // Picks every index before removing any. Exact recorded indexes are claimed first; the other originals then take the first
    // unclaimed equal items, found in one pass
    private static void Remove(IList source, IEnumerable<CollectionDragItem> originals, Func<int, int> shift, Func<int, bool> isInserted,
        Action<IList, IReadOnlyList<int>> remove)
    {
        var claimed = new HashSet<int>();
        var unresolved = new Dictionary<object, int>();
        var pending = 0;
        foreach (var original in originals)
        {
            if (original.Index is int index && index >= 0 && shift(index) is var shifted && shifted < source.Count
                && !claimed.Contains(shifted) && Equals(source[shifted], original.Item))
            {
                claimed.Add(shifted);
                continue;
            }

            unresolved[original.Item] = unresolved.GetValueOrDefault(original.Item) + 1;
            pending++;
        }

        for (var i = 0; i < source.Count && pending > 0; i++)
        {
            if (isInserted(i) || claimed.Contains(i) || source[i] is not { } item || unresolved.GetValueOrDefault(item) == 0)
                continue;

            unresolved[item]--;
            claimed.Add(i);
            pending--;
        }

        if (claimed.Count > 0)
            remove(source, [.. claimed.Order()]);
    }
}
