using System.Collections;

namespace MonacoLabs.DragDrop;

internal static class DisplayIndexMap
{
    /// <summary>
    /// Maps a position in <paramref name="view"/>, a filtered or sorted view of <paramref name="collection"/>, to an index in the collection:
    /// the item shown at <paramref name="displayIndex"/>, matched by occurrence among equal items, or just after the last shown item when
    /// <paramref name="displayIndex"/> is the view's count. Null, meaning append, for an empty view, an index outside it, or an item the
    /// collection doesn't contain.
    /// </summary>
    public static int? ToCollectionIndex(IReadOnlyList<object?> view, IList collection, int displayIndex)
    {
        if (displayIndex < 0 || displayIndex > view.Count || view.Count == 0)
            return null;

        if (displayIndex == view.Count)
            return ToCollectionIndex(view, collection, displayIndex - 1) + 1;

        var item = view[displayIndex];
        var occurrence = 0;
        for (var i = 0; i < displayIndex; i++)
        {
            if (Equals(view[i], item))
                occurrence++;
        }

        for (var i = 0; i < collection.Count; i++)
        {
            if (Equals(collection[i], item) && occurrence-- == 0)
                return i;
        }

        return null;
    }

    /// <summary>
    /// Maps every one of <paramref name="displayIndexes"/> as <see cref="ToCollectionIndex"/> would, in one pass: it reads each requested item,
    /// then the view up to the last requested position, then the collection until every request is found. Equal items must hash equally.
    /// </summary>
    public static int?[] ToCollectionIndexes(IReadOnlyList<object?> view, IList collection, IReadOnlyList<int> displayIndexes)
    {
        var results = new int?[displayIndexes.Count];
        var groups = new Dictionary<object, ItemRequests>();
        var last = -1;
        for (var i = 0; i < displayIndexes.Count; i++)
        {
            var displayIndex = displayIndexes[i];
            if (displayIndex < 0 || displayIndex > view.Count || view.Count == 0)
                continue;

            var isAfterLast = displayIndex == view.Count;
            var shown = isAfterLast ? displayIndex - 1 : displayIndex;
            var key = view[shown] ?? NullKey;
            if (!groups.TryGetValue(key, out var group))
                groups[key] = group = new ItemRequests();

            group.Requests.Add(new Request(i, shown, isAfterLast));
            last = Math.Max(last, shown);
        }

        if (groups.Count == 0)
            return results;

        foreach (var group in groups.Values)
            group.Requests.Sort((x, y) => x.Shown.CompareTo(y.Shown));

        // Each request's occurrence: how many equal items the view shows before it
        for (var i = 0; i <= last; i++)
        {
            if (!groups.TryGetValue(view[i] ?? NullKey, out var group))
                continue;

            for (; group.Next < group.Requests.Count && group.Requests[group.Next].Shown == i; group.Next++)
                group.Requests[group.Next].Occurrence = group.Seen;

            group.Seen++;
        }

        var pending = 0;
        foreach (var group in groups.Values)
        {
            group.Next = group.Seen = 0;
            pending += group.Requests.Count;
        }

        for (var i = 0; i < collection.Count && pending > 0; i++)
        {
            if (!groups.TryGetValue(collection[i] ?? NullKey, out var group))
                continue;

            for (; group.Next < group.Requests.Count && group.Requests[group.Next].Occurrence == group.Seen; group.Next++, pending--)
                results[group.Requests[group.Next].Result] = group.Requests[group.Next].IsAfterLast ? i + 1 : i;

            group.Seen++;
        }

        return results;
    }

    private static readonly object NullKey = new();

    private sealed class ItemRequests
    {
        public List<Request> Requests { get; } = [];
        public int Seen { get; set; }
        public int Next { get; set; }
    }

    private sealed class Request(int result, int shown, bool isAfterLast)
    {
        public int Result { get; } = result;
        public int Shown { get; } = shown;
        public bool IsAfterLast { get; } = isAfterLast;
        public int Occurrence { get; set; }
    }
}
