using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>The two themes the palette's tests run under: Semi through the bundle, and Fluent with <c>Editors.axaml</c> alone.</summary>
public enum HostTheme
{
    /// <summary><c>HeadlessTestApp</c>'s own styles: <c>SemiBundle.axaml</c>, which includes <c>Editors.axaml</c>.</summary>
    Semi,

    /// <summary>The bundle taken out, Fluent's theme in its place and <c>Editors.axaml</c> included after it.</summary>
    Fluent,
}

/// <summary>
/// The palette of <c>plans/00010</c>, decision 3: its keys with their values, what each reads against, the classes that
/// carry each, and the two themes it is held under.
/// </summary>
/// <remarks>
/// <para>
/// ⚠ <b>The values here are the plan's, which one test holds the palette's dictionary to.</b> Every other test reads a
/// colour from the palette's own dictionary, so a value changed in the palette fails that one test alone, as
/// <c>DialogColorTests</c> does for AppServices' dictionary.
/// </para>
/// <para>
/// A test that shows a coloured part runs under each <see cref="HostTheme"/>, through <see cref="Use"/>: the two
/// differ in their windows' backgrounds and in the keys they declare, and a host on Fluent includes
/// <c>Editors.axaml</c> after Fluent's theme, without the bundle.
/// </para>
/// <para>
/// Each dispatch builds a fresh <c>HeadlessTestApp</c>, so a test that takes the bundle out, adds Fluent or declares a
/// host's key changes nothing another test sees.
/// </para>
/// </remarks>
internal static class Palette
{
    internal const string BundleUri = "avares://ScopedEditors.AvaloniaUI/Themes/SemiBundle.axaml";
    internal const string EditorsUri = "avares://ScopedEditors.AvaloniaUI/Themes/Editors.axaml";
    internal const string PaletteUri = "avares://ScopedEditors.AvaloniaUI/Themes/EditorColors.axaml";

    /// <summary>WCAG 2's ratio for text.</summary>
    internal const double Text = 4.5;

    /// <summary>WCAG 2's ratio for a glyph or a border.</summary>
    internal const double Glyph = 3.0;

    /// <summary>The divider's, by the maintainer's choice of 2026-12-04.</summary>
    internal const double Divider = 1.5;

    /// <summary>A theme variant that inherits neither Light nor Dark, which reads the Default dictionary.</summary>
    internal static readonly ThemeVariant Neither = new("Neither", null);

    /// <summary>The themes a shown part is taken through: Light, Dark, one that inherits neither, and Light again.</summary>
    internal static readonly ThemeVariant[] Changes = [ThemeVariant.Light, ThemeVariant.Dark, Neither, ThemeVariant.Light];

    /// <summary>A key and its colour in Light and in Dark, Default taking the Light one.</summary>
    internal sealed record Colour(string Key, string Light, string Dark);

    /// <summary>Every colour key, with the plan's values, as <c>docs/scopededitors.md</c> lists them.</summary>
    internal static readonly Colour[] Declared =
    [
        new(EditorColors.LinkBrush, "#006B8A", "#008AB2"),
        new(EditorColors.VisitedBrush, "#6B3FA0", "#956DC5"),
        new(EditorColors.EnvVarBrush, "#1565C0", "#237FE7"),
        new(EditorColors.BoolEnabled, "#2E7D32", "#35913A"),
        new(EditorColors.BoolDisabled, "#C62828", "#DB4F4F"),
        new(EditorColors.BoolUnset, "#767676", "#9E9E9E"),
        new(EditorColors.DangerText, "#C62828", "#DB4F4F"),
        new(EditorColors.DangerBorder, "#C62828", "#C62828"),
        new(EditorColors.AccentBrush, "#0F4C81", "#9BCFF2"),
        new(EditorColors.AccentBackgroundBrush, "#DCEAF7", "#152C42"),
        new(EditorColors.AppSeverityCriticalBrush, "#A8071A", "#F99090"),
        new(EditorColors.AppSeverityCautionBrush, "#874400", "#F0A03A"),
        new(EditorColors.AppSeverityInfoBrush, "#0050B3", "#6BB1F2"),
        new(EditorColors.AppSeverityNeutralBrush, "#666666", "#AAAAAA"),
        new(EditorColors.AppPropertyHeadingBrush, "#1E5573", "#74C2DE"),
        new(EditorColors.AppPropertyHeadingBackgroundBrush, "#B8DCE2", "#1B3A45"),
        new(EditorColors.SecondaryTextBrush, "#99000000", "#99FFFFFF"),
        new(EditorColors.RowDividerBrush, "#33000000", "#33FFFFFF"),
        new(EditorColors.ScopeBadgeBrush, "#767676", "#767676"),
        new(EditorColors.ScopeBadgeTextBrush, "#FFFFFF", "#FFFFFF"),
        new(EditorColors.JsonKeyBrush, "#0070C0", "#569CD6"),
        new(EditorColors.JsonStringBrush, "#A31515", "#CE9178"),
        new(EditorColors.JsonNumberBrush, "#098658", "#B5CEA8"),
        new(EditorColors.JsonKeywordBrush, "#7B00D4", "#C586C0"),
    ];

