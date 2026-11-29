using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using AvaDragDrop = Avalonia.Input.DragDrop;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Owns the source-side state of one drag: <c>:dragging</c> on the drag visual, <c>:dragactive</c> and a pseudo-class per interaction id on its window, the pointer-following
/// preview, and whether the drag was dropped on a part of the source's window that isn't a drop target.
/// </summary>
internal sealed class DragSession : IDisposable
{
    private readonly Control? _source;
    private readonly TopLevel? _topLevel;
    private readonly AdornerLayer? _layer;
    private readonly DragPreviewAdorner? _preview;
    private readonly bool _injectedAllowDrop;
    private readonly bool _trackDrops;
    private readonly IReadOnlyList<string> _windowPseudoClasses;

    public bool DroppedOutsideTarget { get; private set; }

    // The drag source creates the preview before this applies :dragging, so a snapshot shows the source's normal look
    public DragSession(TopLevel? topLevel, Control? source, Control? previewHost, DragPreviewAdorner? preview, bool trackDrops,
        IReadOnlyList<string> windowPseudoClasses)
    {
        _source = source;
        _topLevel = topLevel;
        _trackDrops = trackDrops;
        _windowPseudoClasses = windowPseudoClasses;

        _layer = preview is not null && topLevel is not null && previewHost is not null ? AdornerLayer.GetAdornerLayer(previewHost) : null;
        if (_layer is not null)
        {
            _preview = preview;
            _preview!.IsVisible = false;
            _layer.Children.Add(_preview);
        }
        else
        {
            preview?.Dispose();
        }

        if (_topLevel is not null && (_preview is not null || trackDrops))
        {
            // Drag events only reach elements that allow drops, so the window can't observe the pointer elsewhere without this
            if (!AvaDragDrop.GetAllowDrop(_topLevel))
            {
                AvaDragDrop.SetAllowDrop(_topLevel, true);
                _injectedAllowDrop = true;
            }

            _topLevel.AddHandler(AvaDragDrop.DragEnterEvent, TopLevel_DragOver, RoutingStrategies.Bubble, true);
            _topLevel.AddHandler(AvaDragDrop.DragOverEvent, TopLevel_DragOver, RoutingStrategies.Bubble, true);
            _topLevel.AddHandler(AvaDragDrop.DragLeaveEvent, TopLevel_DragLeave, RoutingStrategies.Bubble, true);
            _topLevel.AddHandler(AvaDragDrop.DropEvent, TopLevel_Drop, RoutingStrategies.Bubble, true);
        }

        if (source is not null)
            ((IPseudoClasses)source.Classes).Set(":dragging", true);

        if (topLevel is not null)
        {
            ((IPseudoClasses)topLevel.Classes).Set(":dragactive", true);
            foreach (var pseudoClass in windowPseudoClasses)
                ((IPseudoClasses)topLevel.Classes).Set(pseudoClass, true);
        }
    }

    private void TopLevel_DragOver(object? sender, DragEventArgs e)
    {
        var isOutsideTarget = ApplyEffectOutsideTargets(e);

        if (_preview is null)
            return;

        if (DragPlacements.TryGet(e, out var placement) && placement.Target.TranslatePoint(placement.TopLeft, _layer!) is { } placed)
            _preview.PlaceAt(placed);
        else
            _preview.MoveTo(e.GetPosition(_layer!));

        _preview.SetEffect(e.DragEffects, isOutsideTarget && _trackDrops);
        _preview.IsVisible = true;
    }

    // Moving between elements raises DragLeave then DragEnter in the same pass, so this only hides the preview when leaving the window
    private void TopLevel_DragLeave(object? sender, DragEventArgs e)
    {
        if (_preview is not null)
            _preview.IsVisible = false;
    }

    private void TopLevel_Drop(object? sender, DragEventArgs e)
    {
        DroppedOutsideTarget = ApplyEffectOutsideTargets(e) && _trackDrops;

        if (_preview is not null)
            _preview.IsVisible = false;
    }

    /// <summary>
    /// Rejects drops over areas without a drop target, or accepts them when tracking drops so the platform raises Drop there.
    /// An area has no drop target when no element below the window sets <c>AllowDrop</c> and no handler has handled the event.
    /// Returns whether the pointer is over such an area.
    /// </summary>
    private bool ApplyEffectOutsideTargets(DragEventArgs e)
    {
        // The session's window handlers are added when the drag starts, so they run after the app's own window handlers
        if (e.Handled || AllowsDropExplicitly(e.Source as Visual))
            return false;

        // Win32 raises DragLeave instead of Drop when the last DragOver returned None
        e.DragEffects = _trackDrops ? PickRemoveEffect(e.DragEffects) : DragDropEffects.None;
        return true;
    }

    private static DragDropEffects PickRemoveEffect(DragDropEffects allowed)
    {
        if (allowed.HasFlag(DragDropEffects.Move))
            return DragDropEffects.Move;

        return allowed.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy : allowed & DragDropEffects.Link;
    }

    private bool AllowsDropExplicitly(Visual? source)
    {
        for (var visual = source; visual is not null && visual != _topLevel; visual = visual.GetVisualParent())
        {
            if (visual.IsSet(AvaDragDrop.AllowDropProperty))
                return visual.GetValue(AvaDragDrop.AllowDropProperty);
        }

        return false;
    }

    public void Dispose()
    {
        if (_source is not null)
            ((IPseudoClasses)_source.Classes).Set(":dragging", false);

        if (_preview is not null)
        {
            _layer!.Children.Remove(_preview);
            _preview.Dispose();
        }

        if (_topLevel is null)
            return;

        ((IPseudoClasses)_topLevel.Classes).Set(":dragactive", false);
        foreach (var pseudoClass in _windowPseudoClasses)
            ((IPseudoClasses)_topLevel.Classes).Set(pseudoClass, false);
        _topLevel.RemoveHandler(AvaDragDrop.DragEnterEvent, TopLevel_DragOver);
        _topLevel.RemoveHandler(AvaDragDrop.DragOverEvent, TopLevel_DragOver);
        _topLevel.RemoveHandler(AvaDragDrop.DragLeaveEvent, TopLevel_DragLeave);
        _topLevel.RemoveHandler(AvaDragDrop.DropEvent, TopLevel_Drop);

        if (_injectedAllowDrop)
            _topLevel.ClearValue(AvaDragDrop.AllowDropProperty);
    }
}
