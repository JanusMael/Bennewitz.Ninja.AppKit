using System.Collections.Concurrent;
using System.Reflection;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Logging;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;
using Semi.Avalonia;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Themes;

/// <summary>
/// <c>Themes/Editors.axaml</c> (<c>plans/00010</c>, decisions 2 and 8): through the bundle or alone, in an
/// application's styles or a window's, it brings the palette and the names, and its root learns the owner it joined
/// and that it has none once taken out; a host's compiled include of it calls the public method that builds it, and
/// the bundle includes no other file of the package's; built, it sets the words' report before its files read a word.
/// </summary>
/// <remarks>
/// <para>
/// Every dispatch builds a fresh <c>HeadlessTestApp</c>, whose one style is the bundle, so a test that takes the bundle
/// out of its application changes nothing another test sees.
/// </para>
/// <para>
/// The resolver, the report, the keys already reported and Avalonia's log sink are static, so each test starts from
/// the defaults and <see cref="Dispose"/> puts them back; the assembly runs one test at a time
/// (<c>Parallelization.cs</c>). The application a dispatch builds sets the report through its own bundle, so a test of
/// the report clears it again inside the dispatch, before it builds the file.
/// </para>
/// </remarks>
public sealed class EditorsThemeTests : IDisposable
{
    private const string EditorsUri = "avares://ScopedEditors.AvaloniaUI/Themes/Editors.axaml";
    private const string BundleUri = "avares://ScopedEditors.AvaloniaUI/Themes/SemiBundle.axaml";

    /// <summary>One of the palette's flat keys, and one of its pair declared for each theme variant.</summary>
    private static readonly string[] PaletteKeys = ["LE.LinkBrush", "LE.AccentBrush"];

    /// <summary>The words the theme files read, in the order <c>AccessibilityNames.axaml</c> reads them.</summary>
    private static readonly string[] WordsRead =
    [
        nameof(WrapperStrings.LabelSpinnerIncrease),
        nameof(WrapperStrings.LabelSpinnerDecrease),
        nameof(WrapperStrings.LabelExpandCollapse),
    ];

    /// <summary>Their defaults, in the same order, as <c>WrapperStringsTests.Declared</c> holds them.</summary>
    private static readonly string[] Defaults = ["Increase value", "Decrease value", "Expand or collapse"];

    private readonly ILogSink? _sink = Logger.Sink;

    public EditorsThemeTests()
    {
        WrapperStrings.ResetForTesting();
    }

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public void Dispose()
    {
        WrapperStrings.ResetForTesting();
        Logger.Sink = _sink;
    }

    // -----------------------------------------------------------------------
    // Where it joins
    // -----------------------------------------------------------------------

    [Fact]
    public Task Through_the_bundle_it_brings_the_palette_and_the_names_and_its_root_learns_the_application()
    {
        return Session.Dispatch(() =>
        {
            Application application = Application.Current!;

            EditorsStyles editors = Assert.Single(EditorsIn(application.Styles));
            Assert.Same(application, editors.Owner);
            AssertBringsThePalette(application);
            AssertNamesTheSpinnerIn(new Window());
        }, CancellationToken.None);
    }

