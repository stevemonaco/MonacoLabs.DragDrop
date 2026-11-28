namespace MonacoLabs.DragDrop;

/// <summary>
/// Where a flat collection drop target splits a hovered item into zones that insert beside it or drop onto it.
/// </summary>
public enum DropMode
{
    /// <summary>
    /// The first half of an item along the flow inserts before it, the second half after it.
    /// </summary>
    Insert,

    /// <summary>
    /// The first quarter of an item along the flow inserts before it, the last quarter after it, and the middle drops onto it.
    /// </summary>
    InsertOrOnto,

    /// <summary>
    /// The whole item drops onto it. The gaps between items and the area past them still insert.
    /// </summary>
    Onto
}
