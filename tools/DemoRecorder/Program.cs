using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using DemoRecorder;
using DragDropSample;
using DragDropSample.ViewModels;
using DragDropSample.Views;
using System.Diagnostics;

// Records Assets/samples.gif: dotnet run --project tools/DemoRecorder [-- <output.gif>]
var output = Path.GetFullPath(args.Length > 0 ? args[0] : Path.Combine(FindRepositoryRoot(), "Assets", "samples.gif"));
var frames = Path.Combine(Path.GetTempPath(), "dragdrop-demo-frames");
if (Directory.Exists(frames))
    Directory.Delete(frames, recursive: true);
Directory.CreateDirectory(frames);

const int FramesPerSecond = 15;

// The sample's worker and mail data come from Bogus; a fixed seed records the same demo every time
Bogus.Randomizer.Seed = new Random(20261129);

AppBuilder.Configure<App>()
    .UseSkia()
    .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
    .WithInterFont()
    .SetupWithoutStarting();

var vm = new MainWindowViewModel();
var window = new MainWindow { DataContext = vm, Width = 1120, Height = 780 };
window.Show();
Dispatcher.UIThread.RunJobs();

var r = new Recorder(window, frames, FramesPerSecond);

OpenPage("ListBox", "Multi-select drags, validated by each team");
var workers = vm.Pages.OfType<ListBoxPageViewModel>().Single();
var (first, second) = PickWorkers(workers);
r.Click(r.Center(r.ContainerFor(first)), 0.6);
r.Hold(0.2);
r.Click(r.Center(r.ContainerFor(second)), 0.5, RawInputModifiers.Control);
r.Hold(0.3);
r.Drag(r.Center(r.ContainerFor(first)),
    (r.Center(r.Text("Combat team"), 60, 70), 1.0, 1.2),
    (r.Center(r.Text("Mining team"), 60, 70), 0.8, 0.5));
r.Hold(0.8);

OpenPage("Drop onto", "Drop onto items: file mail into folders, swap ranks");
var mail = vm.Pages.OfType<DropOntoPageViewModel>().Single();
r.Drag(r.Center(r.ContainerFor(mail.Inbox[0])),
    (r.Center(r.Text("Sent")), 0.9, 1.0),
    (r.Center(r.Text("Personal")), 0.5, 0.5));
r.Hold(0.6);
r.Drag(r.Center(r.Text("Grape")), (r.Center(r.Text("Banana")), 0.9, 0.6));
r.Hold(0.8);

OpenPage("Layouts", "Horizontal, wrapping and grid layouts");
var photo5 = r.Center(r.Text("Photo 5"));
var photo6 = r.Center(r.Text("Photo 6"));
r.Drag(r.Center(r.Text("Frame 2"), 0, -25), (new Point((photo5.X + photo6.X) / 2, photo5.Y - 25), 1.1, 0.6));
r.Hold(0.8);

OpenPage("Tree ↔ tree", "Trees: hover a folder to expand it, drop inside");
r.Drag(r.Center(r.Text("OrdersController.cs")), (r.Center(r.Text("Exports")), 1.1, 1.3));
r.Hold(0.8);

OpenPage("Tilemap", "Slots on a control that draws its own cells");
var palette = r.Find<TileMapView>(_ => true);
var level = r.Find<TileMapView>(x => x != palette);
r.Drag(Cell(palette, 0, 5), (Cell(level, 11, 8), 1.1, 1.0), (Cell(level, 6, 7), 0.6, 0.4));
r.Hold(0.4);
r.Drag(Cell(level, 1, 1), (Cell(level, 4, 10), 0.9, 0.4));
r.Hold(0.8);

OpenPage("Image editor", "Free placement with a snapped preview");
var canvas = r.Find<Canvas>(x => MonacoLabs.DragDrop.DragDrop.GetDropOperation(x) is not null);
r.Drag(r.Center(r.Text("Balloon")), (r.At(canvas, 180, 170), 1.0, 0.3), (r.At(canvas, 330, 110), 0.8, 0.6));
r.Hold(0.4);
r.Click(r.Center(r.Text("Apply")), 0.6);
r.Hold(1.5);

Console.WriteLine($"{r.FrameCount} frames in {frames}");
Encode(frames, output, FramesPerSecond);
Console.WriteLine(output);

void OpenPage(string title, string caption)
{
    r.Caption = null;
    r.Click(r.Center(r.Text(title)), 0.5);
    r.Caption = caption;
    r.Hold(0.4);
}

Point Cell(TileMapView view, int column, int row) => r.At(view, (column + 0.5) * view.CellSize, (row + 0.5) * view.CellSize);

static (WorkerViewModel, WorkerViewModel) PickWorkers(ListBoxPageViewModel page)
{
    var calm = page.AvailableWorkers.Take(5).Where(x => x.DislikedWorkers.Count == 0).ToList();
    return calm.SelectMany(a => calm.Where(b => b != a).Select(b => (a, b)))
        .First(x => x.a.CombatProficiency is null || x.b.CombatProficiency is null);
}

static void Encode(string frames, string output, int fps)
{
    const string Filter = "scale=880:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=192:stats_mode=diff[p];" +
        "[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle";
    var ffmpeg = Process.Start(new ProcessStartInfo("ffmpeg")
    {
        ArgumentList = { "-y", "-loglevel", "error", "-framerate", fps.ToString(), "-i", Path.Combine(frames, "f%05d.png"), "-vf", Filter, "-loop", "0", output },
    }) ?? throw new InvalidOperationException("ffmpeg could not start");
    ffmpeg.WaitForExit();
    if (ffmpeg.ExitCode != 0)
        throw new InvalidOperationException($"ffmpeg exited with {ffmpeg.ExitCode}");
}

static string FindRepositoryRoot()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "MonacoLabs.DragDrop.slnx")))
            return dir.FullName;
    throw new InvalidOperationException("Run from inside the repository");
}
