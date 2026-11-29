using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Input;
using DragDropSample.ViewModels;
using MonacoLabs.DragDrop;
using System;

namespace DragDropSample.Converters;

/// <summary>
/// Turn the library's command arguments into the Simple list view model's own types, so the view model needs no Avalonia or library types.
/// </summary>
public static class DragStatusConverters
{
    public static IValueConverter DraggedCount { get; } =
        new FuncValueConverter<DragStartedEventArgs, int>(args => args!.DragInfo.Payloads.Count);

    public static IValueConverter Outcome { get; } = new FuncValueConverter<DragEndedEventArgs, DragOutcome>(ToOutcome);

    // Only a Move deletes: the drag side removes the items afterwards, while a copy would leave them in place
    public static IValueConverter DeletedCount { get; } =
        new FuncValueConverter<DropEventArgs, object>(args => args!.Effect == DragDropEffects.Move ? args.Items.Count : BindingOperations.DoNothing);

    private static DragOutcome ToOutcome(DragEndedEventArgs? args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var count = args.DragInfo.Payloads.Count;
        return args switch
        {
            { Exception: { } failure } => new(count, DragResult.Failed, failure.Message),
            { Effect: DragDropEffects.Move } => new(count, DragResult.Moved),
            { Effect: DragDropEffects.Copy } => new(count, DragResult.Copied),
            _ => new(count, DragResult.NothingChanged)
        };
    }
}