    /// <summary>
    /// What a key must read against, and at what ratio: the window's background when <paramref name="Fill"/> is null,
    /// otherwise that fill laid over it.
    /// </summary>
    internal sealed record Reading(string Key, double Needed, string? Fill = null);

    /// <summary>
    /// Every key that is read: text at 4.5:1, a border at 3:1 and the divider at 1.5:1 against the window, and each
    /// label against its own fill. A fill is read through its label alone.
    /// </summary>
    internal static readonly Reading[] Readings =
    [
        new(EditorColors.LinkBrush, Text),
        new(EditorColors.VisitedBrush, Text),
        new(EditorColors.EnvVarBrush, Text),
        new(EditorColors.BoolEnabled, Text),
        new(EditorColors.BoolDisabled, Text),
        new(EditorColors.BoolUnset, Text),
        new(EditorColors.DangerText, Text),
        new(EditorColors.DangerBorder, Glyph),
        new(EditorColors.AppSeverityCriticalBrush, Text),
        new(EditorColors.AppSeverityCautionBrush, Text),
        new(EditorColors.AppSeverityInfoBrush, Text),
        new(EditorColors.AppSeverityNeutralBrush, Text),
        new(EditorColors.SecondaryTextBrush, Text),
        new(EditorColors.RowDividerBrush, Divider),
        new(EditorColors.JsonKeyBrush, Text),
        new(EditorColors.JsonStringBrush, Text),
        new(EditorColors.JsonNumberBrush, Text),
        new(EditorColors.JsonKeywordBrush, Text),
        new(EditorColors.AccentBrush, Text, EditorColors.AccentBackgroundBrush),
        new(EditorColors.AppPropertyHeadingBrush, Text, EditorColors.AppPropertyHeadingBackgroundBrush),
        new(EditorColors.ScopeBadgeTextBrush, Text, EditorColors.ScopeBadgeBrush),
    ];

    /// <summary>Which property of what carries a class the class's style sets.</summary>
    internal enum Carrier
    {
        /// <summary>The foreground, of a text block here.</summary>
        Text,

        /// <summary>A border's fill.</summary>
        Fill,

        /// <summary>A border's line.</summary>
        Line,
    }

    /// <summary>The classes a part carries, the key its style reads, and the property it sets.</summary>
    internal sealed record Painted(string[] Classes, string Key, Carrier Carrier)
    {
        /// <summary>The classes, as a failure names them.</summary>
        public string Name => "." + string.Join('.', Classes);
    }

