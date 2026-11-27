namespace MonacoLabs.DragDrop;

/// <summary>
/// How a collection drop target's items are laid out, which decides where its insertion zones split an item and which way its insertion line runs.
/// </summary>
public enum ItemFlow
{
    /// <summary>
    /// Inferred from the items panel: stack panels by their orientation, wrap panels and uniform grids as lines, anything else vertical.
    /// </summary>
    Auto,

    /// <summary>
    /// One column, top to bottom.
    /// </summary>
    Vertical,

    /// <summary>
    /// One row, in the control's flow direction.
    /// </summary>
    Horizontal,

    /// <summary>
    /// Rows in the control's flow direction that wrap downward, as a horizontal <c>WrapPanel</c> or a <c>UniformGrid</c>.
    /// </summary>
    HorizontalWrap,

    /// <summary>
    /// Columns, top to bottom, that wrap across in the control's flow direction, as a vertical <c>WrapPanel</c>.
    /// </summary>
    VerticalWrap
}
