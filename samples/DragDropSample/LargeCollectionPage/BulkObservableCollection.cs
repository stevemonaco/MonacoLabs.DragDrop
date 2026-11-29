using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace DragDropSample.ViewModels;

/// <summary>
/// An <see cref="ObservableCollection{T}"/> that can replace its contents, or remove many items, with one Reset notification instead of one per item.
/// </summary>
public sealed class BulkObservableCollection<T> : ObservableCollection<T>
{
    public void ResetTo(IEnumerable<T> items)
    {
        CheckReentrancy();
        var list = (List<T>)Items;
        list.Clear();
        list.AddRange(items);
        RaiseReset();
    }

    /// <summary>
    /// Removes the items at <paramref name="indexes"/>, which must be distinct and ascending, in one pass over the items after the first.
    /// </summary>
    public void RemoveAt(IReadOnlyList<int> indexes)
    {
        if (indexes.Count == 0)
            return;

        CheckReentrancy();
        var list = (List<T>)Items;
        var write = indexes[0];
        var next = 0;
        for (var read = indexes[0]; read < list.Count; read++)
        {
            if (next < indexes.Count && indexes[next] == read)
                next++;
            else
                list[write++] = list[read];
        }

        list.RemoveRange(write, list.Count - write);
        RaiseReset();
    }

    private void RaiseReset()
    {
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
