using Avalonia.Input;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Data for <see cref="Abstractions.DragOperationBase.DragEnded"/>.
/// </summary>
public class DragEndedEventArgs(DragInfo dragInfo, DragDropEffects effect, bool droppedOutsideTarget) : EventArgs
{
    /// <summary>
    /// The drag's metadata and payloads.
    /// </summary>
    public DragInfo DragInfo { get; } = dragInfo;

    /// <summary>
    /// The effect the platform drag returned: None when the drag was canceled, dropped where nothing accepted it, or failed.
    /// </summary>
    public DragDropEffects Effect { get; } = effect;

    /// <summary>
    /// The drag was dropped on a part of the source's window that isn't a drop target, with
    /// <see cref="Abstractions.DragOperationBase.RemoveOnDropOutside"/> set.
    /// </summary>
    public bool DroppedOutsideTarget { get; } = droppedOutsideTarget;
}
