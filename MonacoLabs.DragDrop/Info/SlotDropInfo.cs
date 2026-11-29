namespace MonacoLabs.DragDrop;

/// <summary>
/// Where an accepted drop on a <see cref="SlotDropOperation"/> landed, with the value the slot held before in
/// <see cref="DropInfo.ReplacedPayload"/>.
/// </summary>
public class SlotDropInfo : DropInfo
{
    /// <summary>
    /// The slot the drop landed in.
    /// </summary>
    public required object Slot { get; init; }
}
