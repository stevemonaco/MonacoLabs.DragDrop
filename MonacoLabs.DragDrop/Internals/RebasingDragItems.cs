using System.Collections;
using System.Collections.Specialized;

namespace MonacoLabs.DragDrop;

/// <summary>
/// The items of a collection drag, whose recorded indexes follow their collections' change notifications from <see cref="Start"/> until
/// <see cref="Stop"/>, so they are still exact when the drop reads them. A read-only <see cref="IList{T}"/>, so LINQ indexes it.
/// </summary>
internal sealed class RebasingDragItems(IEnumerable<CollectionDragItem> items) : IReadOnlyList<CollectionDragItem>, IList<CollectionDragItem>
{
    private readonly CollectionDragItem[] _items = [.. items];
    private readonly List<(INotifyCollectionChanged Collection, NotifyCollectionChangedEventHandler Handler)> _subscriptions = [];

    public CollectionDragItem this[int index] => _items[index];

    public int Count => _items.Length;

    public bool IsReadOnly => true;

    CollectionDragItem IList<CollectionDragItem>.this[int index]
    {
        get => _items[index];
        set => throw new NotSupportedException();
    }

    public int IndexOf(CollectionDragItem item) => Array.IndexOf(_items, item);

    public bool Contains(CollectionDragItem item) => IndexOf(item) >= 0;

    public void CopyTo(CollectionDragItem[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    void IList<CollectionDragItem>.Insert(int index, CollectionDragItem item) => throw new NotSupportedException();

    void IList<CollectionDragItem>.RemoveAt(int index) => throw new NotSupportedException();

    void ICollection<CollectionDragItem>.Add(CollectionDragItem item) => throw new NotSupportedException();

    void ICollection<CollectionDragItem>.Clear() => throw new NotSupportedException();

    bool ICollection<CollectionDragItem>.Remove(CollectionDragItem item) => throw new NotSupportedException();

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
