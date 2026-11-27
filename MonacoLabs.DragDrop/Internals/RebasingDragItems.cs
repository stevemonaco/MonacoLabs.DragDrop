using System.Collections;
using System.Collections.Specialized;

namespace MonacoLabs.DragDrop;

/// <summary>
/// The items of a collection drag, whose recorded indexes follow their collections' change notifications from <see cref="Start"/> until
/// <see cref="Stop"/>, so they are still exact when the drop reads them.
/// </summary>
internal sealed class RebasingDragItems(IEnumerable<CollectionDragItem> items) : IReadOnlyList<CollectionDragItem>
{
    private readonly CollectionDragItem[] _items = [.. items];
    private readonly List<(INotifyCollectionChanged Collection, NotifyCollectionChangedEventHandler Handler)> _subscriptions = [];

    public CollectionDragItem this[int index] => _items[index];

    public int Count => _items.Length;

    public void Start()
    {
        var watched = _items
            .Where(x => x.Index is not null)
            .Select(x => x.Collection)
            .OfType<INotifyCollectionChanged>()
            .Distinct(ReferenceEqualityComparer.Instance)
            .Cast<INotifyCollectionChanged>();

        foreach (var collection in watched)
        {
            NotifyCollectionChangedEventHandler handler = (_, e) => Rebase(collection, e);
            collection.CollectionChanged += handler;
            _subscriptions.Add((collection, handler));
        }
    }

    public void Stop()
    {
        foreach (var (collection, handler) in _subscriptions)
            collection.CollectionChanged -= handler;

        _subscriptions.Clear();
    }

    private void Rebase(INotifyCollectionChanged collection, NotifyCollectionChangedEventArgs e)
    {
        for (var i = 0; i < _items.Length; i++)
        {
            if (_items[i] is { Index: int index } item && ReferenceEquals(item.Collection, collection))
                _items[i] = item with { Index = CollectionIndexRebase.Rebase(index, e) };
        }
    }

    public IEnumerator<CollectionDragItem> GetEnumerator() => ((IEnumerable<CollectionDragItem>)_items).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
