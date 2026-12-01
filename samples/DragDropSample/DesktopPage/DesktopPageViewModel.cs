using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonacoLabs.DragDrop;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace DragDropSample.ViewModels;

public partial class DesktopPageViewModel : PageViewModel
{
    public ObservableCollection<DroppedFileViewModel> Files { get; } = [];

    public ObservableCollection<string> Snippets { get; } =
    [
        "Drag me into a text editor",
        "Drop text from a browser or editor onto this list",
        "Hold Ctrl while dropping inside the list to copy",
    ];

    [ObservableProperty]
    public partial Bitmap? Image { get; set; }

    [ObservableProperty]
    public partial string? ImageName { get; set; }

    public bool IsBrowser { get; } = OperatingSystem.IsBrowser();

    public DesktopPageViewModel()
    {
        Title = "Desktop";
        Description = IsBrowser
            ? "Take files and text dropped from other applications through the platform:files and platform:text formats. "
                + "In the browser, Avalonia has no platform drag, so nothing dragged here leaves the page, and dropped text arrives empty in Avalonia 12.2."
            : "Exchange files and text with other applications through the platform:files and platform:text formats. "
                + "Drops from other applications always copy, so the source never deletes its original.";
    }

    [RelayCommand]
    private async Task AddFiles(DropEventArgs args)
    {
        if (!args.IsPlatformDrop)
            return;

        var index = args.Location?.Index ?? Files.Count;
        foreach (var item in args.Items.OfType<IStorageItem>())
        {
            var path = item.TryGetLocalPath();
            if (Files.Any(x => x.LocalPath is not null && x.LocalPath == path))
                continue;

            var properties = await item.GetBasicPropertiesAsync();
            Files.Insert(index++, new DroppedFileViewModel(item, path, properties.Size));
        }
    }

    [RelayCommand]
    private void ClearFiles() => Files.Clear();

    [RelayCommand]
    private async Task SetImage(DropEventArgs args)
    {
        if (args.Items.FirstOrDefault() is not IStorageFile file)
            return;

        // Browser file streams only read asynchronously, and Bitmap reads synchronously
        await using var stream = await file.OpenReadAsync();
        using var memory = new MemoryStream();
        await stream.CopyToAsync(memory);
        memory.Position = 0;
        var previous = Image;
        Image = new Bitmap(memory);
        ImageName = file.Name;
        previous?.Dispose();
    }

    [RelayCommand]
    private void ClearImage()
    {
        var previous = Image;
        Image = null;
        ImageName = null;
        previous?.Dispose();
    }

    [RelayCommand]
    private void AddSnippets(DropEventArgs args)
    {
        // In-process drops were already moved by the drop operation
        if (!args.IsPlatformDrop)
            return;

        // Avalonia 12.2's browser backend reads dropped text as an empty string
        var index = args.Location?.Index ?? Snippets.Count;
        foreach (var text in args.Items.OfType<string>().Select(x => x.Trim()).Where(x => x.Length > 0))
            Snippets.Insert(index++, text);
    }
}
