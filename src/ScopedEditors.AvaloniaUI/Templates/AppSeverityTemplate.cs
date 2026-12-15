using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Data.Converters;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Converters;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Templates;

/// <summary>
/// What an <see cref="AppSeverity"/> shows wherever a control presents one: its glyph, in its severity's colour and
/// size, which a screen reader reads as the severity's word (<c>plans/00010</c>, decision 6).
/// </summary>
/// <remarks>
/// <para>
/// The glyph is <see cref="AppSeverityToGlyphConverter.GlyphFor"/>'s, in <see cref="AppSeverityToGlyphConverter.GlyphFontFamily"/>,
/// its <see cref="TextBlock"/> of the style classes <see cref="EditorClasses.SeverityGlyph"/> and its severity's. Its size
/// is the font size its content inherits times <see cref="AppSeverityToFontSizeConverter.ScaleFor"/>, so whatever
/// presents a severity sets the base with a font size of its own.
/// </para>
/// <para>
/// A screen reader would read the glyph as its symbol's name, so the glyph is in neither automation view, and the root
/// that holds it is in the content view, as text, named by its severity's word. The root's help text is that of the
/// control whose template presents it, and follows it: a <see cref="ContentControl"/> that shows a severity says
/// there what the severity is about. In a presenter that no template built, as an items control's own item is, the
/// root has none. A button or a list item that shows a severity is named by the root, and a control that takes no name
/// from what it presents, such as a menu item, is named through <see cref="Names"/>.
/// </para>
/// <para>
/// <c>Themes/Editors.axaml</c> puts one at the end of the data templates of the application or the control whose styles
/// it joins, so any control that presents content shows a severity with nothing for a host to declare, and a template
/// the host declares there, or nearer the value, is found first. It builds new content for each value and recycles
/// none. A value the enum does not declare is drawn as <see cref="AppSeverity.Neutral"/> is, and named by its number.
/// </para>
/// </remarks>
public sealed class AppSeverityTemplate : IDataTemplate
{
    /// <summary>
    /// Converts a severity to its word, <see cref="WrapperStrings.NameSeverityFor"/>'s, for a property that takes a
    /// string, such as the automation name of a menu item.
    /// </summary>
    public static IValueConverter Names { get; } = new FuncValueConverter<AppSeverity, string>(WrapperStrings.NameSeverityFor);

    /// <inheritdoc />
    public bool Match(object? data) => data is AppSeverity;

    /// <inheritdoc />
    public Control? Build(object? param)
    {
        if (param is not AppSeverity severity)
        {
            return null;
        }

        TextBlock glyph = GlyphOf(severity);
        Border root = new() { Child = glyph };
        glyph.Bind(
            TextBlock.FontSizeProperty,
            root.GetObservable(TextElement.FontSizeProperty, size => AppSeverityToFontSizeConverter.SizeFor(severity, size)));

        AutomationProperties.SetName(root, WrapperStrings.NameSeverityFor(severity));
        ReadByName(root);
        TakeHelpTextWhileShown(root);
        return root;
    }

    /// <summary>
    /// The glyph of <paramref name="severity"/>, in its classes and its font and in neither automation view, its size
    /// left to whatever shows it: here, and in the banner <see cref="DangerAssessmentTemplate"/> builds.
    /// </summary>
    internal static TextBlock GlyphOf(AppSeverity severity)
    {
        TextBlock glyph = new()
        {
            Text = AppSeverityToGlyphConverter.GlyphFor(severity),
            FontFamily = AppSeverityToGlyphConverter.GlyphFontFamily,
        };
        glyph.Classes.AddRange([EditorClasses.SeverityGlyph, EditorClasses.ClassOf(severity)]);
        AutomationProperties.SetAccessibilityView(glyph, AccessibilityView.Raw);
        return glyph;
    }

    /// <summary>
    /// Puts <paramref name="root"/>, which shows a glyph and no word, in the content view as text, so a screen reader
    /// reads its automation name there. No <see cref="Border"/> and no <see cref="Panel"/> is in a view of its own accord.
    /// </summary>
    internal static void ReadByName(Control root)
    {
        AutomationProperties.SetAccessibilityView(root, AccessibilityView.Content);
        AutomationProperties.SetControlTypeOverride(root, AutomationControlType.Text);
    }

    /// <summary>
    /// Gives <paramref name="root"/>, each time it is attached, the help text of the control whose template built the
    /// presenter it is in, following it until the root is detached. Bound through the property's observable, since a
    /// binding to a path reads it by reflection, which a trimmed application may not keep.
    /// </summary>
    private static void TakeHelpTextWhileShown(Control root)
    {
        IDisposable? taken = null;
        root.AttachedToVisualTree += (_, _) =>
        {
            taken?.Dispose();
            AvaloniaObject? shownBy = (root.GetVisualParent() as ContentPresenter)?.TemplatedParent;
            taken = shownBy is null
                ? null
                : root.Bind(AutomationProperties.HelpTextProperty, shownBy.GetObservable(AutomationProperties.HelpTextProperty));
        };
        root.DetachedFromVisualTree += (_, _) =>
        {
            taken?.Dispose();
            taken = null;
        };
    }
}
