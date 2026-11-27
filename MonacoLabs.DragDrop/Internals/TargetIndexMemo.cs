using System.Collections;
using System.Collections.Specialized;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Remembers where each display index maps in a target collection during one hover, until the collection or the shown items change.
/// </summary>
internal sealed class TargetIndexMemo
{
    private readonly Dictionary<int, int?> _indexes = [];
    private IList? _collection;
    private IReadOnlyList<object?>? _view;
    private int _collectionCount;
    private int _viewCount;

    public int? Resolve(IList collection, IReadOnlyList<object?> view, int displayIndex, Func<IList, int, int?> map)
    {
        // A count change is the only signal left from a collection or view that doesn't notify
        if (!ReferenceEquals(collection, _collection) || !ReferenceEquals(view, _view) || collection.Count != _collectionCount || view.Count != _viewCount)
            Follow(collection, view);

        if (!_indexes.TryGetValue(displayIndex, out var index))
            _indexes[displayIndex] = index = map(collection, displayIndex);

        return index;
    }

    public void Clear()
    {
        if (_collection is INotifyCollectionChanged collection)
            collection.CollectionChanged -= OnChanged;
        if (_view is INotifyCollectionChanged view)
            view.CollectionChanged -= OnChanged;

        _indexes.Clear();
        _collection = null;
        _view = null;
    }

    private void Follow(IList collection, IReadOnlyList<object?> view)
    {
        Clear();
        _collection = collection;
        _view = view;
        _collectionCount = collection.Count;
        _viewCount = view.Count;

        if (collection is INotifyCollectionChanged notifyingCollection)
            notifyingCollection.CollectionChanged += OnChanged;
        if (view is INotifyCollectionChanged notifyingView)
            notifyingView.CollectionChanged += OnChanged;
    }

    private void OnChanged(object? sender, NotifyCollectionChangedEventArgs e) => _indexes.Clear();
}
