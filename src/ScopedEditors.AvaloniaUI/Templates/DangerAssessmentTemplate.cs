using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Converters;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Templates;

/// <summary>
/// What a <see cref="DangerAssessment"/> shows wherever a control presents one: a banner holding its severity's glyph
/// and its explanation, outlined and tinted in its severity's colour (<c>plans/00010</c>, decision 6).
/// </summary>
/// <remarks>
/// <para>
/// The outline and the tint are borders of the style classes <see cref="EditorClasses.DangerBanner"/> and the
/// severity's, laid behind the glyph and the explanation, not around them. The palette colours the line of both, and the
/// tint is filled with its own line's brush at the opacity <see cref="TintAlpha"/>, so it follows a change of theme, a
/// host's key and a host's style for the line.
/// </para>
/// <para>
/// ⛔ The explanation takes the colour it inherits, on purpose. A severity's colour is an accent held to 3:1, and the
/// explanation is small text, which needs 4.5:1: drawn in the severity's it once read at 3.19:1. A severity's class on
/// what holds the explanation would give it that colour again.
/// </para>
/// <para>
/// The explanation wraps at 720, and sooner where the banner has less room, so all of it can be read: a content control
/// clips what its content draws past its edge.
/// </para>
/// <para>
/// The explanation is read as its text, with the danger's text as its help text: its severity's word and then the
/// explanation, through <see cref="WrapperStrings.NameDangerFor"/>. The glyph is in neither automation view, and nor is
/// the root, which is named by the severity's word, the name a button or a list item that shows an assessment takes.
/// An assessment with no explanation shows the glyph alone, so its root is in the content view, read as text by the
/// word, as <see cref="AppSeverityTemplate"/>'s is.
/// </para>
/// <para>
/// It shows any assessment, dangerous now or not, so whatever presents one decides when the banner is in order, as the
/// property row does by <see cref="DangerAssessment.IsDangerNow"/>. <c>Themes/Editors.axaml</c> puts one at the end of
/// the data templates of the application or the control whose styles it joins. It builds new content for each value and
/// recycles none. A severity its enum does not declare is drawn as <see cref="AppSeverity.Neutral"/> is.
/// </para>
/// </remarks>
public sealed class DangerAssessmentTemplate : IDataTemplate
{
    /// <summary>How much of its severity's colour the tint lays over what is behind the banner: the opacity of its layer.</summary>
    /// <remarks>
    /// <para>
    /// ⚠ <b>Bounded above by contrast, not by taste.</b> The outline and the glyph are drawn in the colour the tint is made of, so
    /// raising it pulls them into the tint, and lays more colour under the explanation. The tests recompute both over the
    /// palette's own colours, on each theme's window, at 3:1 for the outline and the glyph and 4.5:1 for the explanation.
    /// </para>
    /// <para>
    /// ⚠ <c>static readonly</c>, not <c>const</c>: a constant is compiled into the assembly that reads it, so a host that
    /// was not compiled again would keep an old value.
    /// </para>
    /// </remarks>
    public static readonly double TintAlpha = 0.10;

    /// <summary>The base the banner's glyph is scaled from, as the row's own glyph is.</summary>
    private const double GlyphBase = 14;

    /// <inheritdoc />
    public bool Match(object? data) => data is DangerAssessment;

    /// <inheritdoc />
    public Control? Build(object? param)
    {
        if (param is not DangerAssessment danger)
        {
            return null;
        }

        CornerRadius corners = new(4);
        Border tint = Coloured(danger.Severity);
        tint.CornerRadius = corners;
        tint.Opacity = TintAlpha;
        tint.Bind(Border.BackgroundProperty, tint.GetObservable(Border.BorderBrushProperty));

        Border outline = Coloured(danger.Severity);
        outline.CornerRadius = corners;
        outline.BorderThickness = new Thickness(1);

        TextBlock glyph = AppSeverityTemplate.GlyphOf(danger.Severity);
        glyph.FontSize = AppSeverityToFontSizeConverter.SizeFor(danger.Severity, GlyphBase);
        glyph.VerticalAlignment = VerticalAlignment.Top;

        // Inside the outline's line by the banner's padding. The glyph is docked at the left and the explanation takes what
        // is left of the width: a stack would give it any width it asks for, past the outline in a narrow row.
        DockPanel content = new() { HorizontalSpacing = 6, Margin = new Thickness(9, 5) };
        content.Children.Add(glyph);
        Panel root = new() { Children = { tint, outline, content } };
        AutomationProperties.SetName(root, WrapperStrings.NameSeverityFor(danger.Severity));

        if (danger.Explanation is { } explanation)
        {
            // At the left, since a stretched control held to a maximum width is centred in any room wider than that, which
            // would part the explanation from its glyph.
            TextBlock text = new()
            {
                Text = explanation,
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 720,
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            AutomationProperties.SetHelpText(text, WrapperStrings.NameDangerFor(danger.Severity, explanation));
            content.Children.Add(text);
        }
        else
        {
            // Nothing here is a word, so the root is what a screen reader reads.
            AppSeverityTemplate.ReadByName(root);
        }

        return root;
    }

    /// <summary>A border whose line the palette draws in <paramref name="severity"/>'s colour.</summary>
    private static Border Coloured(AppSeverity severity)
    {
        Border border = new();
        border.Classes.AddRange([EditorClasses.DangerBanner, EditorClasses.ClassOf(severity)]);
        return border;
    }
}
