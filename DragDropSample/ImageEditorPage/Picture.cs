using Avalonia;
using Avalonia.Media.Imaging;
using System;
using System.Collections.Generic;

namespace DragDropSample.ViewModels;

/// <summary>
/// The image being edited: a base scene of a fixed size and the images applied onto it, in order. Raises <see cref="Changed"/> after each one.
/// </summary>
public sealed class Picture(double width, double height)
{
    private readonly List<(Bitmap Bitmap, Rect Bounds)> _applied = [];

    public double Width { get; } = width;

    public double Height { get; } = height;

    public IReadOnlyList<(Bitmap Bitmap, Rect Bounds)> Applied => _applied;

    public event EventHandler? Changed;

    public void Apply(Bitmap bitmap, Rect bounds)
    {
        _applied.Add((bitmap, bounds));
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
