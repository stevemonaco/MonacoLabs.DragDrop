using System.Collections.Specialized;

namespace MonacoLabs.DragDrop;

internal static class CollectionIndexRebase
{
    /// <summary>
    /// The index the item at <paramref name="index"/> has after the change <paramref name="e"/>, or null when the change removed or replaced
    /// it, reset the collection, or doesn't say where it happened.
    /// </summary>
    public static int? Rebase(int index, NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add when e.NewStartingIndex >= 0:
                return index >= e.NewStartingIndex ? index + Count(e.NewItems) : index;

            case NotifyCollectionChangedAction.Remove when e.OldStartingIndex >= 0:
                var removed = Count(e.OldItems);
                return index < e.OldStartingIndex ? index : index < e.OldStartingIndex + removed ? null : index - removed;

            case NotifyCollectionChangedAction.Replace when e.OldStartingIndex >= 0:
                return index >= e.OldStartingIndex && index < e.OldStartingIndex + Count(e.OldItems) ? null : index;

            case NotifyCollectionChangedAction.Move when e.OldStartingIndex >= 0 && e.NewStartingIndex >= 0:
                var moved = Count(e.OldItems);
                if (index >= e.OldStartingIndex && index < e.OldStartingIndex + moved)
                    return e.NewStartingIndex + index - e.OldStartingIndex;

                // A move removes the items, then inserts them at the new index of the shortened list
                var afterRemoval = index < e.OldStartingIndex ? index : index - moved;
                return afterRemoval >= e.NewStartingIndex ? afterRemoval + moved : afterRemoval;

            default:
                return null;
        }
    }

    private static int Count(System.Collections.IList? items) => items?.Count ?? 1;
}
