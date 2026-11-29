using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace DragDropSample.ViewModels;

/// <summary>
/// A fixed number of slots, each holding an item or null, that notifies when one changes. The library replaces into it and empties its slots
/// like an array's, and unlike an array a bound list shows the change.
/// </summary>
public sealed class SlotCollection<T>(IEnumerable<T?> slots) : Collection<T?>(new List<T?>(slots)), IList, INotifyCollectionChanged
    where T : class
{
    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    bool IList.IsFixedSize => true;

    protected override void SetItem(int index, T? item)
    {
        var replaced = this[index];
        base.SetItem(index, item);
        CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, item, replaced, index));
    }

    protected override void InsertItem(int index, T? item) => throw new NotSupportedException("The slots are fixed.");

    protected override void RemoveItem(int index) => throw new NotSupportedException("The slots are fixed.");

    protected override void ClearItems() => throw new NotSupportedException("The slots are fixed.");
}
