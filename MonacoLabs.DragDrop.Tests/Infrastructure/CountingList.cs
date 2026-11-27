using System.Collections;
using System.Collections.ObjectModel;

namespace MonacoLabs.DragDrop.Tests;

/// <summary>
/// A list that counts reads by index through <see cref="IList"/> and <see cref="IReadOnlyList{T}"/>, to test how much of a list an algorithm reads.
/// </summary>
public sealed class CountingList(IEnumerable<object?> items) : Collection<object?>(items.ToList()), IReadOnlyList<object?>, IList
{
    public int Reads { get; private set; }

    public IEnumerable<object?> All => Items;

    object? IReadOnlyList<object?>.this[int index] => Read(index);

    object? IList.this[int index]
    {
        get => Read(index);
        set => this[index] = value;
    }

    private object? Read(int index)
    {
        Reads++;
        return this[index];
    }
}
