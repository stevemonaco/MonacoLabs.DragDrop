using Avalonia;
using Avalonia.Input;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace MonacoLabs.DragDrop;

// Per drag event, where the target under the pointer would place the dragged object. Targets run before the session's window handler on the
// same event, so the first (innermost) offer wins, and an event no target placed leaves the preview at the pointer
internal static class DragPlacements
{
    private static readonly ConditionalWeakTable<DragEventArgs, Placement> Placements = [];

    public static void Offer(DragEventArgs e, Visual target, Point topLeft) => Placements.TryAdd(e, new Placement(target, topLeft));

    public static bool TryGet(DragEventArgs e, [MaybeNullWhen(false)] out Placement placement) => Placements.TryGetValue(e, out placement);

    public sealed record Placement(Visual Target, Point TopLeft);
}
