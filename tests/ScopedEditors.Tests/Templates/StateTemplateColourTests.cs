using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Templates;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Themes;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Templates;

/// <summary>
/// The colours of what the four data templates show (<c>plans/00010</c>, decisions 3, 4 and 6): each part takes its key
/// through its class and follows a change of theme while shown; a host's style for a part's class colours every such
/// part and no other, and one for a scope's id that scope's badge alone; and the banner reads over its own tint.
/// </summary>
/// <remarks>
/// Under Semi and under Fluent, each colour read from the palette's own dictionary (<see cref="Palette"/>).
/// <see cref="StateTemplateTests"/> holds which parts there are, and what carries which class.
/// </remarks>
public sealed class StateTemplateColourTests
{
    private const string Why = "Runs shell commands unattended.";

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    /// <summary>
    /// A part of what a value shows, how it is found in the content's root, the property its colour is read from, the
    /// key that takes, and the class every such part carries whatever the value.
    /// </summary>
    private sealed record Part(string What, object Value, Func<Control, Control> Find, AvaloniaProperty Reads, string Key, string Class)
    {
        /// <summary>
        /// The property a style for the part's class sets: the one its colour is read from, but for the banner's tint,
        /// which is filled with the brush of its own line.
        /// </summary>
        public AvaloniaProperty Sets => Reads == Border.BackgroundProperty && Class == EditorClasses.DangerBanner ? Border.BorderBrushProperty : Reads;
    }

    private static readonly (AppSeverity Severity, string Key)[] Severities =
    [
        (AppSeverity.Neutral, EditorColors.AppSeverityNeutralBrush),
        (AppSeverity.Info, EditorColors.AppSeverityInfoBrush),
        (AppSeverity.Caution, EditorColors.AppSeverityCautionBrush),
        (AppSeverity.Critical, EditorColors.AppSeverityCriticalBrush),
    ];

    private static readonly Part[] Parts =
    [
        .. Severities.SelectMany(row => new Part[]
        {
            new($"{row.Severity}'s glyph", row.Severity, GlyphIn, TextBlock.ForegroundProperty, row.Key, EditorClasses.SeverityGlyph),
            new($"the glyph of {row.Severity}'s banner", Danger(row.Severity), GlyphIn, TextBlock.ForegroundProperty, row.Key, EditorClasses.SeverityGlyph),
            new($"the outline of {row.Severity}'s banner", Danger(row.Severity), OutlineOf, Border.BorderBrushProperty, row.Key, EditorClasses.DangerBanner),
            new($"the tint of {row.Severity}'s banner", Danger(row.Severity), TintOf, Border.BackgroundProperty, row.Key, EditorClasses.DangerBanner),
        }),
        new("a true value's word", BooleanStatus.Enabled, WordIn, TextBlock.ForegroundProperty, EditorColors.BoolEnabled, EditorClasses.BooleanStatus),
        new("a false value's word", BooleanStatus.Disabled, WordIn, TextBlock.ForegroundProperty, EditorColors.BoolDisabled, EditorClasses.BooleanStatus),
        new("an unset value's word", BooleanStatus.Unset, WordIn, TextBlock.ForegroundProperty, EditorColors.BoolUnset, EditorClasses.BooleanStatus),
        new("a scope's badge", FakeEditorScope.User, root => root, Border.BackgroundProperty, EditorColors.ScopeBadgeBrush, EditorClasses.ScopeBadge),
        new("another scope's badge", FakeEditorScope.Project, root => root, Border.BackgroundProperty, EditorColors.ScopeBadgeBrush, EditorClasses.ScopeBadge),
        new("the label on a scope's badge", FakeEditorScope.User, LabelIn, TextBlock.ForegroundProperty, EditorColors.ScopeBadgeTextBrush, EditorClasses.ScopeBadgeLabel),
    ];

    // -----------------------------------------------------------------------
    // Where each part's colour comes from
    // -----------------------------------------------------------------------

    /// <summary>
    /// Each part takes its key, and the brush it holds follows a change of theme while shown, a variant that inherits
    /// neither Light nor Dark reading the Default dictionary.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_part_takes_its_key_and_follows_a_change_of_theme_while_shown(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        ResourceDictionary palette = Palette.Dictionary();

