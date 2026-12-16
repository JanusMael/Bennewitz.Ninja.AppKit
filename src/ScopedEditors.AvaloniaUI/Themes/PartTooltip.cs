using Avalonia.Data.Converters;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

/// <summary>
/// The tooltip of a part that a theme writes inside a control of the package's, where only that part is to show the
/// package's words: the words while the control has no tooltip, and none once a host gives the control one, which Avalonia
/// then finds on the control, over the part too.
/// </summary>
/// <remarks>
/// ⚠ <b>A host's tooltip is never copied to the part.</b> A copy would open after the part's own delays and at its place,
/// and the host's handlers of the control's opening and closing would hear nothing of it; and a tooltip that is a control can
/// be in one popup alone.
/// </remarks>
internal static class PartTooltip
{
    /// <summary>Of a control's tooltip and the words for its part, in that order: the words while the tooltip is null, or null.</summary>
    /// <remarks>A field, and public, for the theme files, whose compiler finds no other (<c>AVLN2000</c>).</remarks>
    public static readonly IMultiValueConverter UnlessItsControlHasOne =
        new FuncMultiValueConverter<object?, object?>((IReadOnlyList<object?> values) => values is [null, var words] ? words : null);
}
