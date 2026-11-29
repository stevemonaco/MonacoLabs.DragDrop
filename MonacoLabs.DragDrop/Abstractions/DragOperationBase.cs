using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Logging;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using System.Runtime.CompilerServices;
using AvaDragDrop = Avalonia.Input.DragDrop;

namespace MonacoLabs.DragDrop.Abstractions;

/// <summary>
/// Makes its attached control a drag source: it tracks a left press, starts a drag once the pointer moves past <see cref="DragThreshold"/>,
/// and carries the payloads from <see cref="ResolvePayloads"/>. Subclasses remove what they moved in <see cref="DropCompleted"/>.
/// </summary>
public abstract partial class DragOperationBase : AvaloniaObject, IDragOperation
{
    internal const string LogArea = "DragDrop";

    private RoutingStrategies _routing = RoutingStrategies.Bubble;
    private bool _handledEventsToo;
    private Control? _trackedControl;
    private Point? _dragOrigin;
    private PointerPressedEventArgs? _pressedEventArgs; // DoDragDropAsync requires the press event, not the move event that crossed the threshold
    private (DragDropEffects Effect, bool DroppedOutside) _dragResult;

    /// <summary>
    /// Channels the drag advertises. A drop target accepts the drag only when it shares one of them. While the drag runs, the source's window
    /// has <c>:drag-</c> plus each id, with every character other than a letter, digit, <c>-</c> or <c>_</c> as <c>-</c>
    /// (<c>app:message</c> gives <c>:drag-app-message</c>).
    /// </summary>
    public IList<string> InteractionIds { get; set; } = [DragDropIds.DefaultOperation];

    /// <summary>
    /// Routing strategy of the pointer handlers. Can only be set while the operation is detached.
    /// </summary>
    public RoutingStrategies Routing
    {
        get => _routing;
        set
        {
            ThrowIfAttached();
            _routing = value;
        }
    }

    /// <summary>
    /// Whether the pointer handlers also receive events that are already handled. Can only be set while the operation is detached.
    /// </summary>
    public bool HandledEventsToo
    {
        get => _handledEventsToo;
        set
        {
            ThrowIfAttached();
            _handledEventsToo = value;
        }
    }

    private void ThrowIfAttached([CallerMemberName] string property = "") =>
        ThrowIf.InvalidOperation(AttachedControl is not null, $"{property} can only be set while {GetType().Name} is detached");

    /// <inheritdoc/>
    public void Attach(Control control)
    {
        ThrowIf.InvalidOperation(AttachedControl is not null, $"{GetType().Name} is already attached to {AttachedControl}; an operation can attach to only one control");

        AttachedControl = control;
        SubscribeDragEvents(control);
    }

    /// <inheritdoc/>
    public void Detach(Control control)
    {
        if (AttachedControl is null)
            return;

        UnsubscribeDragEvents(control);
        AttachedControl = null;
    }

    /// <summary>
    /// Adds the pointer handlers to <paramref name="control"/> with <see cref="Routing"/> and <see cref="HandledEventsToo"/>.
    /// </summary>
    protected virtual void SubscribeDragEvents(Control control)
    {
        control.AddHandler(InputElement.PointerPressedEvent, HandlePointerPressed, Routing, HandledEventsToo);
        control.AddHandler(InputElement.PointerMovedEvent, HandlePointerMoved, Routing, HandledEventsToo);
        control.AddHandler(InputElement.PointerReleasedEvent, HandlePointerReleased, Routing, HandledEventsToo);
        // Direct, but raised on every element the capture leaves, so this fires when capture leaves the attached control's subtree
        control.AddHandler(InputElement.PointerCaptureLostEvent, HandlePointerCaptureLost, RoutingStrategies.Direct);
    }

