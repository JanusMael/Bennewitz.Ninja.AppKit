using System.Globalization;
using Avalonia.Data.Converters;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Converters;

/// <summary>
/// Converts a nullable bool (tri-state checkbox value) to a human-readable status label:
/// <c>null → "Unset"</c>, <c>true → "Enabled"</c>, <c>false → "Disabled"</c>, each the host's
/// word through <see cref="WrapperStrings.LabelStatusUnset"/>, <see cref="WrapperStrings.LabelStatusEnabled"/>
/// and <see cref="WrapperStrings.LabelStatusDisabled"/>, read at each conversion.
///
/// Pair with <see cref="BoolToStatusBrushConverter"/> to give the checkbox row a
/// coloured status word so users can tell at a glance whether a setting is on,
/// off, or inheriting from a lower scope.
/// </summary>
public sealed class BoolToStatusTextConverter : IValueConverter
{
    /// <inheritdoc/>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            true => WrapperStrings.LabelStatusEnabled,
            false => WrapperStrings.LabelStatusDisabled,
            var _ => WrapperStrings.LabelStatusUnset,
        };
    }

    /// <inheritdoc/>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}