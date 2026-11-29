using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using DragDropSample.ViewModels;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace DragDropSample.Views;

// Reading the clipboard is sample code: the library's part is placing what arrives
public partial class ImageEditorPageView : UserControl
{
    private TopLevel? _topLevel;

    public ImageEditorPageView()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel is not null)
            _topLevel.KeyDown += TopLevel_KeyDown;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (_topLevel is not null)
            _topLevel.KeyDown -= TopLevel_KeyDown;
        _topLevel = null;
    }

    private async void TopLevel_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || _topLevel?.GetPlatformSettings()?.HotkeyConfiguration.Paste.Any(gesture => gesture.Matches(e)) != true)
            return;

        e.Handled = true;
        await PasteAsync();
    }

    private async void Paste_Click(object? sender, RoutedEventArgs e) => await PasteAsync();

    private async void CopySample_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: SampleImage sample } || DataContext is not ImageEditorPageViewModel viewModel
            || TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
            return;

        try
        {
            await clipboard.SetBitmapAsync(sample.Bitmap);
            viewModel.Status = $"Copied the {sample.Name.ToLowerInvariant()}: paste it with Ctrl+V";
        }
        catch (Exception ex)
        {
            viewModel.Status = $"Couldn't copy: {ex.Message}";
        }
    }

    private async Task PasteAsync()
    {
        if (DataContext is not ImageEditorPageViewModel viewModel || TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
            return;

        try
        {
            if (await clipboard.TryGetBitmapAsync() is { } bitmap)
                viewModel.AddLayer(bitmap, viewModel.PictureCenter);
            else
                viewModel.Status = "The clipboard holds no image";
        }
        catch (Exception ex)
        {
            viewModel.Status = $"Couldn't paste: {ex.Message}";
        }
    }
}
