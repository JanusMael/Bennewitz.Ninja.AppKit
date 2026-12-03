using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data.Converters;
using Avalonia.Layout;
using Bennewitz.Ninja.AppServices.Abstractions;
using Bennewitz.Ninja.AppServices.AvaloniaUI.Localization;

namespace Bennewitz.Ninja.AppServices.AvaloniaUI;

/// <summary>
/// What a <see cref="ThemeMode"/> shows wherever a control presents one: a glyph and a label, in a panel named
/// for the mode (<c>plans/00006</c>, decision 5).
/// </summary>
/// <remarks>
/// <para>
/// Each mode shows its glyph, ☀ for Light, ☾ for Dark and ◐ for System, in a <see cref="TextBlock"/> of the
/// style class <see cref="GlyphClass"/>, and then its label in one of the class <see cref="LabelClass"/>:
/// <see cref="DialogStrings.LabelThemeLight"/>, <see cref="DialogStrings.LabelThemeDark"/> or
/// <see cref="DialogStrings.LabelThemeSystem"/>. The panel that holds the two carries the mode's name as its
/// automation name, <see cref="DialogStrings.NameThemeLight"/>, <see cref="DialogStrings.NameThemeDark"/> or
/// <see cref="DialogStrings.NameThemeSystem"/>, so a button or a list item showing a mode is named by it. The
/// words are read when the content is built, and the glyphs, which are not words, stay outside them.
/// </para>
/// <para>
/// <see cref="AvaloniaThemeService"/> adds one to its application's data templates when it is built, unless a
/// template there already matches a mode. So a button's content, a menu item's header, a toggle switch's on and
/// off content and a list's items show a mode with nothing for a host to declare. A host declares a template
/// of its own only to replace this one: on the application before the service is built, or on a window or a
/// control, where Avalonia finds it first.
/// </para>
/// <para>
/// It matches the three modes alone, and builds new content for each value, recycling none, so content follows
/// a change of the mode it shows. A menu item and a toggle switch take no name from what they present: a host
/// names them through <see cref="Names"/>.
/// </para>
/// </remarks>
public sealed class ThemeModeTemplate : IDataTemplate
{
    /// <summary>The style class of the glyph's <see cref="TextBlock"/>: <c>ThemeModeGlyph</c>.</summary>
    public const string GlyphClass = "ThemeModeGlyph";

    /// <summary>
    /// The style class of the label's <see cref="TextBlock"/>, <c>ThemeModeLabel</c>, by which a host's style
    /// reaches the label past a theme that paints what a control presents.
    /// </summary>
    public const string LabelClass = "ThemeModeLabel";

    /// <summary>
    /// Converts a mode to its name, <see cref="DialogStrings.NameThemeLight"/>,
    /// <see cref="DialogStrings.NameThemeDark"/> or <see cref="DialogStrings.NameThemeSystem"/>, for a property
    /// that takes a string, such as the automation name of a menu item or a toggle switch. A value that is none
    /// of the three converts to its own text.
    /// </summary>
    public static IValueConverter Names { get; } = new FuncValueConverter<ThemeMode, string>(NameOf);

    /// <inheritdoc />
    public bool Match(object? data)
    {
        return data is ThemeMode mode && IsDefined(mode);
    }

    /// <inheritdoc />
    public Control? Build(object? param)
    {
        if (param is not ThemeMode mode || !IsDefined(mode))
        {
            return null;
        }

        TextBlock glyph = new() { Text = GlyphOf(mode), VerticalAlignment = VerticalAlignment.Center };
        glyph.Classes.Add(GlyphClass);
        TextBlock label = new() { Text = LabelOf(mode), VerticalAlignment = VerticalAlignment.Center };
        label.Classes.Add(LabelClass);

        StackPanel panel = new() { Orientation = Orientation.Horizontal, Spacing = 6 };
        panel.Children.Add(glyph);
        panel.Children.Add(label);
        AutomationProperties.SetName(panel, NameOf(mode));
        return panel;
    }

    private static bool IsDefined(ThemeMode mode)
    {
        return mode is ThemeMode.System or ThemeMode.Light or ThemeMode.Dark;
    }

    private static string GlyphOf(ThemeMode mode)
    {
        return mode switch
        {
            ThemeMode.Light => "☀",
            ThemeMode.Dark => "☾",
            _ => "◐",
        };
    }

    private static string LabelOf(ThemeMode mode)
    {
        return mode switch
        {
            ThemeMode.Light => DialogStrings.LabelThemeLight,
            ThemeMode.Dark => DialogStrings.LabelThemeDark,
            _ => DialogStrings.LabelThemeSystem,
        };
    }

    private static string NameOf(ThemeMode mode)
    {
        return mode switch
        {
            ThemeMode.Light => DialogStrings.NameThemeLight,
            ThemeMode.Dark => DialogStrings.NameThemeDark,
            ThemeMode.System => DialogStrings.NameThemeSystem,
            _ => mode.ToString(),
        };
    }
}