    /// <summary>
    /// The classes of <see cref="EditorClasses"/> that colour nothing and only name what carries them, by which a host
    /// styles it: two parts, each of which takes the colour of its value's class beside it; four controls, each of which
    /// a style by its own type would not select, or selects wherever else a host puts one; the text inside one of those,
    /// whose runs carry the colours' classes; the menu <c>CopyValue</c> builds, a standard one; and the parts of a
    /// property's row that are the theme's to draw, or a data template's, or carry a colour's class beside their own.
    /// </summary>
    internal static readonly string[] NamesOfParts =
        [
            EditorClasses.SeverityGlyph, EditorClasses.BooleanStatus, EditorClasses.LinkifiedText, EditorClasses.TipCell,
            EditorClasses.JsonHighlight, EditorClasses.JsonHighlightText, EditorClasses.CopyValueMenu,
            EditorClasses.PropertyEditor, EditorClasses.ResetButton, EditorClasses.PropertySeverity,
            EditorClasses.HeaderAction, EditorClasses.HeaderActionLabel, EditorClasses.PropertyScope,
            EditorClasses.OverriddenLabel, EditorClasses.ReadOnlyBadge, EditorClasses.ReadOnlyGlyph,
            EditorClasses.UndocumentedBadge, EditorClasses.UndocumentedGlyph,
            EditorClasses.UnsupportedShapeBadge, EditorClasses.UnsupportedShapeGlyph, EditorClasses.PropertyDanger,
            EditorClasses.PropertyDescription, EditorClasses.PropertyInput, EditorClasses.BooleanInput,
            EditorClasses.PropertyStatus, EditorClasses.StringInput, EditorClasses.PathInput, EditorClasses.BrowseButton,
            EditorClasses.StrictEnumInput, EditorClasses.StrictEnumOption, EditorClasses.FreeFormEnumInput,
            EditorClasses.FreeFormEnumOption, EditorClasses.SuggestionsButton, EditorClasses.NumberInput,
            EditorClasses.ArrayItemLabel, EditorClasses.RemoveButton, EditorClasses.NewItemInput, EditorClasses.AddButton,
            EditorClasses.ObjectExpander, EditorClasses.InheritedScope, EditorClasses.InheritedValue,
        ];

    /// <summary>Every other class of <see cref="EditorClasses"/> with the key the palette's style for it reads.</summary>
    internal static readonly Painted[] ByClass =
    [
        new([EditorClasses.RowDivider], EditorColors.RowDividerBrush, Carrier.Line),
        new([EditorClasses.PropertyHeading], EditorColors.AppPropertyHeadingBackgroundBrush, Carrier.Fill),
        new([EditorClasses.PropertyHeadingLabel], EditorColors.AppPropertyHeadingBrush, Carrier.Text),
        new([EditorClasses.SecondaryText], EditorColors.SecondaryTextBrush, Carrier.Text),
        new([EditorClasses.NewBadge], EditorColors.AccentBackgroundBrush, Carrier.Fill),
        new([EditorClasses.NewBadgeLabel], EditorColors.AccentBrush, Carrier.Text),
        new([EditorClasses.Link], EditorColors.LinkBrush, Carrier.Text),
        new([EditorClasses.Link, EditorClasses.Visited], EditorColors.VisitedBrush, Carrier.Text),
        new([EditorClasses.EnvVar], EditorColors.EnvVarBrush, Carrier.Text),
        new([EditorClasses.JsonKey], EditorColors.JsonKeyBrush, Carrier.Text),
        new([EditorClasses.JsonString], EditorColors.JsonStringBrush, Carrier.Text),
        new([EditorClasses.JsonNumber], EditorColors.JsonNumberBrush, Carrier.Text),
        new([EditorClasses.JsonKeyword], EditorColors.JsonKeywordBrush, Carrier.Text),
        new([EditorClasses.SeverityCritical], EditorColors.AppSeverityCriticalBrush, Carrier.Text),
        new([EditorClasses.SeverityCaution], EditorColors.AppSeverityCautionBrush, Carrier.Text),
        new([EditorClasses.SeverityInfo], EditorColors.AppSeverityInfoBrush, Carrier.Text),
        new([EditorClasses.SeverityNeutral], EditorColors.AppSeverityNeutralBrush, Carrier.Text),
        new([EditorClasses.DangerBanner, EditorClasses.SeverityCritical], EditorColors.AppSeverityCriticalBrush, Carrier.Line),
        new([EditorClasses.DangerBanner, EditorClasses.SeverityCaution], EditorColors.AppSeverityCautionBrush, Carrier.Line),
        new([EditorClasses.DangerBanner, EditorClasses.SeverityInfo], EditorColors.AppSeverityInfoBrush, Carrier.Line),
        new([EditorClasses.DangerBanner, EditorClasses.SeverityNeutral], EditorColors.AppSeverityNeutralBrush, Carrier.Line),
        new([EditorClasses.StatusEnabled], EditorColors.BoolEnabled, Carrier.Text),
        new([EditorClasses.StatusDisabled], EditorColors.BoolDisabled, Carrier.Text),
        new([EditorClasses.StatusUnset], EditorColors.BoolUnset, Carrier.Text),
        new([EditorClasses.ScopeBadge], EditorColors.ScopeBadgeBrush, Carrier.Fill),
        new([EditorClasses.ScopeBadgeLabel], EditorColors.ScopeBadgeTextBrush, Carrier.Text),
    ];

