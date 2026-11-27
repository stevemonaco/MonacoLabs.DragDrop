using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using MonacoLabs.DragDrop;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;

namespace DragDropSample.ViewModels;

public partial class LargeCollectionPageViewModel : PageViewModel
{
    private static readonly string[] Adjectives =
        ["Amber", "Brave", "Calm", "Dusty", "Eager", "Frosty", "Gentle", "Hollow", "Ivory", "Jolly", "Lucky", "Misty", "Noble", "Quiet", "Rapid", "Silver"];

    private static readonly string[] Nouns =
        ["Otter", "Falcon", "Maple", "Harbor", "Comet", "Meadow", "Lantern", "Canyon", "Willow", "Badger", "Glacier", "Pepper", "Raven", "Summit", "Tulip", "Ember"];

    private static readonly IComparer<RowItemViewModel> ByScore = Comparer<RowItemViewModel>.Create((x, y) => x.Score.CompareTo(y.Score));

    private readonly IncrementalFilteredView<RowItemViewModel> _view;
    private readonly DispatcherTimer _feed;
    private readonly Random _feedRandom = new(2);
    private int _nextId;

    public BulkObservableCollection<RowItemViewModel> Rows { get; } = [];

    public BulkObservableCollection<RowItemViewModel> ShownRows => _view.Items;

    public ObservableCollection<RowItemViewModel> Picked { get; } = [];

    public DragDropTimings Timings { get; } = new();

    public IReadOnlyList<int> Sizes { get; } = [10_000, 100_000, 1_000_000];

    [ObservableProperty]
    public partial int Size { get; set; }

    [ObservableProperty]
    public partial string? SearchText { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RowOrder))]
    public partial bool SortByScore { get; set; }

    [ObservableProperty]
    public partial double LastRefresh { get; set; }

    /// <summary>
    /// Inserts a row at the top of the collection five times a second, to drag from and into a list that changes during the drag.
    /// </summary>
    [ObservableProperty]
    public partial bool LiveFeed { get; set; }

    /// <summary>
    /// Removes rows moved out of the collection in one pass with one Reset, which rebuilds the filtered view and clears its selection.
    /// </summary>
    [ObservableProperty]
    public partial bool BulkRemoval { get; set; }

    public ItemOrder RowOrder => SortByScore ? ItemOrder.Sorted : ItemOrder.Positional;

    public LargeCollectionPageViewModel()
    {
        Title = "Large Collection";
        Description = "A virtualized list over a large collection, shown through a filter and an optional sort, with the time the library spends on each "
            + "part of a drag. Select many rows (Ctrl+A) to see how drag start and drops scale with the selection.";
        _view = new IncrementalFilteredView<RowItemViewModel>(Rows);
        _view.Updated += Timings.AddViewUpdate;
        // The constructor that takes a callback also starts the timer
        _feed = new DispatcherTimer(TimeSpan.FromMilliseconds(200), DispatcherPriority.Background, Dispatcher.UIThread);
        _feed.Tick += (_, _) => Rows.Insert(0, CreateRow(_nextId++, _feedRandom));
        Size = 100_000;
    }

    partial void OnSizeChanged(int value)
    {
        var random = new Random(1);
        var start = Stopwatch.GetTimestamp();
        Picked.Clear();
        Rows.ResetTo(Enumerable.Range(0, value).Select(i => CreateRow(i, random)));
        _nextId = value;
        LastRefresh = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }

    partial void OnLiveFeedChanged(bool value)
    {
        if (value)
            _feed.Start();
        else
            _feed.Stop();
    }

    private static RowItemViewModel CreateRow(int id, Random random) =>
        new(id, $"{Adjectives[random.Next(Adjectives.Length)]} {Nouns[random.Next(Nouns.Length)]}", random.Next(1000));

    partial void OnSearchTextChanged(string? value) => UpdateView();

    partial void OnSortByScoreChanged(bool value) => UpdateView();

    private void UpdateView()
    {
        var search = SearchText?.Trim();
        LastRefresh = _view.Update(
            row => string.IsNullOrEmpty(search) || row.Name.Contains(search, StringComparison.OrdinalIgnoreCase),
            SortByScore ? ByScore : null).TotalMilliseconds;
    }
}
