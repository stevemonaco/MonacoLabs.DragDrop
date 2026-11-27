using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Diagnostics;

namespace DragDropSample.ViewModels;

/// <summary>
/// How long the library spent on the last drag, in milliseconds, as measured by the timed operations.
/// </summary>
public partial class DragDropTimings : ObservableObject
{
    private long _dragStart;
    private long _eventStart;
    private double _hoverTotal;
    private bool _isDropping;

    [ObservableProperty]
    public partial int DraggedCount { get; set; }

    [ObservableProperty]
    public partial double DragStart { get; set; }

    [ObservableProperty]
    public partial int HoverCount { get; set; }

    [ObservableProperty]
    public partial double HoverLast { get; set; }

    [ObservableProperty]
    public partial double HoverAverage { get; set; }

    [ObservableProperty]
    public partial double HoverMax { get; set; }

    [ObservableProperty]
    public partial double MappingLast { get; set; }

    [ObservableProperty]
    public partial double MappingMax { get; set; }

    [ObservableProperty]
    public partial double Drop { get; set; }

    [ObservableProperty]
    public partial double Transfer { get; set; }

    [ObservableProperty]
    public partial double Removal { get; set; }

    [ObservableProperty]
    public partial double ViewUpdates { get; set; }

    [ObservableProperty]
    public partial int ViewUpdateCount { get; set; }

    public void BeginDragStart(long timestamp, int draggedCount)
    {
        _dragStart = timestamp;
        _hoverTotal = 0;
        DraggedCount = draggedCount;
        DragStart = HoverCount = 0;
        HoverLast = HoverAverage = HoverMax = MappingLast = MappingMax = 0;
        Drop = Transfer = Removal = ViewUpdates = ViewUpdateCount = 0;
    }

    public void EndDragStart() => DragStart = Milliseconds(Stopwatch.GetElapsedTime(_dragStart));

    public void BeginEvent() => _eventStart = Stopwatch.GetTimestamp();

    public void EndHover()
    {
        var elapsed = Milliseconds(Stopwatch.GetElapsedTime(_eventStart));
        _hoverTotal += elapsed;
        HoverCount++;
        HoverLast = elapsed;
        HoverAverage = _hoverTotal / HoverCount;
        HoverMax = Math.Max(HoverMax, elapsed);
    }

    public void AddMapping(TimeSpan elapsed)
    {
        MappingLast = Milliseconds(elapsed);
        MappingMax = Math.Max(MappingMax, MappingLast);
    }

    public void BeginDrop()
    {
        _eventStart = Stopwatch.GetTimestamp();
        _isDropping = true;
    }

    public void EndDrop()
    {
        Drop = Milliseconds(Stopwatch.GetElapsedTime(_eventStart));
        _isDropping = false;
    }

    public void SetTransfer(TimeSpan elapsed) => Transfer = Milliseconds(elapsed);

    public void SetRemoval(TimeSpan elapsed) => Removal = Milliseconds(elapsed);

    public void AddViewUpdate(TimeSpan elapsed)
    {
        if (!_isDropping)
            return;

        ViewUpdates += Milliseconds(elapsed);
        ViewUpdateCount++;
    }

    private static double Milliseconds(TimeSpan elapsed) => elapsed.TotalMilliseconds;
}
