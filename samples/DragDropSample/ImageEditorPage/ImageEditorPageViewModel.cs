using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonacoLabs.DragDrop;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace DragDropSample.ViewModels;

public partial class ImageEditorPageViewModel : PageViewModel
{
    public const double GridSize = 8;

    private static readonly string[] ImageExtensions = [".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp"];

    public Picture Picture { get; } = new(640, 400);

    public LayerViewModel Layer { get; } = new();

    public IReadOnlyList<SampleImage> SampleImages { get; } = ViewModels.SampleImages.Create();

    [ObservableProperty]
    public partial string Status { get; set; } = "Drag a sample onto the canvas, copy one (or your own image) and paste it with Ctrl+V, or drop an image file from another app";

    public ImageEditorPageViewModel()
    {
        Title = "Image editor";
        Description = "A dropped or pasted image floats above the picture until it's applied. Drag a sample in, or drag the floating image to line it up: the preview snaps to an 8 px grid, stays inside the canvas, and shows where the image will land.";
    }

    public Point PictureCenter => new(Picture.Width / 2, Picture.Height / 2);

    public static bool IsImage(IStorageItem item) =>
        item is IStorageFile && ImageExtensions.Contains(Path.GetExtension(item.Name), StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Snaps a top-left for an image of <paramref name="size"/> to the grid and keeps the image inside the picture.
    /// </summary>
    public Point Place(Point topLeft, Size size) =>
        new(Snap(topLeft.X, Picture.Width - size.Width), Snap(topLeft.Y, Picture.Height - size.Height));

    public Point PlaceLayer(Point topLeft) => Place(topLeft, new Size(Layer.Width, Layer.Height));

    /// <summary>
    /// Where <paramref name="bitmap"/>, as a new layer centered on <paramref name="center"/>, would land.
    /// </summary>
    public Point PlaceCentered(Bitmap bitmap, Point center)
    {
        var size = bitmap.Size * ScaleFor(bitmap);
        return Place(new Point(center.X - size.Width / 2, center.Y - size.Height / 2), size);
    }

    // Large images are scaled down to fit 60% of the picture
    private double ScaleFor(Bitmap bitmap) =>
        Math.Min(1, Math.Min(Picture.Width * 0.6 / bitmap.Size.Width, Picture.Height * 0.6 / bitmap.Size.Height));

    private static double Snap(double value, double max) => Math.Clamp(Math.Round(value / GridSize) * GridSize, 0, Math.Max(0, max));

    /// <summary>
    /// Shows <paramref name="bitmap"/> as the floating layer centered on <paramref name="center"/>, scaled down to fit when it is large, in place
    /// of a layer not yet applied.
    /// </summary>
    public void AddLayer(Bitmap bitmap, Point center)
    {
        // The replaced bitmap isn't disposed: it can be a sample image's own bitmap, dragged in or pasted in-process
        Layer.Show(bitmap, ScaleFor(bitmap));
        Layer.MoveTo(PlaceCentered(bitmap, center));
        Status = "Drag the image to line it up, then apply it";
        ApplyCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanApply))]
    private void Apply()
    {
        Picture.Apply(Layer.Bitmap!, Layer.Bounds);
        Layer.Clear();
        Status = "Applied. Drag, paste or drop another image";
        ApplyCommand.NotifyCanExecuteChanged();
    }

    private bool CanApply() => Layer.HasImage;

    // The canvas transfers nothing itself: a layer moves to where the preview showed it, and a sample or an image file becomes the layer there
    [RelayCommand(CanExecute = nameof(CanDrop))]
    private void Drop(DropEventArgs args)
    {
        if (args.Items is [LayerViewModel layer])
            layer.MoveTo(PlaceLayer(new Point(args.Position.X - args.GrabOffset.X, args.Position.Y - args.GrabOffset.Y)));
        else if (args.Items is [SampleImage sample])
            AddLayer(sample.Bitmap, args.Position);
        else if (args.IsPlatformDrop && FirstImage(args.Items) is { } file)
            _ = LoadAsync(file, args.Position);
    }

    private static bool CanDrop(DropEventArgs? args) =>
        args is { Items: [LayerViewModel] or [SampleImage] } || (args is { IsPlatformDrop: true } && FirstImage(args.Items) is not null);

    private static IStorageFile? FirstImage(IReadOnlyList<object> items) => items.OfType<IStorageFile>().FirstOrDefault(IsImage);

    private async Task LoadAsync(IStorageFile file, Point center)
    {
        try
        {
            // Browser file streams only read asynchronously, and Bitmap reads synchronously
            await using var stream = await file.OpenReadAsync();
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory);
            memory.Position = 0;
            AddLayer(new Bitmap(memory), center);
        }
        catch (Exception ex)
        {
            Status = $"Couldn't open {file.Name}: {ex.Message}";
        }
    }
}
