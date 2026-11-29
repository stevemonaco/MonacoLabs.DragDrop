using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using System.Diagnostics;
using System.Globalization;

namespace DemoRecorder;

/// <summary>
/// Drives a headless window with mouse input in real time and saves one frame per tick, with a cursor and a caption drawn on top.
/// </summary>
public sealed class Recorder(Window window, string frameDirectory, int framesPerSecond)
{
    private static readonly Geometry Arrow = Geometry.Parse("M0,0 L0,17 L4.5,13 L7.5,19.5 L10.5,18.2 L7.6,11.8 L13,11.8 Z");
    private static readonly PngBitmapEncoderOptions PngFast = new() { CompressionLevel = System.IO.Compression.CompressionLevel.Fastest };
    private static readonly IBrush CaptionBackground = new SolidColorBrush(Color.FromArgb(220, 24, 28, 36));

    private readonly TimeSpan _frameTime = TimeSpan.FromSeconds(1.0 / framesPerSecond);
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private TimeSpan _nextFrame;
    private Point _pointer = new(window.ClientSize.Width / 2, window.ClientSize.Height / 2);
    private bool _pressed;
    private RawInputModifiers _modifiers;

    public int FrameCount { get; private set; }

    /// <summary>
    /// The text shown at the bottom of every frame from now on, or null for none.
    /// </summary>
    public string? Caption { get; set; }

    public void Hold(double seconds)
    {
        var frames = Math.Max(1, (int)Math.Round(seconds * framesPerSecond));
        for (var i = 0; i < frames; i++)
            Tick();
    }

    public void MoveTo(Point target, double seconds)
    {
        var start = _pointer;
        var frames = Math.Max(1, (int)Math.Round(seconds * framesPerSecond));
        for (var i = 1; i <= frames; i++)
        {
            var t = EaseInOut((double)i / frames);
            _pointer = new Point(start.X + (target.X - start.X) * t, start.Y + (target.Y - start.Y) * t);
            window.MouseMove(_pointer, Held);
            Tick();
        }
    }

    public void Press(RawInputModifiers modifiers = RawInputModifiers.None)
    {
        _modifiers = modifiers;
        _pressed = true;
        window.MouseDown(_pointer, MouseButton.Left, modifiers);
        Tick();
    }

    public void Release()
    {
        _pressed = false;
        window.MouseUp(_pointer, MouseButton.Left, _modifiers);
        _modifiers = RawInputModifiers.None;
        Tick();
    }

    public void Click(Point target, double seconds = 0.5, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        MoveTo(target, seconds);
        Press(modifiers);
        Release();
    }

    /// <summary>
    /// Presses at <paramref name="from"/>, moves through <paramref name="stops"/> holding the button, and releases on the last stop.
    /// </summary>
    public void Drag(Point from, params (Point Point, double Seconds, double Pause)[] stops)
    {
        MoveTo(from, 0.5);
        Hold(0.15);
        Press();
        foreach (var (point, seconds, pause) in stops)
        {
            MoveTo(point, seconds);
            Hold(pause);
        }
        Release();
    }

    public Point Center(Control control, double dx = 0, double dy = 0) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2 + dx, control.Bounds.Height / 2 + dy), window)
        ?? throw new InvalidOperationException($"{control} is not in the window");

    public Point At(Control control, double x, double y) =>
        control.TranslatePoint(new Point(x, y), window) ?? throw new InvalidOperationException($"{control} is not in the window");

    public T Find<T>(Func<T, bool> match) where T : Control =>
        window.GetVisualDescendants().OfType<T>().FirstOrDefault(x => x.IsEffectivelyVisible && match(x))
        ?? throw new InvalidOperationException($"No visible {typeof(T).Name} matches");

    public TextBlock Text(string text) => Find<TextBlock>(x => x.Text == text);

    /// <summary>
    /// The outermost visible control showing <paramref name="item"/>, such as its item container.
    /// </summary>
    /// <remarks>Visual descendants come parents first, so the first match is the outermost.</remarks>
    public Control ContainerFor(object item) => Find<Control>(x => ReferenceEquals(x.DataContext, item));

    private RawInputModifiers Held => _pressed ? _modifiers | RawInputModifiers.LeftMouseButton : _modifiers;

    private static double EaseInOut(double t) => t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;

    private void Tick()
    {
        Dispatcher.UIThread.RunJobs();
        var wait = _nextFrame - _clock.Elapsed;
        if (wait > TimeSpan.Zero)
        {
            // Sleeping would starve DispatcherTimers (hover expand, auto-scroll); a running loop fires them on time
            var frame = new DispatcherFrame();
            DispatcherTimer.RunOnce(() => frame.Continue = false, wait);
            Dispatcher.UIThread.PushFrame(frame);
        }
        Dispatcher.UIThread.RunJobs();
        _nextFrame = _clock.Elapsed + _frameTime;
        SaveFrame();
    }

    private void SaveFrame()
    {
        var size = PixelSize.FromSize(window.ClientSize, 1);
        using var page = new RenderTargetBitmap(size);
        page.Render(window);

        using var frame = new RenderTargetBitmap(size);
        using (var context = frame.CreateDrawingContext())
        {
            context.DrawImage(page, new Rect(page.Size));
            DrawCaption(context, window.ClientSize);
            DrawCursor(context);
        }

        frame.Save(Path.Combine(frameDirectory, $"f{FrameCount++:00000}.png"), PngFast);
    }

    private void DrawCaption(DrawingContext context, Size size)
    {
        if (string.IsNullOrEmpty(Caption))
            return;

        var text = new FormattedText(Caption, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface("Inter", FontStyle.Normal, FontWeight.SemiBold), 17, Brushes.White);
        var box = new Rect(0, 0, text.Width + 36, text.Height + 18);
        box = box.Translate(new Vector((size.Width - box.Width) / 2, size.Height - box.Height - 18));
        context.DrawRectangle(CaptionBackground, null, box, 10, 10);
        context.DrawText(text, box.Position + new Vector(18, 9));
    }

    private void DrawCursor(DrawingContext context)
    {
        if (_pressed)
            context.DrawEllipse(new SolidColorBrush(Color.FromArgb(70, 37, 99, 235)), null, _pointer, 14, 14);

        using (context.PushTransform(Matrix.CreateTranslation(_pointer.X, _pointer.Y)))
            context.DrawGeometry(Brushes.White, new Pen(Brushes.Black, 1.3, lineJoin: PenLineJoin.Round), Arrow);
    }
}
