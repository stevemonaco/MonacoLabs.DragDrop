using MonacoLabs.DragDrop.Abstractions;

namespace DragDropSample.CustomDragDrop;

/// <summary>
/// Drags the floating layer. The base removes nothing on a Move, so the layer stays put until the canvas's command moves it.
/// </summary>
public class LayerDragOperation : DragOperationBase;
