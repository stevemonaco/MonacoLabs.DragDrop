using Avalonia.Input;
using System.Collections.Concurrent;

namespace MonacoLabs.DragDrop;

internal static class DragDropFormats
{
    public static string Default { get; } = "app:default";
    public static string DragMetadata { get; } = "app:dragmetadata";

    public static DataFormat<DragInfo> DragMetadataFormat { get; } = DataFormat.CreateInProcessFormat<DragInfo>(DragMetadata);

    private static readonly ConcurrentDictionary<string, DataFormat<object>> PayloadFormats = new();

    public static DataFormat<object> PayloadDataFormat(string format) =>
        PayloadFormats.GetOrAdd(format, DataFormat.CreateInProcessFormat<object>);

    // Pseudo-class names are identifiers, so a colon or space in a format would make a selector that can't match
    public static string WindowPseudoClass(string format) =>
        ":drag-" + string.Concat(format.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '-'));

    public static bool IsPlatform(string format) =>
        format is PlatformFormats.Files or PlatformFormats.Text;

    public static DataFormat DataFormatFor(string format) => format switch
    {
        PlatformFormats.Files => DataFormat.File,
        PlatformFormats.Text => DataFormat.Text,
        _ => PayloadDataFormat(format)
    };
}
