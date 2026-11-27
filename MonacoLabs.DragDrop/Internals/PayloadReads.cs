using Avalonia.Input;
using System.Runtime.CompilerServices;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Reads each interaction id's payloads from a drag's data transfer once, for as long as the data transfer lives.
/// </summary>
internal static class PayloadReads
{
    private static readonly ConditionalWeakTable<IDataTransfer, Dictionary<string, object?[]?>> Reads = [];

    public static object?[]? TryGetValues(IDataTransfer data, string interactionId)
    {
        var reads = Reads.GetOrCreateValue(data);
        if (!reads.TryGetValue(interactionId, out var values))
            reads[interactionId] = values = data.TryGetValues(DragDropIds.PayloadFormat(interactionId));

        return values;
    }
}