    [Fact]
    public Task Alone_it_brings_the_palette_and_the_names_and_its_root_learns_the_application()
    {
        return Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            TakeOutTheBundle(application);
            StyleInclude include = Include(EditorsUri);

            application.Styles.Add(include);

            EditorsStyles editors = Assert.Single(EditorsIn(application.Styles));
            Assert.Same(application, editors.Owner);
            AssertBringsThePalette(application);
            AssertNamesTheSpinnerIn(new Window());
        }, CancellationToken.None);
    }

    /// <summary>
    /// Added to a window's styles, it brings the palette and the names to that window alone, and its root learns the
    /// window, and that it has none once taken out of the window's styles.
    /// </summary>
    [Fact]
    public Task In_a_window_s_styles_it_brings_that_window_the_palette_and_the_names_and_its_root_learns_the_window_until_taken_out()
    {
        return Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            TakeOutTheBundle(application);
            StyleInclude include = Include(EditorsUri);
            Window joined = new();
            Window other = new();

            joined.Styles.Add(include);

            try
            {
                EditorsStyles editors = Assert.Single(EditorsIn(joined.Styles));
                Assert.Same(joined, editors.Owner);
                Assert.Empty(EditorsIn(application.Styles));
                AssertBringsThePalette(joined);
                Assert.Equal((Defaults[0], Defaults[1]), SpinnerNames(joined));

                Assert.All(PaletteKeys, key => Assert.False(other.TryFindResource(key, ThemeVariant.Light, out _),
                    $"A window that does not include Editors.axaml finds {key}, so the palette above may not be the joined window's own."));
                (string? increase, string? decrease) = SpinnerNames(other);
                Assert.NotEqual(Defaults[0], increase);
                Assert.NotEqual(Defaults[1], decrease);

                Assert.True(joined.Styles.Remove(include));
                Assert.Null(editors.Owner);
            }
            finally
            {
                joined.Close();
                other.Close();
            }
        }, CancellationToken.None);
    }

    // -----------------------------------------------------------------------
    // How a host's own include builds it
    // -----------------------------------------------------------------------

    /// <summary>
    /// A host's include of the file, compiled in the host's own assembly, builds it through the <c>Build:</c> method the
    /// XAML compiler gives a file with no <c>x:Class</c>, on the package's public resources class: the host's compiler
    /// finds the method by its name and its visibility, and calls it. A file with an <c>x:Class</c> has no such method,
    /// and a host's compiled include of it fails that host's build (<c>AVLN2000</c>), which no test here would see, since
    /// each of their includes is compiled in the package or loaded at run time. The method returns the root, which
    /// decision 2 keeps internal, so it is in no host's API.
    /// </summary>
    [Fact]
    public void A_host_s_compiled_include_calls_a_public_Build_method_that_returns_the_internal_root()
    {
        Type? resources = typeof(EditorsStyles).Assembly.GetType("CompiledAvaloniaXaml.!AvaloniaResources");

        Assert.True(resources is { IsPublic: true },
            "The package has no public CompiledAvaloniaXaml.!AvaloniaResources, so no host's compiled include can build a file of it.");
        MethodInfo? build = resources.GetMethod("Build:/Themes/Editors.axaml", BindingFlags.Public | BindingFlags.Static);
        Assert.True(build is not null,
            "Editors.axaml has no public static Build: method, so a host's compiled include of it fails that host's build; an x:Class takes the method away.");
        Assert.Equal(typeof(EditorsStyles), build.ReturnType);
        Assert.False(typeof(EditorsStyles).IsPublic,
            "EditorsStyles is public, so it joins the package's API, where decision 2 keeps the root internal.");
    }

    /// <summary>
    /// The bundle includes <c>Editors.axaml</c> in place of the two files it brings, and no other file of the package's:
    /// of the sources <c>SemiBundle.axaml</c> names, the only one in the package's assembly, or relative to it, which
    /// names the package's assembly too, is <c>Editors.axaml</c>, named once.
    /// </summary>
    [Fact]
    public void The_bundle_includes_Editors_axaml_and_no_other_file_of_the_package_s()
    {
        PackageSources.SourceText bundle = Assert.Single(
            PackageSources.MarkupText(),
            file => string.Equals(file.Path, $"{PackageSources.Project}/Themes/SemiBundle.axaml", StringComparison.Ordinal));

        string[] packageFiles =
        [
            .. XDocument.Parse(bundle.Text).Root!.DescendantsAndSelf()
                .Attributes("Source")
                .Select(source => source.Value)
                .Where(source => source.StartsWith("avares://ScopedEditors.AvaloniaUI/", StringComparison.Ordinal)
                                 || !source.Contains("://", StringComparison.Ordinal)),
        ];

        Assert.Equal([EditorsUri], packageFiles);
    }

    // -----------------------------------------------------------------------
    // The words' report
    // -----------------------------------------------------------------------

    /// <summary>
    /// Under a resolver that throws for one word the theme files read, gives null for the next and blank text for the
    /// third, each is given its default and reported once, as one Warning through Avalonia's logger. No report was set
    /// when the file was built, and a failure while none is set is not remembered, so the three lines show that the
    /// root set the report before <c>AccessibilityNames.axaml</c> read its first word.
    /// </summary>
    [Fact]
    public Task Under_a_resolver_that_fails_each_word_the_theme_files_read_is_its_default_and_reported_once_as_a_Warning_through_Avalonia_s_logger()
    {
        return Session.Dispatch(() =>
        {
            WrapperStrings.ResetForTesting();
            WrapperStrings.Resolver = Failing;
            CapturingSink sink = new();
            Logger.Sink = sink;

            IStyle built = Include(EditorsUri).Loaded;

            Assert.Equal(Defaults, NamesGiven(built));
            Action<string, string, Exception?> package = EditorsStyles.WriteFallbackLine;
            Assert.Equal(package, WrapperStrings.ReportFallback);
            Assert.Equal(
                [
                    (LogEventLevel.Warning, LogArea.Control, "[Editor.Strings] key={Key} reason={Reason}", "LabelSpinnerIncrease threw"),
                    (LogEventLevel.Warning, LogArea.Control, "[Editor.Strings] key={Key} reason={Reason}", "LabelSpinnerDecrease gaveNull"),
                    (LogEventLevel.Warning, LogArea.Control, "[Editor.Strings] key={Key} reason={Reason}", "LabelExpandCollapse gaveBlank"),
                ],
                sink.About(WordsRead));
        }, CancellationToken.None);
    }

    /// <summary>
    /// Under a resolver that translates every key, each word the theme files read is the host's, and nothing is
    /// reported: the walk over the names the files give reads what the resolver gave.
    /// </summary>
    [Fact]
    public Task Under_a_resolver_that_translates_each_word_the_theme_files_read_is_the_host_s_and_nothing_is_reported()
    {
        return Session.Dispatch(() =>
        {
            WrapperStrings.ResetForTesting();
            WrapperStrings.Resolver = key => $"‹{key}›";
            CapturingSink sink = new();
            Logger.Sink = sink;

            IStyle built = Include(EditorsUri).Loaded;

            Assert.Equal(WordsRead.Select(key => $"‹{key}›"), NamesGiven(built));
            Assert.Empty(sink.About(WordsRead));
        }, CancellationToken.None);
    }

    /// <summary>
    /// A report the host set before the file is built is kept: it is given each failure, and Avalonia's logger none.
    /// </summary>
    [Fact]
    public Task A_report_the_host_set_before_it_is_built_is_kept_and_given_each_failure_and_Avalonia_s_logger_none()
    {
        return Session.Dispatch(() =>
        {
            WrapperStrings.ResetForTesting();
            List<(string Key, string Reason)> reports = [];
            Action<string, string, Exception?> host = (key, reason, _) => reports.Add((key, reason));
            WrapperStrings.ReportFallback = host;
            WrapperStrings.Resolver = Failing;
            CapturingSink sink = new();
            Logger.Sink = sink;

            IStyle built = Include(EditorsUri).Loaded;

            Assert.Same(host, WrapperStrings.ReportFallback);
            Assert.Equal(
                [
                    (nameof(WrapperStrings.LabelSpinnerIncrease), "threw"),
                    (nameof(WrapperStrings.LabelSpinnerDecrease), "gaveNull"),
                    (nameof(WrapperStrings.LabelExpandCollapse), "gaveBlank"),
                ],
                reports);
            Assert.Empty(sink.About(WordsRead));
            Assert.Equal(Defaults, NamesGiven(built));
        }, CancellationToken.None);
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>Throws for the first word the theme files read, gives null for the second, blank for the third.</summary>
    private static string Failing(string key) => key switch
    {
        nameof(WrapperStrings.LabelSpinnerIncrease) => throw new InvalidOperationException("The host's resolver failed."),
        nameof(WrapperStrings.LabelSpinnerDecrease) => null!,
        nameof(WrapperStrings.LabelExpandCollapse) => " ",
        var _ => key,
    };

    private static StyleInclude Include(string uri)
    {
        Uri source = new(uri);
        return new StyleInclude(source) { Source = source };
    }

    /// <summary>
    /// Takes the bundle out of the application's styles and puts Semi's theme in its place, so a control is templated
    /// as under the bundle with nothing of the package's; the bundle's root, taken out, has no owner.
    /// </summary>
    private static void TakeOutTheBundle(Application application)
    {
        StyleInclude bundle = Assert.Single(application.Styles.OfType<StyleInclude>(), include => include.Source == new Uri(BundleUri));
        EditorsStyles bundled = Assert.Single(EditorsIn([bundle]));
        Assert.Same(application, bundled.Owner);

        Assert.True(application.Styles.Remove(bundle));
        application.Styles.Add(new SemiTheme());

        Assert.Null(bundled.Owner);
        Assert.Empty(EditorsIn(application.Styles));
        Assert.All(PaletteKeys, key => Assert.False(application.TryFindResource(key, ThemeVariant.Light, out _),
            $"With the bundle taken out the application still finds {key}, so a test that includes Editors.axaml alone cannot tell whether the palette came with it."));
    }

    /// <summary>The roots of every <c>Editors.axaml</c> the styles hold, through includes and nested styles.</summary>
    private static IEnumerable<EditorsStyles> EditorsIn(IEnumerable<IStyle> styles) =>
        styles.SelectMany(style => style switch
        {
            EditorsStyles editors => [editors],
            StyleInclude include => EditorsIn([include.Loaded]),
            Styles nested => EditorsIn(nested),
            var _ => Enumerable.Empty<EditorsStyles>(),
        });

    /// <summary>Every automation name a style under the root sets as text, in the order its files set them.</summary>
    private static IEnumerable<string> NamesGiven(IStyle root) => root switch
    {
        StyleInclude include => NamesGiven(include.Loaded),
        Styles styles => styles.SelectMany(NamesGiven),
        Style style => style.Setters.OfType<Setter>()
                            .Where(setter => setter.Property == AutomationProperties.NameProperty)
                            .Select(setter => setter.Value)
                            .OfType<string>()
                            .Concat(style.Children.SelectMany(NamesGiven)),
        var _ => Enumerable.Empty<string>(),
    };

    private static void AssertBringsThePalette(IResourceHost host)
    {
        foreach (ThemeVariant variant in (ThemeVariant[])[ThemeVariant.Light, ThemeVariant.Dark])
        {
            foreach (string key in PaletteKeys)
            {
                Assert.True(host.TryFindResource(key, variant, out object? brush) && brush is ISolidColorBrush,
                    $"{key} is not found as a brush under {variant}, so the palette did not come with Editors.axaml.");
            }
        }
    }

    private static void AssertNamesTheSpinnerIn(Window window)
    {
        try
        {
            Assert.Equal((Defaults[0], Defaults[1]), SpinnerNames(window));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// Shows a templated <see cref="NumericUpDown"/> in the window and gives what its two spinner buttons announce,
    /// the names <c>AccessibilityNames.axaml</c> gives them where it reaches them.
    /// </summary>
    private static (string? Increase, string? Decrease) SpinnerNames(Window window)
    {
        NumericUpDown numeric = new() { Value = 1, Width = 200 };
        window.Width = 400;
        window.Height = 200;
        window.Content = numeric;
        window.Show();

        ButtonSpinner spinner = Assert.Single(numeric.GetVisualDescendants().OfType<ButtonSpinner>());
        return (PartName(spinner, "PART_IncreaseButton"), PartName(spinner, "PART_DecreaseButton"));
    }

    private static string? PartName(ButtonSpinner spinner, string part)
    {
        RepeatButton button = Assert.Single(
            spinner.GetVisualDescendants().OfType<RepeatButton>(),
            candidate => string.Equals(candidate.Name, part, StringComparison.Ordinal));
        return ControlAutomationPeer.CreatePeerForElement(button).GetName();
    }

    /// <summary>Takes every line Avalonia's logger is given.</summary>
    private sealed class CapturingSink : ILogSink
    {
        private readonly ConcurrentQueue<(LogEventLevel Level, string Area, string Template, object?[] Values)> _lines = new();

        public bool IsEnabled(LogEventLevel level, string area) => true;

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) =>
            _lines.Enqueue((level, area, messageTemplate, []));

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) =>
            _lines.Enqueue((level, area, messageTemplate, propertyValues));

        /// <summary>Each line whose first value is one of the keys: its level, area, template and values, in order.</summary>
        internal (LogEventLevel Level, string Area, string Template, string Values)[] About(IReadOnlyCollection<string> keys) =>
        [
            .. _lines.Where(line => line.Values is [string key, ..] && keys.Contains(key))
                     .Select(line => (line.Level, line.Area, line.Template, string.Join(' ', line.Values))),
        ];
    }
}
