using Avalonia;
using Avalonia.Browser;
using System.Threading.Tasks;

namespace DragDropSample.Browser;

internal sealed class Program
{
    private static Task Main(string[] args) => BuildAvaloniaApp()
        .WithInterFont()
        .LogToTrace()
        .StartBrowserAppAsync("out");

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>();
}