    /// <summary>
    /// Removes the handlers <see cref="SubscribeDragEvents"/> added.
    /// </summary>
    protected virtual void UnsubscribeDragEvents(Control control)
    {
        control.RemoveHandler(InputElement.PointerPressedEvent, HandlePointerPressed);
        control.RemoveHandler(InputElement.PointerMovedEvent, HandlePointerMoved);
        control.RemoveHandler(InputElement.PointerReleasedEvent, HandlePointerReleased);
        control.RemoveHandler(InputElement.PointerCaptureLostEvent, HandlePointerCaptureLost);
    }

    private void HandlePointerPressed(object? sender, PointerPressedEventArgs e) => OnPointerPressed(e);

    private void HandlePointerReleased(object? sender, PointerReleasedEventArgs e) => OnPointerReleased(e);

    private void HandlePointerCaptureLost(object? sender, PointerCaptureLostEventArgs e) => OnPointerCaptureLost(e);

    // An exception escaping this async void would terminate the app, and on Win32 the platform has already reduced it to E_FAIL
    private async void HandlePointerMoved(object? sender, PointerEventArgs e)
    {
        try
        {
            await OnPointerMoved(e);
        }
        catch (Exception ex)
        {
            ReportFailure(ex);
        }
    }

    private void ReportFailure(Exception ex)
    {
        StopTrackingPress();
        Logger.TryGet(LogEventLevel.Error, LogArea)?.Log(this, "Drag failed: {Exception}", ex);
        DragFailed?.Invoke(this, new DragFailedEventArgs(ex));
    }

    /// <summary>
    /// Occurs when a drag fails with an exception, after it is logged. The exception does not reach the application otherwise.
    /// </summary>
    public event EventHandler<DragFailedEventArgs>? DragFailed;

    /// <summary>
    /// Occurs when a drag starts, after its payloads resolve and before the platform drag begins.
    /// </summary>
    public event EventHandler<DragStartedEventArgs>? DragStarted;

    /// <summary>
    /// Occurs when a drag that raised <see cref="DragStarted"/> ends, whatever the outcome; after <see cref="DragFailed"/> when it failed.
    /// </summary>
    public event EventHandler<DragEndedEventArgs>? DragEnded;
    /// <summary>
    /// Called when a pointer is pressed on the attached control. Tracks the press as a possible drag unless it is filtered out.
    /// </summary>
    protected virtual void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (!CanDrag)
            return;

        if (e.Source is not Control control || IsInsideIgnoredControl(control))
            return;

        var point = e.GetCurrentPoint(AttachedControl);
        if (!point.Properties.IsLeftButtonPressed)
            return;

        if (RequiresDragHandle && !IsInsideDragHandle(control))
            return;

        _trackedControl = control;
        _dragOrigin = point.Position;
        _pressedEventArgs = e;

