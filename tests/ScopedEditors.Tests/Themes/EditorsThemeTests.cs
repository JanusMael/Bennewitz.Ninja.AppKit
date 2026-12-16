using System.Reflection;
using System.Xml.Linq;
using Avalonia;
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
/// <c>Themes/Editors.axaml</c> (<c>plans/00010</c>, decisions 2, 8 and 9): through the bundle or alone, in an
/// application's styles or a window's, it brings the palette and starts the helper that gives the names, and its root
/// learns the owner it joined and that it has none once taken out; a host's compiled include of it calls the public
/// method that builds it, and the bundle includes no other file of the package's; built, it sets the words' report, to
/// which a word of the package's that fails goes.
/// </summary>
/// <remarks>
/// <para>
/// Every dispatch builds a fresh <c>HeadlessTestApp</c>, whose one style is the bundle, so a test that takes the bundle
/// out of its application changes nothing another test sees. The helper hears the whole process, so such a test takes
/// its handlers away too, and <see cref="Dispose"/> has it hear again.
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

    /// <summary>The package's words for the parts it names wherever they are, in the order <see cref="NamesIn"/> gives the names.</summary>
    private static readonly string[] Words =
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
        EditorParts.Register();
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
            TakeOutTheBundle(application);

            application.Styles.Add(Include(BundleUri));

            EditorsStyles editors = Assert.Single(EditorsIn(application.Styles));
            Assert.Same(application, editors.Owner);
            AssertBringsThePalette(application);
            Assert.Equal(Defaults, NamesIn(new Window()));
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
            Assert.Equal(Defaults, NamesIn(new Window()));
        }, CancellationToken.None);
    }

    /// <summary>
    /// Added to a window's styles, it brings the palette to that window alone and the names to every window, since the
    /// helper it starts hears the whole process, and its root learns the window, and that it has none once taken out of
    /// the window's styles.
    /// </summary>
    [Fact]
    public Task In_a_window_s_styles_it_brings_that_window_the_palette_and_every_window_the_names_and_its_root_learns_the_window_until_taken_out()
    {
        return Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            TakeOutTheBundle(application);
            StyleInclude include = Include(EditorsUri);
            Window joined = new();
            Window other = new();

            joined.Styles.Add(include);

            EditorsStyles editors = Assert.Single(EditorsIn(joined.Styles));
            Assert.Same(joined, editors.Owner);
            Assert.Empty(EditorsIn(application.Styles));
            AssertBringsThePalette(joined);
            Assert.All(PaletteKeys, key => Assert.False(other.TryFindResource(key, ThemeVariant.Light, out _),
                $"A window that does not include Editors.axaml finds {key}, so the palette above may not be the joined window's own."));
            Assert.Equal(Defaults, NamesIn(joined));
            Assert.Equal(Defaults, NamesIn(other));

            Assert.True(joined.Styles.Remove(include));
            Assert.Null(editors.Owner);
        }, CancellationToken.None);
    }

    // -----------------------------------------------------------------------
    // How a host's own include builds it
    // -----------------------------------------------------------------------

    /// <summary>
    /// A host's include of the file, or of the names' file, which keeps an address of its own, compiled in the host's own
    /// assembly, builds it through the <c>Build:</c> method the XAML compiler gives a file with no <c>x:Class</c>, on the
    /// package's public resources class: the host's compiler finds the method by its name and its visibility, and calls it.
    /// A file with an <c>x:Class</c> has no such method, and a host's compiled include of it fails that host's build
    /// (<c>AVLN2000</c>), which no test here would see, since each of their includes is compiled in the package or loaded
    /// at run time. The method returns the root, which decisions 2 and 9 keep internal, so it is in no host's API.
    /// </summary>
    [Theory]
    [InlineData("Editors.axaml", typeof(EditorsStyles))]
    [InlineData("AccessibilityNames.axaml", typeof(AccessibilityNamesStyles))]
    public void A_host_s_compiled_include_calls_a_public_Build_method_that_returns_the_internal_root(string file, Type root)
    {
        Type? resources = typeof(EditorsStyles).Assembly.GetType("CompiledAvaloniaXaml.!AvaloniaResources");

        Assert.True(resources is { IsPublic: true },
            "The package has no public CompiledAvaloniaXaml.!AvaloniaResources, so no host's compiled include can build a file of it.");
        MethodInfo? build = resources.GetMethod($"Build:/Themes/{file}", BindingFlags.Public | BindingFlags.Static);
        Assert.True(build is not null,
            $"{file} has no public static Build: method, so a host's compiled include of it fails that host's build; an x:Class takes the method away.");
        Assert.Equal(root, build.ReturnType);
        Assert.False(root.IsPublic,
            $"{root.Name} is public, so it joins the package's API, where the plan keeps the root internal.");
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
    /// Under a resolver that throws for one of the words the parts are named by, gives null for the next and blank text
    /// for the third, each part's name is its default, and each word is reported once, as one Warning through Avalonia's
    /// logger, though the parts of a second window read it again. No report was set when the file was built, and a failure
    /// while none is set is not remembered, so the three lines show that the root set the report.
    /// </summary>
    [Fact]
    public Task Under_a_resolver_that_fails_each_part_s_name_is_its_default_and_each_word_reported_once_as_a_Warning_through_Avalonia_s_logger()
    {
        return Session.Dispatch(() =>
        {
            WrapperStrings.ResetForTesting();
            WrapperStrings.Resolver = Failing;
            CapturingSink sink = new();
            Logger.Sink = sink;

            Assert.IsType<EditorsStyles>(Include(EditorsUri).Loaded);

            Assert.Equal(Defaults, NamesIn(new Window()));
            Assert.Equal(Defaults, NamesIn(new Window()));
            Action<string, string, Exception?> package = EditorsStyles.WriteFallbackLine;
            Assert.Equal(package, WrapperStrings.ReportFallback);
            Assert.Equal(
                [
                    (LogEventLevel.Warning, LogArea.Control, "[Editor.Strings] key={Key} reason={Reason}", "LabelSpinnerIncrease threw"),
                    (LogEventLevel.Warning, LogArea.Control, "[Editor.Strings] key={Key} reason={Reason}", "LabelSpinnerDecrease gaveNull"),
                    (LogEventLevel.Warning, LogArea.Control, "[Editor.Strings] key={Key} reason={Reason}", "LabelExpandCollapse gaveBlank"),
                ],
                sink.About(Words));
        }, CancellationToken.None);
    }

    /// <summary>
    /// Under a resolver that translates every key, each part's name is the host's word, though the resolver was set once the
    /// package's files had been built, and nothing is reported.
    /// </summary>
    [Fact]
    public Task Under_a_resolver_that_translates_each_part_s_name_is_the_host_s_word_and_nothing_is_reported()
    {
        return Session.Dispatch(() =>
        {
            WrapperStrings.ResetForTesting();
            WrapperStrings.Resolver = key => $"‹{key}›";
            CapturingSink sink = new();
            Logger.Sink = sink;

            Assert.Equal(Words.Select(key => $"‹{key}›"), NamesIn(new Window()));
            Assert.Empty(sink.About(Words));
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

            Assert.IsType<EditorsStyles>(Include(EditorsUri).Loaded);

            Assert.Equal(Defaults, NamesIn(new Window()));
            Assert.Same(host, WrapperStrings.ReportFallback);
            Assert.Equal(
                [
                    (nameof(WrapperStrings.LabelSpinnerIncrease), "threw"),
                    (nameof(WrapperStrings.LabelSpinnerDecrease), "gaveNull"),
                    (nameof(WrapperStrings.LabelExpandCollapse), "gaveBlank"),
                ],
                reports);
            Assert.Empty(sink.About(Words));
        }, CancellationToken.None);
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>Throws for the first of <see cref="Words"/>, gives null for the second, blank for the third.</summary>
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
    /// Takes the bundle out of the application's styles and the helper's handlers out of the process, and puts Semi's
    /// theme in the bundle's place, so a control is templated as under the bundle with nothing of the package's; the
    /// bundle's root, taken out, has no owner.
    /// </summary>
    private static void TakeOutTheBundle(Application application)
    {
        StyleInclude bundle = Assert.Single(application.Styles.OfType<StyleInclude>(), include => include.Source == new Uri(BundleUri));
        EditorsStyles bundled = Assert.Single(EditorsIn([bundle]));
        Assert.Same(application, bundled.Owner);

        Assert.True(application.Styles.Remove(bundle));
        application.Styles.Add(new SemiTheme());
        EditorParts.ResetForTests();

        Assert.Null(bundled.Owner);
        Assert.Empty(EditorsIn(application.Styles));
        Assert.Empty(NamesIn(new Window()).Intersect(Defaults));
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

    /// <summary>
    /// Shows a numeric box and a tree's item in the window and gives what the box's two spinner buttons and the item's
    /// chevron announce, in the order of <see cref="Words"/>.
    /// </summary>
    private static string?[] NamesIn(Window window)
    {
        StackPanel panel = new()
        {
            Children = { new NumericUpDown { Value = 1, Width = 200 }, new TreeView { Items = { new TreeViewItem { Header = "Node" } } } },
        };
        window.Width = 400;
        window.Height = 200;
        window.Content = panel;
        window.Show();
        try
        {
            return [Name("PART_IncreaseButton"), Name("PART_DecreaseButton"), Name("PART_ExpandCollapseChevron")];
        }
        finally
        {
            window.Close();
        }

        string? Name(string part) =>
            ShownContent.PeerName(Assert.Single(panel.GetVisualDescendants().OfType<Control>(), control => control.Name == part));
    }
}
