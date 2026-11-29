using Avalonia;
using Avalonia.Data;

namespace MonacoLabs.DragDrop;

public partial class SlotDropOperation
{
    public static readonly StyledProperty<DropRegionAdorner?> SlotDropAdornerProperty =
        AvaloniaProperty.Register<SlotDropOperation, DropRegionAdorner?>(nameof(SlotDropAdorner), defaultBindingMode: BindingMode.OneTime);

    /// <summary>
    /// Adorner that outlines the slot under the pointer. A <see cref="DropRegionAdorner"/> is created when the operation attaches without one.
    /// </summary>
    public DropRegionAdorner? SlotDropAdorner
    {
        get => GetValue(SlotDropAdornerProperty);
        set => SetValue(SlotDropAdornerProperty, value);
    }
}
