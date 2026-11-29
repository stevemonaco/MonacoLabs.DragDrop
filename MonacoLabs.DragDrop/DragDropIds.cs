using Avalonia.Input;
using System.Collections.Concurrent;

namespace MonacoLabs.DragDrop;

internal static class DragDropIds
{
    public static string DefaultOperation { get; } = "app:default";
    public static string DragMetadata { get; } = "app:dragmetadata";

    public static DataFormat<DragInfo> DragMetadataFormat { get; } = DataFormat.CreateInProcessFormat<DragInfo>(DragMetadata);

    private static readonly ConcurrentDictionary<string, DataFormat<object>> PayloadFormats = new();

    public static DataFormat<object> PayloadFormat(string interactionId) =>
        PayloadFormats.GetOrAdd(interactionId, DataFormat.CreateInProcessFormat<object>);

    // Pseudo-class names are identifiers, so a colon or space in an id would make a selector that can't match
    public static string WindowPseudoClass(string interactionId) =>
        ":drag-" + string.Concat(interactionId.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '-'));

    public static bool IsPlatform(string interactionId) =>
        interactionId is PlatformInteractionIds.Files or PlatformInteractionIds.Text;

    public static DataFormat FormatFor(string interactionId) => interactionId switch
    {
        PlatformInteractionIds.Files => DataFormat.File,
        PlatformInteractionIds.Text => DataFormat.Text,
        _ => PayloadFormat(interactionId)
    };
}
