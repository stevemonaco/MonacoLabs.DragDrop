using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.Linq;

namespace DragDropSample.ViewModels;

public partial class LayoutsPageViewModel : PageViewModel
{
    private static readonly string[] Apps = ["Books", "Clock", "Docs", "Email", "Files", "Games", "Health", "Inbox", "Journal", "Maps", "Notes", "Photos"];

    public ObservableCollection<TileViewModel> Frames { get; }
    public ObservableCollection<TileViewModel> Photos { get; }
    public ObservableCollection<TileViewModel> HomeScreen { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FlowDirection))]
    public partial bool IsRightToLeft { get; set; }

    public FlowDirection FlowDirection => IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    public LayoutsPageViewModel()
    {
        Title = "Layouts";
        Description = "Horizontal, wrapping and grid lists. Drop between items, including in the gaps; drag to the filmstrip's ends to scroll it. Items move between all three lists. Ctrl+click to multi-select photos.";
        Frames = new(Enumerable.Range(1, 40).Select(x => new TileViewModel($"Frame {x}", x * 9 % 360)));
        Photos = new(Enumerable.Range(1, 24).Select(x => new TileViewModel($"Photo {x}", x * 47 % 360)));
        HomeScreen = new(Apps.Select((x, i) => new TileViewModel(x, i * 30)));
    }
}
