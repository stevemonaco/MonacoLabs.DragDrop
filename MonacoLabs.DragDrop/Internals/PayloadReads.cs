using Avalonia.Input;
using System.Runtime.CompilerServices;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Reads each format's payloads from a drag's data transfer once, for as long as the data transfer lives.
/// </summary>
internal static class PayloadReads
{
    private static readonly ConditionalWeakTable<IDataTransfer, Dictionary<string, object?[]?>> Reads = [];

    public static object?[]? TryGetValues(IDataTransfer data, string format)
    {
        var reads = Reads.GetOrCreateValue(data);
        if (!reads.TryGetValue(format, out var values))
            reads[format] = values = data.TryGetValues(DragDropFormats.PayloadDataFormat(format));

        return values;
    }
}
