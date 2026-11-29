using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using DragDropSample.ViewModels;
using DragDropSample.Views;
using System.Linq;

namespace DragDropSample;

public partial class App : Application
{
    /// <summary>
    /// The <see cref="PageViewModel.Slug"/> of the page to open first, or null for the first page.
    /// </summary>
    public static string? StartPage { get; set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var viewModel = new MainWindowViewModel();
        if (viewModel.Pages.FirstOrDefault(x => x.Slug == StartPage) is { } page)
            viewModel.SelectedPage = page;

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow { DataContext = viewModel };
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
            singleView.MainView = new MainView { DataContext = viewModel };

        base.OnFrameworkInitializationCompleted();
    }
}