    /// <summary>
    /// Puts <paramref name="theme"/> in <paramref name="application"/>'s styles: under Semi the bundle stays, and under
    /// Fluent it is taken out and Fluent's theme and <c>Editors.axaml</c> are added in its place.
    /// </summary>
    internal static void Use(Application application, HostTheme theme)
    {
        StyleInclude bundle = Assert.Single(
            application.Styles.OfType<StyleInclude>(), include => include.Source == new Uri(BundleUri));
        if (theme == HostTheme.Semi)
        {
            return;
        }

        Assert.True(application.Styles.Remove(bundle));
        application.Styles.Add(new FluentTheme());
        application.Styles.Add(Include(EditorsUri));
    }

    /// <summary>
    /// The same for a test that shows a data grid: its own theme beside Fluent's, which a host on Fluent includes itself
    /// and the bundle brings under Semi.
    /// </summary>
    internal static void UseWithAGrid(Application application, HostTheme theme)
    {
        Use(application, theme);
        if (theme == HostTheme.Fluent)
        {
            application.Styles.Add(Include("avares://Avalonia.Controls.DataGrid/Themes/Fluent.xaml"));
        }
    }

    /// <summary>Takes the bundle out of <paramref name="application"/>'s styles and adds nothing in its place.</summary>
    internal static void TakeOutEveryTheme(Application application)
    {
        StyleInclude bundle = Assert.Single(
            application.Styles.OfType<StyleInclude>(), include => include.Source == new Uri(BundleUri));
        Assert.True(application.Styles.Remove(bundle));
        Assert.Empty(application.Styles);
    }

    internal static StyleInclude Include(string uri)
    {
        Uri source = new(uri);
        return new StyleInclude(source) { Source = source };
    }

    /// <summary>The palette's dictionary, loaded on its own from the package.</summary>
    internal static ResourceDictionary Dictionary()
    {
        Styles palette = Assert.IsType<Styles>(Include(PaletteUri).Loaded);
        return Assert.IsType<ResourceDictionary>(palette.Resources);
    }

    /// <summary>The dictionary of <paramref name="palette"/>'s that <paramref name="variant"/> reads: Light's, Dark's, or Default's.</summary>
    internal static ResourceDictionary ThemeOf(ResourceDictionary palette, ThemeVariant variant)
    {
        ThemeVariant? read = variant;
        while (read is not null && read != ThemeVariant.Light && read != ThemeVariant.Dark)
        {
            read = read.InheritVariant;
        }

        return Assert.IsType<ResourceDictionary>(palette.ThemeDictionaries[read ?? ThemeVariant.Default]);
    }

    /// <summary>The colour <paramref name="palette"/> gives <paramref name="key"/> in <paramref name="variant"/>.</summary>
    internal static Color ColourIn(ResourceDictionary palette, ThemeVariant variant, string key)
    {
        Assert.True(ThemeOf(palette, variant).TryGetValue(key, out object? value), $"The palette does not declare {key} for {variant}.");
        return ColourOf(value, $"{key} for {variant}");
    }

