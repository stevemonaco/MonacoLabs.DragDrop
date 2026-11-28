using Avalonia.Controls;
using System.Collections;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Where a drop into a list or tree landed: the collection, the index of the first payload and how many were inserted.
/// </summary>
public class CollectionDropInfo : DropInfo
{
    /// <summary>
    /// Collection that the payload has been dropped into
    /// </summary>
    public IList? TargetCollection { get; init; }

    /// <summary>
    /// UI container in the collection control associated with the drop
    /// ie. ListBoxItem, TreeViewItem, or topmost for ItemsControl
    /// </summary>
    public Control? TargetContainer { get; init; }

    /// <summary>
    /// Index in <see cref="TargetCollection"/> of the first dropped payload, or of the item the drop went onto, or null when unknown.
    /// </summary>
    public int? TargetIndex { get; init; }

    /// <summary>
    /// Number of payloads dropped at <see cref="TargetIndex"/>, consecutively; zero for a drop onto the item there that inserted nothing.
    /// </summary>
    public int TargetCount { get; init; } = 1;

    /// <summary>
    /// Data item that owns <see cref="TargetCollection"/>, such as the parent tree node. Null for a flat list or a tree's root.
    /// </summary>
    public object? TargetParent { get; init; }

    /// <summary>
    /// True when the drop reordered the dragged items within the collection they came from, so the drag source has nothing to remove.
    /// </summary>
    public bool MovedWithinCollection { get; init; }

    /// <summary>
    /// True when the payload replaced the item at <see cref="TargetIndex"/> rather than being inserted there; the item is in <see cref="DropInfo.ReplacedPayload"/>.
    /// </summary>
    public bool IsReplace { get; init; }
}