        // Selecting items ignore handled presses, so an unselected item must receive this one to become selected
        if (FindSelectable(control) is not { IsSelected: false })
            e.Handled = true;
    }

    /// <summary>
    /// Whether a press on <paramref name="element"/>, or inside it, is left to the element by default instead of being tracked as a drag.
    /// True for scroll bars, buttons (including a tree item's expander), text boxes and thumbs.
    /// </summary>
    /// <remarks>Called for the pressed element and each ancestor up to the attached control that has no <see cref="DragDrop.IgnoresPressProperty"/>
    /// value. Prefer that property for per-element or styled choices; override for rules that need code.</remarks>
    protected virtual bool IsIgnoredPressSource(Visual element) => element is ScrollBar or Button or TextBox or Thumb;

    private bool IsInsideIgnoredControl(Control source)
    {
        foreach (var element in SelfAndAncestorsWithinAttachedControl(source))
        {
            if (DragDrop.GetIgnoresPress(element) is { } ignores)
                return ignores;

            if (IsIgnoredPressSource(element))
                return true;
        }

        return false;
    }

    private bool IsInsideDragHandle(Control source) =>
        SelfAndAncestorsWithinAttachedControl(source).Any(DragDrop.GetIsDragHandle);

    private ISelectable? FindSelectable(Control source) =>
        SelfAndAncestorsWithinAttachedControl(source).OfType<ISelectable>().FirstOrDefault();

    private IEnumerable<Visual> SelfAndAncestorsWithinAttachedControl(Control source)
    {
        foreach (var visual in source.GetSelfAndVisualAncestors())
        {
            yield return visual;

            if (visual == AttachedControl)
                yield break;
        }
    }

    /// <summary>
    /// Called when a pointer is released on the attached control. Stops tracking the press.
    /// </summary>
    protected virtual void OnPointerReleased(PointerReleasedEventArgs e) => StopTrackingPress();

    /// <summary>
    /// Called when the pointer capture leaves the attached control and its descendants. Stops tracking the press, whose release may never arrive.
    /// </summary>
    protected virtual void OnPointerCaptureLost(PointerCaptureLostEventArgs e) => StopTrackingPress();

    private void StopTrackingPress()
    {
        _trackedControl = null;
        _dragOrigin = null;
        _pressedEventArgs = null;
    }

    /// <summary>
    /// Called when a pointer moves over the attached control. Starts a drag once a tracked press has moved past <see cref="DragThreshold"/>,
    /// and completes when that drag ends. A move without the left button pressed stops tracking the press.
    /// </summary>
    protected virtual Task OnPointerMoved(PointerEventArgs e)
    {
        if (AttachedControl is null || _trackedControl is null || _dragOrigin is null)
            return Task.CompletedTask;

        var local = e.GetCurrentPoint(AttachedControl);
        if (!local.Properties.IsLeftButtonPressed)
        {
            StopTrackingPress();
            return Task.CompletedTask;
        }

        var delta = local.Position - _dragOrigin.Value;
        if (delta.X * delta.X + delta.Y * delta.Y < DragThreshold * DragThreshold)
            return Task.CompletedTask;

        return StartDrag(e);
    }

    /// <summary>
    /// Starts a drag for the tracked press: resolves its payloads and metadata, then runs <see cref="DoDragDrop"/>. Completes when the drag ends.
    /// </summary>
    protected virtual async Task StartDrag(PointerEventArgs e)
    {
        var pressedEventArgs = _pressedEventArgs;
        if (_dragOrigin is not { } origin || pressedEventArgs is null)
            return;

        StopTrackingPress();

        var payloads = ResolvePayloads(pressedEventArgs);
        if (payloads.Count == 0)
            return;

        var dragInfo = CreateMetadata(pressedEventArgs, origin);
        dragInfo.Payloads = payloads;

        await RunDrag(pressedEventArgs, dragInfo);
    }

    // Catches here rather than in the moved handler, so DragEnded follows DragFailed
    private async Task RunDrag(PointerPressedEventArgs pressedEventArgs, DragInfo dragInfo)
    {
        _dragResult = default;
        Exception? failure = null;
        IsDragging = true;
        try
        {
            var started = new DragStartedEventArgs(dragInfo);
            DragStarted?.Invoke(this, started);
            ConvertedCommand.TryExecute(DragStartedCommand, DragStartedCommandParameterConverter, started);
            await DoDragDrop(pressedEventArgs, dragInfo);
        }
        catch (Exception ex)
        {
            _dragResult = default;
            failure = ex;
            ReportFailure(ex);
        }
        finally
        {
            IsDragging = false;
        }

        var ended = new DragEndedEventArgs(dragInfo, _dragResult.Effect, _dragResult.DroppedOutside, failure);
        DragEnded?.Invoke(this, ended);
        ConvertedCommand.TryExecute(DragEndedCommand, DragEndedCommandParameterConverter, ended);
    }

    /// <summary>
    /// Resolves the objects to transfer, in order, for a drag started by <paramref name="pressedEventArgs"/>. An empty list starts no drag.
    /// </summary>
    protected virtual IReadOnlyList<object> ResolvePayloads(PointerPressedEventArgs pressedEventArgs) =>
        ResolveDefaultPayload() is { } payload ? [payload] : [];

    private protected object? ResolveDefaultPayload() => IsSet(PayloadProperty) ? Payload : AttachedControl?.DataContext;

    /// <summary>
    /// Resolves the control that represents the dragged item. It receives the <c>:dragging</c> pseudo-class and is snapshotted for the drag preview.
    /// </summary>
    protected virtual Control? ResolveDragVisual(PointerPressedEventArgs pressedEventArgs) => AttachedControl;

    /// <summary>
    /// Creates the preview that follows the pointer, or null for none; called only when <see cref="ShowDragPreview"/> is true, before the drag
    /// visual gets <c>:dragging</c>. By default, the content of <see cref="DragPreviewTemplate"/> when it is set, with the press at the same
    /// relative point as in <paramref name="dragVisual"/>, or else a snapshot of <paramref name="dragVisual"/>. Build other content with
    /// <see cref="DragPreviewAdorner.ForContent"/>.
    /// </summary>
    /// <param name="dragInfo">The drag's metadata and payloads.</param>
    /// <param name="dragVisual">The control from <see cref="ResolveDragVisual"/>, or null when there is none.</param>
    /// <param name="grabOffset">The press point relative to <paramref name="dragVisual"/>, or to the attached control when it is null
    /// (<see cref="DragInfo.GrabOffset"/>).</param>
    protected virtual DragPreviewAdorner? CreateDragPreview(DragInfo dragInfo, Control? dragVisual, Point grabOffset)
    {
        ThrowIf.Null(dragInfo);

        if (DragPreviewTemplate?.Build(dragInfo.Payload) is { } content)
        {
            content.DataContext = dragInfo.Payload;
            return DragPreviewAdorner.ForContent(content, DragPreviewGrabPoint ?? RelativePressPoint(dragVisual, grabOffset), dragInfo.Payloads.Count);
        }

        if (dragVisual is null)
            return null;

        return DragPreviewAdorner.Create(dragVisual, DragPreviewGrabPoint?.ToPixels(dragVisual.Bounds.Size) ?? grabOffset, dragInfo.Payloads.Count);
    }

    private static RelativePoint RelativePressPoint(Control? dragVisual, Point grabOffset)
    {
        var size = dragVisual?.Bounds.Size ?? default;
        return size.Width >= 1 && size.Height >= 1
            ? new RelativePoint(grabOffset.X / size.Width, grabOffset.Y / size.Height, RelativeUnit.Relative)
            : RelativePoint.Center;
    }

    // Keeps :dragging on the other controls that show dragged items, and the drag info in step with its collections, until disposed or a drop
    // begins. Starts after the session's snapshot, and ends before a drop outside removes anything
    private protected virtual IDisposable? BeginDragging(DragInfo dragInfo) => null;

    /// <summary>
    /// Resolves the text offered to other applications when <see cref="PlatformInteractionIds.Text"/> is in <see cref="InteractionIds"/>.
    /// By default, each payload's text (the payload itself when it is a string, otherwise its <c>ToString()</c>), joined by newlines.
    /// </summary>
    protected virtual string? ResolvePlatformText(IReadOnlyList<object> payloads) =>
        string.Join(Environment.NewLine, payloads.Select(x => x as string ?? x.ToString()));

    /// <summary>
    /// Resolves the file or folder offered to other applications when <see cref="PlatformInteractionIds.Files"/> is in <see cref="InteractionIds"/>.
    /// </summary>
    protected virtual IStorageItem? ResolvePlatformFile(object payload) => payload as IStorageItem;

    /// <summary>
    /// Runs the platform drag for <paramref name="dragInfo"/>'s payloads inside a drag session, and completes once the drag has ended.
    /// </summary>
    protected virtual async Task DoDragDrop(PointerPressedEventArgs triggerEvent, DragInfo dragInfo)
    {
        var data = CreateDataTransfer(dragInfo);
        var dragVisual = ResolveDragVisual(triggerEvent);
        dragInfo.GrabOffset = ResolveGrabOffset(triggerEvent, dragInfo, dragVisual);
        var preview = ShowDragPreview ? CreateDragPreview(dragInfo, dragVisual, dragInfo.GrabOffset) : null;
        using var session = new DragSession(TopLevel.GetTopLevel(AttachedControl), dragVisual, dragVisual ?? AttachedControl, preview, RemoveOnDropOutside,
            [.. InteractionIds.Select(DragDropIds.WindowPseudoClass).Distinct()]);
        using var availability = DropTargetRegistry.BeginDrag(data, AllowedEffects);
        DragDropEffects effect;
        using (BeginDragging(dragInfo))
            effect = await AvaDragDrop.DoDragDropAsync(triggerEvent, data, AllowedEffects);

        var droppedOutside = RemoveOnDropOutside && session.DroppedOutsideTarget;
        _dragResult = (effect, droppedOutside);
        if (droppedOutside)
            OnDroppedOutside(dragInfo);
    }

    private protected virtual Point ResolveGrabOffset(PointerPressedEventArgs triggerEvent, DragInfo dragInfo, Control? dragVisual) =>
        triggerEvent.GetPosition(dragVisual ?? AttachedControl);

    internal DataTransfer CreateDataTransfer(DragInfo dragInfo)
    {
        var data = new DataTransfer();
        for (var i = 0; i < dragInfo.Payloads.Count; i++)
            data.Add(CreateDataTransferItem(dragInfo, i));

        return data;
    }

    /// <summary>
    /// Creates the data transfer item for the payload at <paramref name="index"/> in <see cref="DragInfo.Payloads"/>. The first item also carries
    /// the platform text and <paramref name="dragInfo"/>.
    /// </summary>
    protected virtual DataTransferItem CreateDataTransferItem(DragInfo dragInfo, int index)
    {
        var payload = dragInfo.Payloads[index];
        var item = new DataTransferItem();
        foreach (var id in InteractionIds)
        {
            if (id == PlatformInteractionIds.Text)
            {
                if (index == 0 && ResolvePlatformText(dragInfo.Payloads) is { } text)
                    item.SetText(text);
            }
            else if (id == PlatformInteractionIds.Files)
            {
                if (ResolvePlatformFile(payload) is { } file)
                    item.SetFile(file);
            }
            else
            {
                item.Set(DragDropIds.PayloadFormat(id), payload);
            }
        }

        if (index == 0)
            item.Set(DragDropIds.DragMetadataFormat, dragInfo);

        return item;
    }

    /// <summary>
    /// Creates the metadata for a drag started by the press <paramref name="e"/> at <paramref name="origin"/>, relative to the attached control.
    /// </summary>
    protected virtual DragInfo CreateMetadata(PointerEventArgs e, Point origin)
    {
        return new DragInfo()
        {
            DragOperation = this,
            DragOrigin = origin,
            DragIds = InteractionIds.ToList(),
            PointerId = e.Pointer.Id
        };
    }

    /// <summary>
    /// Occurs when the Payload has been transferred
    /// Responsible for removing Payload from attached control, if necessary
    /// </summary>
    /// <param name="effect">Effect when the drop occurred</param>
    /// <param name="dragInfo">DragInfo associated with the dragdrop operation</param>
    /// <param name="dropInfo">DropInfo associated with the dragdrop operation</param>
    public virtual void DropCompleted(DragDropEffects effect, DragInfo dragInfo, DropInfo dropInfo)
    {
    }

    /// <summary>
    /// Occurs when <see cref="RemoveOnDropOutside"/> is set and the drag was dropped where no drop target lives.
    /// Responsible for removing <see cref="DragInfo.Payloads"/> from their source.
    /// </summary>
    protected virtual void OnDroppedOutside(DragInfo dragInfo)
    {
    }
}
