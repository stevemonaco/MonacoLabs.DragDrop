using Avalonia;
using Avalonia.Data;
using Avalonia.Data.Converters;
using System.Globalization;
using System.Windows.Input;

namespace MonacoLabs.DragDrop;

/// <summary>
/// Runs a library command with its parameter passed through an optional converter, so view models can receive their own types.
/// </summary>
internal static class ConvertedCommand
{
    /// <summary>
    /// Converts <paramref name="args"/> and asks <paramref name="command"/> whether it can execute the result. False when the converter returns
    /// <see cref="BindingOperations.DoNothing"/> or <see cref="AvaloniaProperty.UnsetValue"/>.
    /// </summary>
    public static bool CanExecute(ICommand command, IValueConverter? converter, object args, out object? parameter)
    {
        parameter = converter is null ? args : converter.Convert(args, typeof(object), null, CultureInfo.CurrentCulture);
        return parameter != BindingOperations.DoNothing && parameter != AvaloniaProperty.UnsetValue && command.CanExecute(parameter);
    }

    /// <summary>
    /// Converts <paramref name="args"/> once and executes <paramref name="command"/> with the result when it can. Returns whether it executed.
    /// </summary>
    public static bool TryExecute(ICommand? command, IValueConverter? converter, object args)
    {
        if (command is null || !CanExecute(command, converter, args, out var parameter))
            return false;

        command.Execute(parameter);
        return true;
    }
}
