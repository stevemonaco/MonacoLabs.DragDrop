using Avalonia.Controls;

namespace MonacoLabs.DragDrop.Tests;

public partial class FormatsView : UserControl
{
    public FormatsView()
    {
        InitializeComponent();
    }

    public Border SlotBorder => Slot;
}