        AssertColours(application, $"Under {theme}", (part, variant) => Palette.ColourIn(palette, variant, part.Key));
    }, CancellationToken.None);

    /// <summary>
    /// A state shown in a disabled control, as a locked row shows its value's word, keeps its colour. Semi's theme gives
    /// a disabled text block a colour of its own, its text's at a third of its strength, which plain text takes.
    /// </summary>
    [Fact]
    public Task Under_Semi_a_state_in_a_disabled_control_keeps_its_colour_where_plain_text_takes_the_theme_s() => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        ResourceDictionary palette = Palette.Dictionary();
        application.RequestedThemeVariant = ThemeVariant.Light;

        TextBlock plain = new() { Text = Why };
        TextBlock disabled = new() { Text = Why, IsEnabled = false };
        ShownContent.WhileShown([plain, disabled], _ => Assert.NotEqual(
            Palette.ColourOf(plain.Foreground, "Plain text"), Palette.ColourOf(disabled.Foreground, "Plain disabled text")));

        AssertColours(application, "In a disabled control", (part, variant) => Palette.ColourIn(palette, variant, part.Key), enabled: false);
    }, CancellationToken.None);

    /// <summary>
    /// A host's style for the class of a part, added after the include as a host's <c>App.axaml</c> adds it, colours
    /// every such part, whatever the value it shows, in every theme, and no other part.
    /// </summary>
    /// <remarks>
    /// A part that took its colour other than by a class, from a lookup made when it was built, would keep the palette's,
    /// since a value set on an element outranks every style.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_host_s_style_for_a_part_s_class_colours_every_such_part_and_no_other(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        ResourceDictionary palette = Palette.Dictionary();
        Color host = Color.FromRgb(0x12, 0xA5, 0x5A);

        foreach ((string styled, AvaloniaProperty sets) in Parts.Select(part => (part.Class, part.Sets)).Distinct())
        {
            Style style = new(selector => selector.Class(styled)) { Setters = { new Setter(sets, new SolidColorBrush(host)) } };
            application.Styles.Add(style);

            AssertColours(
                application,
                $"Under {theme}, with a host's style for .{styled}",
                (part, variant) => part.Class == styled ? host : Palette.ColourIn(palette, variant, part.Key));

            Assert.True(application.Styles.Remove(style));
        }
    }, CancellationToken.None);

    /// <summary>
    /// A host's style for the class of one scope's id, <c>Border.Scope-user</c>, colours that scope's badge and leaves
    /// the other scopes' and every label as they were, in every theme.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_host_s_style_for_a_scope_s_id_colours_that_scope_s_badge_alone(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        ResourceDictionary palette = Palette.Dictionary();
        Color host = Color.FromRgb(0x12, 0xA5, 0x5A);
        application.Styles.Add(new Style(selector => selector.OfType<Border>().Class("Scope-user"))
        {
            Setters = { new Setter(Border.BackgroundProperty, new SolidColorBrush(host)) },
        });

        AssertColours(
            application,
            $"Under {theme}, with a host's style for Border.Scope-user",
            (part, variant) => part is { Class: EditorClasses.ScopeBadge, Value: FakeEditorScope { Id: "user" } }
                ? host
                : Palette.ColourIn(palette, variant, part.Key));
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // The banner
    // -----------------------------------------------------------------------

    /// <summary>
    /// The outline's line and the tint's fill each cover the whole banner, behind its glyph and its explanation, and the
    /// tint alone is translucent: a fade of anything else would take the explanation's contrast with it.
    /// </summary>
    [Fact]
    public Task The_banner_is_outlined_and_its_tint_alone_is_translucent_at_a_tenth() => Session.Dispatch(() =>
    {
        Assert.Equal(0.10, DangerAssessmentTemplate.TintAlpha);

        foreach ((AppSeverity severity, _) in Severities)
        {
            ContentControl content = new() { Content = Danger(severity) };
            ShownContent.WhileShown([content], _ =>
            {
                Control root = content.Presenter!.Child!;
                Border tint = TintOf(root);
                Border outline = OutlineOf(root);

                Assert.Equal(DangerAssessmentTemplate.TintAlpha, tint.Opacity);
                Assert.All(
                    root.GetSelfAndVisualDescendants().Where(part => part != tint),
                    part => Assert.Equal(1, part.Opacity));

                Assert.Equal(new Thickness(1), outline.BorderThickness);
                Assert.Null(outline.Background);
                Assert.Equal(new Rect(root.Bounds.Size), outline.Bounds);
                Assert.Equal(new Rect(root.Bounds.Size), tint.Bounds);
                Assert.Equal(outline.CornerRadius, tint.CornerRadius);
            });
        }
    }, CancellationToken.None);

    /// <summary>
    /// The explanation keeps the colour the banner is shown in, whatever the severity: drawn in a severity's colour it
    /// would be small text in an accent held to 3:1.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_banner_s_explanation_keeps_the_colour_it_inherits(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        foreach ((AppSeverity severity, _) in Severities)
        {
            ContentControl content = new() { Content = Danger(severity), Foreground = Brushes.Khaki };
            ShownContent.WhileShown([content], _ => Assert.Same(Brushes.Khaki, ExplanationIn(content.Presenter!.Child!).Foreground));
        }
    }, CancellationToken.None);

    /// <summary>
    /// Over its tint on each theme's window, the banner's outline and glyph read at 3:1 and its explanation at 4.5:1, for
    /// every severity, which bounds <see cref="DangerAssessmentTemplate.TintAlpha"/>: the outline and the glyph are drawn
    /// in the colour the tint is made of, so raising it pulls them into the tint.
    /// </summary>
    [Theory]
    [MemberData(nameof(EditorColorsTests.Grounds), MemberType = typeof(EditorColorsTests))]
    public Task The_banner_s_outline_and_glyph_read_at_3_to_1_and_its_explanation_at_4_5_to_1_over_its_tint(HostTheme theme, string variantName) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            ThemeVariant variant = variantName == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
            application.RequestedThemeVariant = variant;
            ContentControl[] banners = [.. Severities.Select(row => new ContentControl { Content = Danger(row.Severity) })];

            ShownContent.WhileShown([.. banners], window =>
            {
                Assert.Equal(variant, window.ActualThemeVariant);
                Color ground = Palette.ColourOf(window.Background, $"{theme}'s window in {variant}");
                List<string> below = [];

                for (int index = 0; index < banners.Length; index++)
                {
                    AppSeverity severity = Severities[index].Severity;
                    Control root = banners[index].Presenter!.Child!;
                    Border tint = TintOf(root);
                    Color fill = Palette.ColourOf(tint.Background, $"{severity}'s tint");
                    Color behind = Palette.Over(Color.FromArgb((byte)Math.Round(fill.A * tint.Opacity), fill.R, fill.G, fill.B), ground);

                    Expect("outline", OutlineOf(root).BorderBrush, Palette.Glyph);
                    Expect("glyph", GlyphIn(root).Foreground, Palette.Glyph);
                    Expect("explanation", ExplanationIn(root).Foreground, Palette.Text);

                    void Expect(string what, IBrush? paint, double needed)
                    {
                        Color drawn = Palette.Over(Palette.ColourOf(paint, $"The {what} of {severity}'s banner"), behind);
                        double contrast = Palette.Contrast(drawn, behind);
                        if (contrast < needed)
                        {
                            below.Add($"the {what} of {severity}'s banner, drawn {drawn} on the tint's {behind}, reads {contrast:0.00}:1, below {needed}:1");
                        }
                    }
                }

                Assert.True(below.Count == 0, $"Under {theme} in {variant}, on a window of {ground}:\n  " + string.Join("\n  ", below));
            });
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private static DangerAssessment Danger(AppSeverity severity) => new(severity, IsDangerNow: true, Why);

    private static TextBlock GlyphIn(Control root) => TextOfClass(root, EditorClasses.SeverityGlyph);

    private static TextBlock WordIn(Control root) => TextOfClass(root, EditorClasses.BooleanStatus);

    private static TextBlock LabelIn(Control root) => TextOfClass(root, EditorClasses.ScopeBadgeLabel);

    private static TextBlock ExplanationIn(Control root) =>
        Assert.Single(root.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == Why);

    /// <summary>The banner's tint, the layer furthest behind its content.</summary>
    private static Border TintOf(Control root) => Assert.IsType<Border>(Assert.IsType<Panel>(root).Children[0]);

    /// <summary>The banner's outline, the layer between its tint and its content.</summary>
    private static Border OutlineOf(Control root) => Assert.IsType<Border>(Assert.IsType<Panel>(root).Children[1]);

    private static TextBlock TextOfClass(Control root, string name) =>
        Assert.Single(root.GetVisualDescendants().OfType<TextBlock>(), text => text.Classes.Contains(name));

    /// <summary>
    /// Shows the value of each of <see cref="Parts"/> in a content control of its own, takes the application through
    /// <see cref="Palette.Changes"/>, and asserts after each that every part shows what <paramref name="expected"/> gives
    /// it.
    /// </summary>
    private static void AssertColours(
        Application application, string when, Func<Part, ThemeVariant, Color> expected, bool enabled = true)
    {
        application.RequestedThemeVariant = ThemeVariant.Light;
        ContentControl[] shown = [.. Parts.Select(part => new ContentControl { Content = part.Value, IsEnabled = enabled })];
        List<string> wrong = [];

        ShownContent.WhileShown([.. shown], window =>
        {
            Control[] found = [.. Parts.Zip(shown, (part, control) => part.Find(control.Presenter!.Child!))];
            Assert.All(found, control => Assert.Equal(enabled, control.IsEffectivelyEnabled));

            foreach (ThemeVariant variant in Palette.Changes)
            {
                application.RequestedThemeVariant = variant;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(variant, window.ActualThemeVariant);

                for (int index = 0; index < Parts.Length; index++)
                {
                    Part part = Parts[index];
                    object? paint = found[index].GetValue(part.Reads);
                    Color wanted = expected(part, variant);
                    if (Palette.Drawn(paint) != wanted)
                    {
                        wrong.Add($"{part.What} in {variant} is {Palette.Describe(paint)}, not {wanted}");
                    }
                }
            }
        });

        Assert.True(wrong.Count == 0, $"{when}:\n  " + string.Join("\n  ", wrong));
    }
}
