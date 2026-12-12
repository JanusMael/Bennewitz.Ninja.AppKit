using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Helpers;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Converters;

/// <summary>
/// Converts a nullable bool (tri-state checkbox value) to a status foreground brush:
/// <c>null → gray</c>, <c>true → green</c>, <c>false → red</c>, each the palette's colour for the theme in effect.
///
/// Paired with <see cref="BoolToStatusTextConverter"/> to produce a coloured "Enabled / Disabled / Unset"
/// label next to each tri-state <see cref="global::Avalonia.Controls.CheckBox"/>.
/// <para>
/// The colors are defined in <c>EditorColors.axaml</c> (keys <c>LE.BoolEnabled</c>,
/// <c>LE.BoolDisabled</c>, <c>LE.BoolUnset</c>), each with a value for Light, Dark and Default. Host applications
/// can override any key in their <c>Application.Resources</c> to retheme without forking the library.
/// </para>
/// <para>
/// ⚠ <b>Read for the theme in effect, through <c>BrushHelper.ResolveThemed</c>.</b> Since each key holds a value for
/// each theme (<c>plans/00010</c>, decision 3), a lookup that passes no theme, as <c>BrushHelper.Resolve</c> does,
/// finds the Default dictionary's Light value in every theme: in Dark the unset word's grey would read 3.97:1 on
/// Semi's window, where its Dark value reads 6.74:1. <c>ResolveThemed</c>'s one brush for each key also follows a
/// change of theme while shown.
/// </para>
/// </summary>
public sealed class BoolToStatusBrushConverter : IValueConverter
{
    // Properties (not fields) so BrushHelper reads Application.Current resources at
    // Convert()-time, after the host's resource dictionary is fully loaded.
    private static IBrush EnabledBrush => BrushHelper.ResolveThemed("LE.BoolEnabled", "#2E7D32");
    private static IBrush DisabledBrush => BrushHelper.ResolveThemed("LE.BoolDisabled", "#C62828");
    private static IBrush UnsetBrush => BrushHelper.ResolveThemed("LE.BoolUnset", "#767676");

    /// <inheritdoc/>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            true => EnabledBrush,
            false => DisabledBrush,
            var _ => UnsetBrush,
        };
    }

    /// <inheritdoc/>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
