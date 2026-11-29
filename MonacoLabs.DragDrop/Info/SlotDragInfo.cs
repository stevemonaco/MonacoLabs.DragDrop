namespace MonacoLabs.DragDrop;

/// <summary>
/// Metadata of a drag from a <see cref="SlotDragOperation"/>, with the slot it started from.
/// </summary>
public class SlotDragInfo : DragInfo
{
    /// <summary>
    /// The slot the drag started from.
    /// </summary>
    public required object Slot { get; init; }
}
