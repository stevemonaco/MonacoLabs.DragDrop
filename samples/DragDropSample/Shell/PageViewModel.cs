using CommunityToolkit.Mvvm.ComponentModel;
using System.Text.RegularExpressions;

namespace DragDropSample.ViewModels;

public partial class PageViewModel : ObservableObject
{
    [ObservableProperty]
    public partial string? Title { get; set; }

    [ObservableProperty]
    public partial string? Description { get; set; }

    /// <summary>
    /// The title in lowercase with each run of other characters as one hyphen ("Tree ↔ list" is "tree-list"), for opening a page by name.
    /// </summary>
    public string Slug => NonAlphanumerics().Replace(Title?.ToLowerInvariant() ?? "", "-").Trim('-');

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumerics();
}
