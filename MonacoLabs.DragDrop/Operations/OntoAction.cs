namespace MonacoLabs.DragDrop;

/// <summary>
/// What a flat collection drop target does with a drop onto an item, in a <see cref="DropMode"/> that has onto zones.
/// </summary>
public enum OntoAction
{
    /// <summary>
    /// Transfers nothing: <c>PayloadCommand</c> acts on the item in <see cref="CollectionDropLocation.Item"/>, and the drag source completes the drop as usual.
    /// </summary>
    Command,

    /// <summary>
    /// The payload takes the item's place, reported as <see cref="CollectionDropInfo.IsReplace"/> with the item in <see cref="DropInfo.ReplacedPayload"/>.
    /// Only single-payload drags can drop onto an item.
    /// </summary>
    Replace
}
