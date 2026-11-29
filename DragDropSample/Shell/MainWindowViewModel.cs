using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.Linq;

namespace DragDropSample.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    public ObservableCollection<PageViewModel> Pages { get; } = new()
    {
        new SingleItemPageViewModel(),
        new SimpleCollectionPageViewModel(),
        new ListBoxPageViewModel(),
        new FilteredCollectionPageViewModel(),
        new LargeCollectionPageViewModel(),
        new LayoutsPageViewModel(),
        new DropOntoPageViewModel(),
        new TreeViewPageViewModel(),
        new TreeToTreePageViewModel(),
        new TilemapPageViewModel(),
        new ImageEditorPageViewModel(),
        new DesktopPageViewModel()
    };

    [ObservableProperty]
    public partial PageViewModel SelectedPage { get; set; }

    public MainWindowViewModel()
    {
        SelectedPage = Pages.First();
    }
}
