using Avalonia.Controls;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Contains additional drag metadata for collection controls
/// </summary>
public class CollectionDragInfo : DragInfo
{
    /// <summary>
    /// One entry per payload, in the order of <see cref="DragInfo.Payloads"/>. In a drag the library started, each index follows its collection's
    /// change notifications until the drop begins.
    /// </summary>
    public IReadOnlyList<CollectionDragItem> Items { get; init; } = [];

    /// <summary>
    /// Item container the drag started from, or null when the press wasn't on one.
    /// </summary>
    public Control? PressedContainer { get; init; }

    internal IReadOnlyList<DraggedSlot> Slots { get; init; } = [];

    // Per entry of Items, whether it was selected when the drag started
    internal IReadOnlyList<bool> Selected { get; init; } = [];

    // Index rebasing and :dragging, set while the drag runs
    internal IDisposable? Tracking { get; set; }

    // The drop's own transfer and removal account for their changes, and following each of thousands of removals costs O(dragged) apiece
    internal void EndTracking() => Tracking?.Dispose();
}
