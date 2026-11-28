using MonacoLabs.DragDrop.Abstractions;

namespace DragDropSample.CustomDragDrop;

/// <summary>
/// A command-only target: the base transfers nothing, so a drop is valid where <c>PayloadCommand</c> can execute, and the drag side then
/// removes the originals on a Move.
/// </summary>
public class TrashDropOperation : DropOperationBase;
