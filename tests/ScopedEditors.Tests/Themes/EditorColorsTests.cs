using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Converters;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Themes;

/// <summary>
/// The palette, <c>Themes/EditorColors.axaml</c> (<c>plans/00010</c>, decisions 3 and 4): every colour key declared for
/// Light, Dark and Default with the plan's values, and nothing else but the converter's instance; each read against
/// Semi's and Fluent's windows at its threshold; each class's style setting its property from its key and nothing else,
/// following a change of theme while shown; and a host's key winning over the palette's.
/// </summary>
/// <remarks>
/// <para>
/// Every dispatch builds a fresh <c>HeadlessTestApp</c>, whose one style is the bundle, so a test that puts Fluent in its
/// place or declares a host's key changes nothing another test sees.
/// </para>
/// <para>
/// ⚠ <b>A host's style for a class is held on the package's own parts</b>, in <c>PropertyEditorWrapperColourTests</c> and
/// <c>JsonHighlightBlockTests</c>, not on the controls here. On a control this class builds, which nothing colours but
/// the palette's styles, a host's style added after them wins whatever they hold, so the test would hold nothing; on a
/// part it fails when the part takes its colour other than by its class, as each part of the row did before
/// <c>plans/00010</c>.
/// </para>
/// </remarks>
public sealed class EditorColorsTests
{
    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    /// <summary>Each theme with each variant its window is read in.</summary>
    public static TheoryData<HostTheme, string> Grounds => new()
    {
        { HostTheme.Semi, "Light" },
        { HostTheme.Semi, "Dark" },
        { HostTheme.Fluent, "Light" },
        { HostTheme.Fluent, "Dark" },
    };

    // -----------------------------------------------------------------------
    // What the palette declares
    // -----------------------------------------------------------------------

    [Fact]
    public Task The_palette_declares_each_colour_key_for_Light_Dark_and_Default_and_nothing_else_but_the_converter_outside_them() =>
        Session.Dispatch(() =>
        {
            ResourceDictionary palette = Palette.Dictionary();
            string[] colourKeys = [.. Constants(typeof(EditorColors)).Where(key => key != EditorColors.EnvVarNameToBrush).Order(StringComparer.Ordinal)];

            Assert.Equal(
                ["Dark", "Default", "Light"],
                palette.ThemeDictionaries.Keys.Select(variant => variant.Key.ToString()).Order(StringComparer.Ordinal));
            foreach (ThemeVariant variant in (ThemeVariant[])[ThemeVariant.Light, ThemeVariant.Dark, ThemeVariant.Default])
            {
                ResourceDictionary theme = Assert.IsType<ResourceDictionary>(palette.ThemeDictionaries[variant]);
                string[] declared = [.. theme.Keys.Select(key => Assert.IsType<string>(key)).Order(StringComparer.Ordinal)];
                Assert.True(
                    declared.SequenceEqual(colourKeys),
                    $"The palette's {variant} dictionary declares {string.Join(", ", declared)}, where EditorColors' colour "
                    + $"constants are {string.Join(", ", colourKeys)}.");
                Assert.Empty(theme.MergedDictionaries);
                foreach (string key in declared)
                {
                    _ = Palette.ColourOf(theme[key], $"{key} for {variant}");
                }
            }

            object flat = Assert.Single(palette.Keys);
            Assert.Equal(EditorColors.EnvVarNameToBrush, flat);
            Assert.IsType<EnvVarNameToBrushConverter>(palette[EditorColors.EnvVarNameToBrush]);
            Assert.Empty(palette.MergedDictionaries);

            Assert.Equal(colourKeys, Palette.Declared.Select(colour => colour.Key).Order(StringComparer.Ordinal));
            Assert.Equal(
                colourKeys,
                Palette.Readings.SelectMany(reading => reading.Fill is null ? new[] { reading.Key } : new[] { reading.Key, reading.Fill })
                       .Distinct()
                       .Order(StringComparer.Ordinal));
        }, CancellationToken.None);