    /// <summary>
    /// The colour <paramref name="paint"/> draws, or null where it is no solid brush. The brush's own opacity is taken into
    /// the colour's, since a theme fades a disabled control's text by that alone.
    /// </summary>
    internal static Color? Drawn(object? paint) => paint is ISolidColorBrush solid
        ? Color.FromArgb((byte)Math.Round(solid.Color.A * solid.Opacity), solid.Color.R, solid.Color.G, solid.Color.B)
        : null;

    /// <summary>What <paramref name="paint"/> draws, as a failure names it.</summary>
    internal static string Describe(object? paint) => Drawn(paint)?.ToString() ?? paint?.ToString() ?? "nothing";

    /// <summary><see cref="Drawn"/>, failing where it has none.</summary>
    internal static Color ColourOf(object? value, string what)
    {
        Color? drawn = Drawn(value);
        Assert.True(drawn is not null, $"{what} is {Describe(value)}, not a solid colour.");
        return drawn.Value;
    }

    /// <summary>A control that carries <paramref name="painted"/>'s classes and nothing else.</summary>
    internal static Control CarrierOf(Painted painted)
    {
        Control carrier = painted.Carrier == Carrier.Text
            ? new TextBlock { Text = painted.Name }
            : new Border { Width = 20, Height = 20, BorderThickness = new Thickness(1) };
        carrier.Classes.AddRange(painted.Classes);
        return carrier;
    }

    /// <summary>The property <paramref name="carrier"/>'s style sets.</summary>
    internal static AvaloniaProperty PropertyOf(Carrier carrier) => carrier switch
    {
        Carrier.Text => TextElement.ForegroundProperty,
        Carrier.Fill => Border.BackgroundProperty,
        Carrier.Line => Border.BorderBrushProperty,
        var _ => throw new ArgumentOutOfRangeException(nameof(carrier), carrier, null),
    };

    /// <summary>What <paramref name="control"/> shows of the property <paramref name="carrier"/> names.</summary>
    internal static object? PaintOf(Control control, Carrier carrier) => carrier switch
    {
        Carrier.Text => ((TextBlock)control).Foreground,
        Carrier.Fill => ((Border)control).Background,
        Carrier.Line => ((Border)control).BorderBrush,
        var _ => throw new ArgumentOutOfRangeException(nameof(carrier), carrier, null),
    };

    /// <summary>
    /// A host's colour for <paramref name="key"/> in <paramref name="variant"/>: one for each key and theme, none of them
    /// the palette's.
    /// </summary>
    internal static Color HostColour(string key, ThemeVariant variant)
    {
        int index = Array.FindIndex(Declared, colour => colour.Key == key);
        Assert.True(index >= 0, $"{key} is not one of the palette's keys.");
        byte theme = variant == ThemeVariant.Dark ? (byte)0xD1 : (byte)0x2E;
        return Color.FromRgb((byte)(0x40 + index), theme, 0x5A);
    }

    /// <summary>The contrast ratio of two opaque colours, as WCAG 2 defines it.</summary>
    internal static double Contrast(Color first, Color second)
    {
        double one = Luminance(first);
        double other = Luminance(second);
        return (Math.Max(one, other) + 0.05) / (Math.Min(one, other) + 0.05);
    }

    /// <summary><paramref name="top"/> laid over the opaque <paramref name="ground"/>, as it is drawn.</summary>
    internal static Color Over(Color top, Color ground)
    {
        Assert.True(ground.A == 0xFF, $"{ground} is not opaque, so nothing laid over it has one colour.");
        double alpha = top.A / 255.0;
        return Color.FromRgb(Mix(top.R, ground.R), Mix(top.G, ground.G), Mix(top.B, ground.B));

        byte Mix(byte over, byte under) => (byte)Math.Round((alpha * over) + ((1 - alpha) * under));
    }

    private static double Luminance(Color colour)
    {
        return (0.2126 * Linear(colour.R)) + (0.7152 * Linear(colour.G)) + (0.0722 * Linear(colour.B));
    }

    private static double Linear(byte channel)
    {
        double share = channel / 255.0;
        return share <= 0.04045 ? share / 12.92 : Math.Pow((share + 0.055) / 1.055, 2.4);
    }
}
