using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

namespace DragDropSample.ViewModels;

/// <summary>
/// A filtered, optionally sorted view of a large source collection. Single-item inserts, removals and moves in the source are applied to the
/// view in place, so the cost of a drop stays proportional to what it changed; anything else rebuilds the view with one Reset.
/// </summary>
public sealed class IncrementalFilteredView<T> where T : class
{
    private readonly BulkObservableCollection<T> _source;
    private readonly List<bool> _shown = [];
    private Func<T, bool> _filter = _ => true;
    private IComparer<T>? _order;

    public IncrementalFilteredView(BulkObservableCollection<T> source)
    {
        _source = source;
        _source.CollectionChanged += OnSourceChanged;
        Rebuild();
    }

    public BulkObservableCollection<T> Items { get; } = [];

    /// <summary>
    /// Raised after the view followed a change in the source, with the time it took.
    /// </summary>
    public event Action<TimeSpan>? Updated;

    public TimeSpan Update(Func<T, bool> filter, IComparer<T>? order)
    {
        var start = Stopwatch.GetTimestamp();
        _filter = filter;
        _order = order;
        Rebuild();
        return Stopwatch.GetElapsedTime(start);
    }

    private void OnSourceChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        var start = Stopwatch.GetTimestamp();
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add when e.NewItems is { Count: 1 }:
                Insert(e.NewStartingIndex, (T)e.NewItems[0]!);
                break;
            case NotifyCollectionChangedAction.Remove when e.OldItems is { Count: 1 }:
                Remove(e.OldStartingIndex, (T)e.OldItems[0]!);
                break;
            case NotifyCollectionChangedAction.Move when e.OldItems is { Count: 1 }:
                Move(e.OldStartingIndex, e.NewStartingIndex);
                break;
            default:
                Rebuild();
                break;
        }

        Updated?.Invoke(Stopwatch.GetElapsedTime(start));
    }

    private void Insert(int sourceIndex, T item)
    {
        var shown = _filter(item);
        _shown.Insert(sourceIndex, shown);
        if (shown)
            Items.Insert(_order is null ? CountShownBefore(sourceIndex) : UpperBound(item), item);
    }

    private void Remove(int sourceIndex, T item)
    {
        var shown = _shown[sourceIndex];
        var viewIndex = !shown ? -1 : _order is null ? CountShownBefore(sourceIndex) : IndexInSortedView(item);
        _shown.RemoveAt(sourceIndex);
        if (viewIndex >= 0)
            Items.RemoveAt(viewIndex);
    }

    // A sorted view doesn't depend on source positions, apart from the order of equal keys, which it leaves alone
    private void Move(int oldIndex, int newIndex)
    {
        var shown = _shown[oldIndex];
        var from = shown && _order is null ? CountShownBefore(oldIndex) : -1;
        _shown.RemoveAt(oldIndex);
        _shown.Insert(newIndex, shown);
        if (from < 0)
            return;

        var to = CountShownBefore(newIndex);
        if (from != to)
            Items.Move(from, to);
    }

    private void Rebuild()
    {
        _shown.Clear();
        _shown.Capacity = Math.Max(_shown.Capacity, _source.Count);
        foreach (var item in _source)
            _shown.Add(_filter(item));

        var shown = _source.Where((_, i) => _shown[i]);
        Items.ResetTo(_order is null ? shown : shown.OrderBy(x => x, _order));
    }

    private int CountShownBefore(int sourceIndex) => CollectionsMarshal.AsSpan(_shown)[..sourceIndex].Count(true);

    // After every equal key, so an appended item lands after the equal items before it, as a stable sort would place it
    private int UpperBound(T item)
    {
        int low = 0, high = Items.Count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_order!.Compare(Items[middle], item) <= 0)
                low = middle + 1;
            else
                high = middle;
        }

        return low;
    }

    private int IndexInSortedView(T item)
    {
        int low = 0, high = Items.Count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_order!.Compare(Items[middle], item) < 0)
                low = middle + 1;
            else
                high = middle;
        }

        for (var i = low; i < Items.Count && _order!.Compare(Items[i], item) == 0; i++)
        {
            if (ReferenceEquals(Items[i], item))
                return i;
        }

        return Items.IndexOf(item);
    }
}
