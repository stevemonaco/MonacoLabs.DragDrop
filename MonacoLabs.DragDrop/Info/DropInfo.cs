using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Where an accepted in-process drop landed, passed to the drag source's <see cref="Abstractions.IDragOperation.DropCompleted"/>.
/// </summary>
public class DropInfo
{
    /// <summary>
    /// Pointer location relative to the drop target's attached control.
    /// </summary>
    public Point HoverLocation { get; init; }

    /// <summary>
    /// The hovered item container on collection and tree targets, otherwise the drop target's attached control, which also stands in for a container the drop recycled by replacing its item.
    /// </summary>
    public required Control HoveredControl { get; init; }

    /// <summary>
    /// The Drop event the drop target handled.
    /// </summary>
    public required DragEventArgs DragEventArgs { get; init; }

    /// <summary>
    /// Value the drop target held before the payload replaced it (<see cref="IsReplace"/>).
    /// </summary>
    public object? ReplacedPayload { get; init; }

    /// <summary>
    /// True when the payload took the place of the target's value rather than being added beside it: a single-value target, a slot that
    /// transferred, or a collection replace. The value is in <see cref="ReplacedPayload"/>, null when the place was empty.
    /// </summary>
    public bool IsReplace { get; init; }
}
