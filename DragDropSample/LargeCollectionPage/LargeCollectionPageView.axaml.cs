using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.Linq;

namespace DragDropSample.Views;

public partial class LargeCollectionPageView : UserControl
{
    public LargeCollectionPageView()
    {
        InitializeComponent();
    }

    private void SelectAllShown_Click(object? sender, RoutedEventArgs e) => RowsList.SelectAll();

    private void RowsList_SelectionChanged(object? sender, SelectionChangedEventArgs e) =>
        SelectedCount.Text = $"{RowsList.Selection.Count:N0} selected";

    // Spread through the whole view, so a drag start has to map rows from every part of the collection
    private void SelectRandom_Click(object? sender, RoutedEventArgs e)
    {
        var indexes = Enumerable.Range(0, RowsList.ItemCount).ToArray();
        Random.Shared.Shuffle(indexes);

        var selection = RowsList.Selection;
        selection.BeginBatchUpdate();
        try
        {
            selection.Clear();
            foreach (var index in indexes.Take((int)(RandomCount.Value ?? 0)))
                selection.Select(index);
        }
        finally
        {
            selection.EndBatchUpdate();
        }
    }
}
