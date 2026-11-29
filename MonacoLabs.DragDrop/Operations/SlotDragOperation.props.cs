using Avalonia;

namespace MonacoLabs.DragDrop;

public partial class SlotDragOperation
{
    public static readonly StyledProperty<bool> SwapOnDropProperty =
        AvaloniaProperty.Register<SlotDragOperation, bool>(nameof(SwapOnDrop));

    /// <summary>
    /// When a Move replaces a value at the drop target, the replaced value moves into the slot the drag came from instead of emptying it.
    /// The replaced value isn't validated against this source.
    /// </summary>
    public bool SwapOnDrop
    {
        get => GetValue(SwapOnDropProperty);
        set => SetValue(SwapOnDropProperty, value);
    }

    private object? _draggedSlot;
    public static readonly DirectProperty<SlotDragOperation, object?> DraggedSlotProperty =
        AvaloniaProperty.RegisterDirect<SlotDragOperation, object?>(nameof(DraggedSlot), o => o.DraggedSlot);

    /// <summary>
    /// The slot a running drag started from, so the control can draw it as dragged; null while no drag runs.
    /// </summary>
    public object? DraggedSlot
    {
        get => _draggedSlot;
        private set => SetAndRaise(DraggedSlotProperty, ref _draggedSlot, value);
    }
}
