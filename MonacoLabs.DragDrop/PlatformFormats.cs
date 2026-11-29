namespace MonacoLabs.DragDrop;

/// <summary>
/// Formats that map to platform data formats, so drags can exchange files and text with other applications.
/// </summary>
/// <remarks>
/// In a drag operation's formats, they add the payload as platform data (see <c>ResolvePlatformFile</c> and <c>ResolvePlatformText</c>).
/// In a drop operation's accepted formats, they accept that data from any source. Platform drops never transfer (they assign no <c>PayloadTarget</c> and insert into no <c>TargetCollection</c>):
/// <c>PayloadCommand</c> receives the dropped <see cref="Avalonia.Platform.Storage.IStorageItem"/>s or text in <see cref="DropEventArgs.Items"/>.
/// </remarks>
public static class PlatformFormats
{
    /// <summary>
    /// Exchanges files and folders as <see cref="Avalonia.Input.DataFormat.File"/>.
    /// </summary>
    public const string Files = "platform:files";

    /// <summary>
    /// Exchanges text as <see cref="Avalonia.Input.DataFormat.Text"/>.
    /// </summary>
    public const string Text = "platform:text";
}
