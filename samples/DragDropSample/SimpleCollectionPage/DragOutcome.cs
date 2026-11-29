namespace DragDropSample.ViewModels;

public enum DragResult
{
    Moved,
    Copied,
    NothingChanged,
    Failed
}

/// <summary>
/// How a drag from one of the lists ended, in the view model's own terms.
/// </summary>
public sealed record DragOutcome(int Count, DragResult Result, string? Failure = null);