    [Fact]
    public Task Each_key_takes_the_plan_s_value_in_Light_and_Dark_and_the_Light_one_in_Default() => Session.Dispatch(() =>
    {
        ResourceDictionary palette = Palette.Dictionary();
        List<string> wrong = [];

        foreach (Palette.Colour colour in Palette.Declared)
        {
            Expect(ThemeVariant.Light, colour.Light);
            Expect(ThemeVariant.Dark, colour.Dark);
            Expect(ThemeVariant.Default, colour.Light);

            void Expect(ThemeVariant variant, string value)
            {
                Color declared = Palette.ColourIn(palette, variant, colour.Key);
                if (declared != Color.Parse(value))
                {
                    wrong.Add($"{colour.Key} for {variant} is {declared}, where the plan's is {value}");
                }
            }
        }

        Assert.True(wrong.Count == 0, "The palette's values are not the plan's:\n  " + string.Join("\n  ", wrong));
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // What each reads against
    // -----------------------------------------------------------------------

    /// <summary>
    /// Each key, as the application finds it, reads against the window's own background under that theme at its
    /// threshold, and each label against its fill laid over the window; a translucent colour is read as it is drawn.
    /// </summary>
    [Theory]
    [MemberData(nameof(Grounds))]
    public Task Each_colour_reads_against_the_window_of_each_theme_at_its_threshold(HostTheme theme, string variantName) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            ThemeVariant variant = variantName == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
            application.RequestedThemeVariant = variant;
            Window window = new() { Width = 200, Height = 100 };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                Assert.Equal(variant, window.ActualThemeVariant);
                Color ground = Palette.ColourOf(window.Background, $"{theme}'s window in {variant}");
                List<string> below = [];

                foreach (Palette.Reading reading in Palette.Readings)
                {
                    Color behind = reading.Fill is null ? ground : Palette.Over(Found(window, reading.Fill), ground);
                    Color drawn = Palette.Over(Found(window, reading.Key), behind);
                    double contrast = Palette.Contrast(drawn, behind);
                    if (contrast < reading.Needed)
                    {
                        below.Add($"{reading.Key}, drawn {drawn} on {reading.Fill ?? "the window"}'s {behind}, reads "
                                  + $"{contrast:0.00}:1, below {reading.Needed}:1");
                    }
                }

                Assert.True(
                    below.Count == 0,
                    $"Under {theme} in {variant}, on a window of {ground}:\n  " + string.Join("\n  ", below));
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // The classes
    // -----------------------------------------------------------------------

    /// <summary>
    /// Each class is in a row of <see cref="Palette.ByClass"/>, or is one of <see cref="Palette.NamesOfParts"/>, which colour
    /// nothing, and in no row then; and the palette has a style for each row and no other.
    /// </summary>
    [Fact]
    public Task Every_class_of_EditorClasses_has_a_row_or_only_names_a_part_and_the_palette_has_a_style_for_each_row_and_no_other() =>
        Session.Dispatch(() =>
        {
            Assert.Equal(
                Constants(typeof(EditorClasses)).Order(StringComparer.Ordinal),
                Palette.ByClass.SelectMany(painted => painted.Classes)
                       .Distinct()
                       .Concat(Palette.NamesOfParts)
                       .Order(StringComparer.Ordinal));

            Styles palette = Assert.IsType<Styles>(Palette.Include(Palette.PaletteUri).Loaded);
            string?[] selectors = [.. palette.OfType<Style>().Select(style => style.Selector?.ToString()).Order(StringComparer.Ordinal)];
            Assert.Equal(palette.Count, selectors.Length);
            Assert.Equal(Palette.ByClass.Select(painted => painted.Name).Order(StringComparer.Ordinal), selectors);
        }, CancellationToken.None);

    /// <summary>
    /// Each style of the palette sets its row's property and nothing else: one setter, and no style or animation inside
    /// it. A second setter would colour what the plan leaves to the theme, where every test that reads a row's own
    /// property would pass over it.
    /// </summary>
    [Fact]
    public Task Each_style_of_the_palette_sets_its_row_s_property_and_nothing_else() =>
        Session.Dispatch(() =>
        {
            Styles palette = Assert.IsType<Styles>(Palette.Include(Palette.PaletteUri).Loaded);
            Style[] styles = [.. palette.OfType<Style>()];
            Assert.NotEmpty(styles);
            Assert.Equal(Palette.ByClass.Length, styles.Length);

            List<string> wrong = [];
            foreach (Palette.Painted painted in Palette.ByClass)
            {
                Style style = Assert.Single(styles, candidate => candidate.Selector?.ToString() == painted.Name);
                AvaloniaProperty wanted = Palette.PropertyOf(painted.Carrier);
                if (style.Setters is not [Setter { Property: { } property }] || property != wanted)
                {
                    string set = style.Setters.Count == 0
                        ? "nothing"
                        : string.Join(", ", style.Setters.Select(setter => setter is Setter { Property: { } named } ? Named(named) : setter.GetType().Name));
                    wrong.Add($"{painted.Name} sets {set}, where its row sets {Named(wanted)} alone");
                }

                if (style.Children.Count != 0 || style.Animations.Count != 0)
                {
                    wrong.Add($"{painted.Name} holds {style.Children.Count} styles and {style.Animations.Count} animations, where it holds none");
                }
            }

            Assert.True(wrong.Count == 0, "Of the palette's styles:\n  " + string.Join("\n  ", wrong));
        }, CancellationToken.None);

    /// <summary>
    /// A control carrying each row's classes takes the row's key, as the palette declares it, for each theme it is taken
    /// through while shown, a variant that inherits neither Light nor Dark reading the Default dictionary.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_class_sets_its_property_from_its_key_and_follows_a_change_of_theme_while_shown(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            ResourceDictionary palette = Palette.Dictionary();

            FollowEachChange(application, theme, (painted, variant) => Palette.ColourIn(palette, variant, painted.Key));
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // A host's colours
    // -----------------------------------------------------------------------

    /// <summary>
    /// A key the host declares among its application's resources, with one colour for every theme, is what each class
    /// takes, whatever the theme.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_host_s_key_declared_once_wins_over_the_palette_s_in_every_theme(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            ResourceDictionary palette = Palette.Dictionary();
            foreach (Palette.Painted painted in Palette.ByClass)
            {
                Color host = Palette.HostColour(painted.Key, ThemeVariant.Light);
                Assert.All(Palette.Changes, variant => Assert.NotEqual(Palette.ColourIn(palette, variant, painted.Key), host));
                application.Resources[painted.Key] = new SolidColorBrush(host);
            }

            FollowEachChange(application, theme, (painted, _) => Palette.HostColour(painted.Key, ThemeVariant.Light));
        }, CancellationToken.None);

