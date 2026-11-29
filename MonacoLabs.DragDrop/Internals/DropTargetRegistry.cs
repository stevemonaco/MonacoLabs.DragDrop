using Avalonia.Input;
using MonacoLabs.DragDrop.Abstractions;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Every attached drop operation in the app, held weakly, and the drag this library is running, so each target can mark itself
/// <c>:dropavailable</c> for it. Drag events only reach the element under the pointer, so targets elsewhere can't learn of the drag otherwise.
/// </summary>
internal static class DropTargetRegistry
{
    private static readonly List<WeakReference<DropOperationBase>> Targets = [];
    private static (IDataTransfer Data, DragDropEffects AllowedEffects)? _drag;

    public static void Register(DropOperationBase target)
    {
        Targets.RemoveAll(x => !x.TryGetTarget(out _));
        Targets.Add(new WeakReference<DropOperationBase>(target));

        if (_drag is { } drag)
            target.UpdateAvailability(drag.Data, drag.AllowedEffects);
    }

    public static void Unregister(DropOperationBase target) =>
        Targets.RemoveAll(x => !x.TryGetTarget(out var registered) || registered == target);

    public static IDisposable BeginDrag(IDataTransfer data, DragDropEffects allowedEffects)
    {
        _drag = (data, allowedEffects);
        var scope = new DragScope();
        try
        {
            UpdateAll();
        }
        catch
        {
            // A throwing IsDropTargetFor fails the drag; clearing never calls it, so this can't throw again
            scope.Dispose();
            throw;
        }

        return scope;
    }

    private static void UpdateAll()
    {
        // A snapshot, because availability checks run app overrides that could attach or detach targets
        foreach (var reference in Targets.ToArray())
        {
            if (reference.TryGetTarget(out var target))
                target.UpdateAvailability(_drag?.Data, _drag?.AllowedEffects ?? DragDropEffects.None);
        }
    }

    private sealed class DragScope : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _drag = null;
            UpdateAll();
        }
    }
}
