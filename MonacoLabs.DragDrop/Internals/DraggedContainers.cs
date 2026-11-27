using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;

namespace MonacoLabs.DragDrop;

/// <summary>
/// A dragged item, by the items control showing it and its index there.
/// </summary>
internal readonly record struct DraggedSlot(ItemsControl Owner, int Index);

/// <summary>
/// Keeps <c>:dragging</c> on whichever containers show the dragged items while a drag runs: containers realized or recycled into showing one
/// gain it, and containers cleared to show another item lose it.
/// </summary>
internal sealed class DraggedContainers : IDisposable
{
    private readonly Dictionary<ItemsControl, HashSet<int>> _unrealized = [];
    private readonly Dictionary<Control, (Control Visual, int Index)> _marked = [];
    private readonly Func<Control, Control> _visualOf;

    /// <param name="slots">The dragged items.</param>
    /// <param name="visualOf">The part of a container that gets <c>:dragging</c>.</param>
    public DraggedContainers(IEnumerable<DraggedSlot> slots, Func<Control, Control> visualOf)
    {
        _visualOf = visualOf;
        foreach (var (owner, index) in slots)
        {
            if (!_unrealized.TryGetValue(owner, out var indexes))
            {
                _unrealized[owner] = indexes = [];
                owner.ContainerPrepared += OnContainerPrepared;
                owner.ContainerIndexChanged += OnContainerIndexChanged;
                owner.ContainerClearing += OnContainerClearing;
            }

            indexes.Add(index);
        }

        foreach (var (owner, indexes) in _unrealized)
        {
            foreach (var index in indexes.ToList())
            {
                if (owner.ContainerFromIndex(index) is { } container)
                    Mark(owner, container, index);
            }
        }
    }

    private void OnContainerPrepared(object? sender, ContainerPreparedEventArgs e)
    {
        var owner = (ItemsControl)sender!;
        Unmark(owner, e.Container);
        if (_unrealized[owner].Contains(e.Index))
            Mark(owner, e.Container, e.Index);
    }

    // Only a collection change moves a container to another index, and it keeps showing the same item
    private void OnContainerIndexChanged(object? sender, ContainerIndexChangedEventArgs e)
    {
        if (_marked.TryGetValue(e.Container, out var mark))
            _marked[e.Container] = mark with { Index = e.NewIndex };
    }

    private void OnContainerClearing(object? sender, ContainerClearingEventArgs e) => Unmark((ItemsControl)sender!, e.Container);

    private void Mark(ItemsControl owner, Control container, int index)
    {
        _unrealized[owner].Remove(index);
        var visual = _visualOf(container);
        SetDragging(visual, true);
        _marked[container] = (visual, index);

        // A new container is prepared before its template is applied, so a part of it can only be found afterwards
        if (container is TemplatedControl templated && !container.GetVisualChildren().Any())
            templated.TemplateApplied += OnTemplateApplied;
    }

    private void Unmark(ItemsControl owner, Control container)
    {
        if (!_marked.Remove(container, out var mark))
            return;

        SetDragging(mark.Visual, false);
        _unrealized[owner].Add(mark.Index);
        if (container is TemplatedControl templated)
            templated.TemplateApplied -= OnTemplateApplied;
    }

    private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e)
    {
        var container = (TemplatedControl)sender!;
        container.TemplateApplied -= OnTemplateApplied;
        if (!_marked.TryGetValue(container, out var mark))
            return;

        SetDragging(mark.Visual, false);
        var visual = _visualOf(container);
        SetDragging(visual, true);
        _marked[container] = mark with { Visual = visual };
    }

    private static void SetDragging(Control control, bool value) => ((IPseudoClasses)control.Classes).Set(":dragging", value);

    public void Dispose()
    {
        foreach (var owner in _unrealized.Keys)
        {
            owner.ContainerPrepared -= OnContainerPrepared;
            owner.ContainerIndexChanged -= OnContainerIndexChanged;
            owner.ContainerClearing -= OnContainerClearing;
        }

        foreach (var (container, mark) in _marked)
        {
            SetDragging(mark.Visual, false);
            if (container is TemplatedControl templated)
                templated.TemplateApplied -= OnTemplateApplied;
        }

        _marked.Clear();
    }
}
