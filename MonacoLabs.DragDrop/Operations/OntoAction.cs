namespace MonacoLabs.DragDrop;

/// <summary>
/// What a flat collection drop target does with a drop onto an item, in a <see cref="DropMode"/> that has onto zones.
/// </summary>
public enum OntoAction
{
    /// <summary>
    /// Transfers nothing: <c>PayloadCommand</c> acts on the item in <see cref="CollectionDropLocation.Item"/>, and the drag source completes the drop as usual.
    /// </summary>
    Command
}
