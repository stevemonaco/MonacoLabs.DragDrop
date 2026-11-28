namespace MonacoLabs.DragDrop;

/// <summary>
/// Data for <see cref="Abstractions.DragOperationBase.DragStarted"/>.
/// </summary>
public class DragStartedEventArgs(DragInfo dragInfo) : EventArgs
{
    /// <summary>
    /// The drag's metadata and payloads.
    /// </summary>
    public DragInfo DragInfo { get; } = dragInfo;
}