    /// <summary>
    /// Keys the host declares in its own Light and Dark dictionaries are what each class takes in each, following a
    /// change of theme while shown.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_host_s_key_declared_for_each_theme_wins_over_the_palette_s_in_that_theme(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            foreach (ThemeVariant variant in (ThemeVariant[])[ThemeVariant.Light, ThemeVariant.Dark])
            {
                ResourceDictionary host = new();
                foreach (Palette.Painted painted in Palette.ByClass)
                {
                    host[painted.Key] = new SolidColorBrush(Palette.HostColour(painted.Key, variant));
                }

                application.Resources.ThemeDictionaries[variant] = host;
            }

            FollowEachChange(
                application,
                theme,
                (painted, variant) => Palette.HostColour(painted.Key, variant),
                [ThemeVariant.Light, ThemeVariant.Dark, ThemeVariant.Light]);
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>A property as markup names it, by its owner and its name.</summary>
    private static string Named(AvaloniaProperty property) => $"{property.OwnerType.Name}.{property.Name}";

    /// <summary>The values of <paramref name="type"/>'s public string constants.</summary>
    internal static IEnumerable<string> Constants(Type type) =>
        type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!);

    /// <summary>The colour <paramref name="window"/> finds for <paramref name="key"/> in its theme.</summary>
    private static Color Found(Window window, string key)
    {
        Assert.True(
            window.TryFindResource(key, window.ActualThemeVariant, out object? value),
            $"{key} is not found from a window in {window.ActualThemeVariant}.");
        return Palette.ColourOf(value, $"{key} in {window.ActualThemeVariant}");
    }

    /// <summary>
    /// Shows a control carrying each row's classes, takes the application through <paramref name="changes"/>, the
    /// palette's by default, and asserts after each that every control shows what <paramref name="expected"/> gives its row.
    /// </summary>
    private static void FollowEachChange(
        Application application,
        HostTheme theme,
        Func<Palette.Painted, ThemeVariant, Color> expected,
        ThemeVariant[]? changes = null)
    {
        application.RequestedThemeVariant = ThemeVariant.Light;
        Control[] carriers = [.. Palette.ByClass.Select(Palette.CarrierOf)];
        StackPanel panel = new();
        panel.Children.AddRange(carriers);
        Window window = new() { Width = 400, Height = 800, Content = panel };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            List<string> wrong = [];
            foreach (ThemeVariant variant in changes ?? Palette.Changes)
            {
                application.RequestedThemeVariant = variant;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(variant, window.ActualThemeVariant);

                for (int index = 0; index < carriers.Length; index++)
                {
                    Palette.Painted painted = Palette.ByClass[index];
                    object? paint = Palette.PaintOf(carriers[index], painted.Carrier);
                    Color wanted = expected(painted, variant);
                    if (Palette.Drawn(paint) != wanted)
                    {
                        wrong.Add($"{painted.Name}'s {painted.Carrier} in {variant} is {Palette.Describe(paint)}, "
                                  + $"where {painted.Key} is {wanted}");
                    }
                }
            }

            Assert.True(wrong.Count == 0, $"Under {theme}:\n  " + string.Join("\n  ", wrong));
        }
        finally
        {
            window.Close();
        }
    }
}
