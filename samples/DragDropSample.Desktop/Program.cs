using Avalonia;
using Avalonia.Logging;
using DragDropSample.ViewModels;
using System;

namespace DragDropSample.Desktop;

internal sealed class Program
{
    private const string Usage = "Usage: DragDropSample.Desktop [--page <slug>] [--list-pages]";

    // Don't use Avalonia, third-party APIs or SynchronizationContext-reliant code before AppMain is called
    [STAThread]
    public static int Main(string[] args)
    {
        // A WinExe has no console of its own, so this output is seen only when the caller redirects it
        switch (args)
        {
            case []:
                break;
            case ["--list-pages"]:
                BuildAvaloniaApp().SetupWithoutStarting();
                foreach (var page in new MainWindowViewModel().Pages)
                    Console.WriteLine($"{page.Slug} {page.Title}");
                return 0;
            case ["--page", var slug]:
                App.StartPage = slug;
                break;
            default:
                Console.Error.WriteLine(Usage);
                return 2;
        }

        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
#if DEBUG
            .WithDeveloperTools()
            .LogToTrace();
#else
            .LogToTextWriter(Console.Error, LogEventLevel.Warning);
#endif
}
