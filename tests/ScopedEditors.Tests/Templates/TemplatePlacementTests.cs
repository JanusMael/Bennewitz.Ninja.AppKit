using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Threading;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Templates;
using Semi.Avalonia;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Templates;

/// <summary>
/// Where <c>Themes/Editors.axaml</c> puts the package's data templates (<c>plans/00010</c>, decisions 2 and 6): at the
/// end of those of the application or the control whose styles it joins, once however many of its includes join them,
/// kept there as the owner's own change, and taken away when the last of them leaves; so a template a host declares in
/// that owner, wherever and whenever it does, or nearer the value, is found first. No owner is kept alive by it.
/// </summary>
/// <remarks>
/// <para>
/// A host declares its templates in its <c>App.axaml</c> before its styles or after them. These tests build no markup, so
/// each adds the host's templates to the application before the include or after it, which is the order that markup
/// gives (measured with a compiled <c>App.axaml</c> of each order, 2026-12-11, Avalonia 12.1.3).
/// </para>
/// <para>
/// Every dispatch builds a fresh <c>HeadlessTestApp</c>, whose one style is the bundle, so a test that takes it out or adds
/// to the application's templates changes nothing another test sees.
/// </para>
/// </remarks>
public sealed class TemplatePlacementTests
{
    private const string Why = "Runs shell commands unattended.";

    /// <summary>The package's templates, in the order they are found.</summary>
    private static readonly Type[] Package =
        [typeof(AppSeverityTemplate), typeof(DangerAssessmentTemplate), typeof(BooleanStatusTemplate), typeof(EditorScopeTemplate)];

    /// <summary>
    /// A value of each template's, what the package's shows for it, how a host declares a template of its own for that
    /// value alone, and another value of the same type, with what the package's shows for that.
    /// </summary>
    private sealed record Row(object Value, string Shown, Func<IDataTemplate> Host, object Other, string OtherShown);

    private static readonly Row[] Rows =
    [
        new(AppSeverity.Critical, "Border named 'Critical' [ '⊗' .SeverityGlyph.SeverityCritical ]",
            () => Hosts<AppSeverity>(severity => severity == AppSeverity.Critical),
            AppSeverity.Info, "Border named 'Info' [ '●' .SeverityGlyph.SeverityInfo ]"),
        new(new DangerAssessment(AppSeverity.Critical, IsDangerNow: true, Why), BannerOf("Critical", "⊗"),
            () => Hosts<DangerAssessment>(danger => danger.Severity == AppSeverity.Critical),
            new DangerAssessment(AppSeverity.Info, IsDangerNow: true, Why), BannerOf("Info", "●")),
        new(BooleanStatus.Enabled, "Panel named 'Enabled' [ 'Enabled' .BooleanStatus.StatusEnabled ]",
            () => Hosts<BooleanStatus>(status => status == BooleanStatus.Enabled),
            BooleanStatus.Unset, "Panel named 'Unset' [ 'Unset' .BooleanStatus.StatusUnset ]"),
        new(FakeEditorScope.User, "Border named 'USER' .ScopeBadge.Scope-user [ 'USER' .ScopeBadgeLabel ]",
            () => Hosts<IEditorScope>(scope => scope.Id == "user"),
            FakeEditorScope.Project, "Border named 'PROJECT' .ScopeBadge.Scope-project [ 'PROJECT' .ScopeBadgeLabel ]"),
    ];

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    // -----------------------------------------------------------------------
    // Whose templates they join
    // -----------------------------------------------------------------------

    [Fact]
    public Task Through_the_bundle_they_are_the_application_s_once() => Session.Dispatch(() =>
    {
        Assert.Equal(Package, TypesIn(Application.Current!));
        AssertShown("through the bundle", row => row.Shown);
    }, CancellationToken.None);

    /// <summary>
    /// Included alone on a theme of the host's own, and taken away again with the include: without them a value shows its
    /// own text, and included again they are back, once.
    /// </summary>
    [Fact]
    public Task Alone_they_are_the_application_s_once_and_leave_and_come_back_with_the_include() => Session.Dispatch(() =>
    {
        Application application = WithNothingOfThePackage();
        AssertShown("with nothing included", row => $"'{row.Value}'");
        StyleInclude include = Palette.Include(Palette.EditorsUri);

        for (int time = 1; time <= 2; time++)
        {
            application.Styles.Add(include);
            Assert.Equal(Package, TypesIn(application));
            AssertShown($"included, time {time}", row => row.Shown);

            Assert.True(application.Styles.Remove(include));
            Assert.Empty(application.DataTemplates);
            AssertShown($"taken out, time {time}", row => $"'{row.Value}'");
        }
    }, CancellationToken.None);

    /// <summary>
    /// Included twice in one owner, through the bundle and alone, they are there once, and stay until the last of the two
    /// is taken out, whichever goes first.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task Included_through_the_bundle_and_alone_they_are_there_once_until_the_last_of_the_two_is_taken_out(bool bundleFirst) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            StyleInclude bundle = Assert.Single(application.Styles.OfType<StyleInclude>());
            Assert.Equal(new Uri(Palette.BundleUri), bundle.Source);
            StyleInclude alone = Palette.Include(Palette.EditorsUri);
            IDataTemplate[] before = [.. application.DataTemplates];

            application.Styles.Add(alone);
            Assert.Equal(before, application.DataTemplates);

            (StyleInclude first, StyleInclude last) = bundleFirst ? (bundle, alone) : (alone, bundle);
            Assert.True(application.Styles.Remove(first));
            Assert.Equal(before, application.DataTemplates);
            application.DataTemplates.Add(Rows[0].Host());
            Assert.Equal(Package, TypesIn(application).TakeLast(Package.Length));

            Assert.True(application.Styles.Remove(last));
            Assert.Equal([typeof(FuncDataTemplate<AppSeverity>)], TypesIn(application));
        }, CancellationToken.None);

    /// <summary>
    /// In a window's styles they join that window's templates alone, after its own, and leave with the include. A value in
    /// the window then shows through them before a template the host declares further out, in its application
    /// (<c>plans/00010</c>, Limits).
    /// </summary>
    [Fact]
    public Task In_a_window_s_styles_they_are_that_window_s_alone_after_its_own_until_taken_out() => Session.Dispatch(() =>
    {
        Application application = WithNothingOfThePackage();
        application.DataTemplates.Add(new FuncDataTemplate<AppSeverity>((_, _) => new TextBlock { Text = "the application's" }));
        FuncDataTemplate<BooleanStatus> own = new((_, _) => new TextBlock { Text = "the window's" });
        StyleInclude include = Palette.Include(Palette.EditorsUri);
        ContentControl severity = new() { Content = AppSeverity.Critical };
        ContentControl status = new() { Content = BooleanStatus.Enabled };
        Window joined = new() { Width = 400, Height = 200, Content = new StackPanel { Children = { severity, status } } };
        joined.DataTemplates.Add(own);
        joined.Styles.Add(include);
        joined.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            Assert.Same(own, joined.DataTemplates[0]);
            Assert.Equal(Package, TypesIn(joined).Skip(1));
            Assert.Equal([typeof(FuncDataTemplate<AppSeverity>)], TypesIn(application));
            Assert.Equal(Rows[0].Shown, ShownContent.Describe(severity.Presenter?.Child));
            Assert.Equal("'the window's'", ShownContent.Describe(status.Presenter?.Child));
            Assert.Equal("'the application's'", ShownNow(AppSeverity.Critical));

            Assert.True(joined.Styles.Remove(include));
            Assert.Same(own, Assert.Single(joined.DataTemplates));
        }
        finally
        {
            joined.Close();
        }
    }, CancellationToken.None);

    /// <summary>
    /// The package holds no owner: a window that had them in its styles is collected once it has closed and nothing else
    /// holds it, where one the test holds, shown and closed the same way, is still there.
    /// </summary>
    /// <remarks>
    /// Each window is made and closed in a method of its own, since a local of the test's would hold it. The one the test
    /// holds shows that the reading can find a window alive.
    /// </remarks>
    [Fact]
    public Task A_window_that_had_them_is_collected_once_it_has_closed_and_nothing_else_holds_it() => Session.Dispatch(() =>
    {
        List<Window> held = [];
        WeakReference kept = ShownAndClosed(held.Add);
        WeakReference left = ShownAndClosed(_ => { });

        for (int round = 0; round < 3; round++)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        Assert.True(kept.IsAlive, "The window the test holds is read as collected, so the reading tells nothing.");
        Assert.False(left.IsAlive, "A window that had the package's templates is alive with nothing of the test's holding it.");
        GC.KeepAlive(held);
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // A host's own
    // -----------------------------------------------------------------------

    /// <summary>
    /// A host's template for a value shows it, and the package's the values it does not match, whether the host's is
    /// declared in the application before the include or after it.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task A_host_s_template_in_the_application_wins_declared_before_the_include_or_after_it(bool before) => Session.Dispatch(() =>
    {
        Application application = WithNothingOfThePackage();
        StyleInclude include = Palette.Include(Palette.EditorsUri);

        if (!before)
        {
            application.Styles.Add(include);
        }

        application.DataTemplates.AddRange(Rows.Select(row => row.Host()));

        if (before)
        {
            application.Styles.Add(include);
        }

        Assert.Equal(Package, TypesIn(application).TakeLast(Package.Length));
        AssertShown("the host's", _ => "'the host's'");
        AssertShown("another value", row => row.OtherShown, row => row.Other);
    }, CancellationToken.None);

    /// <summary>
    /// A host's template added once a value is shown shows the values presented from then on. The value shown before keeps
    /// the content it has until it is presented anew, since nothing presents it again when a list of templates changes.
    /// </summary>
    [Fact]
    public Task A_host_s_template_added_once_values_are_shown_wins_for_what_is_presented_from_then_on() => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        foreach (Row row in Rows)
        {
            ContentControl shown = new() { Content = row.Value };
            ShownContent.WhileShown([shown], _ =>
            {
                Assert.Equal(row.Shown, ShownContent.Describe(shown.Presenter?.Child));

                application.DataTemplates.Add(row.Host());
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(row.Shown, ShownContent.Describe(shown.Presenter?.Child));

                shown.Content = row.Other;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(row.OtherShown, ShownContent.Describe(shown.Presenter?.Child));
                shown.Content = row.Value;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal("'the host's'", ShownContent.Describe(shown.Presenter?.Child));
            });
        }
    }, CancellationToken.None);

    /// <summary>A host's template on a window shows the values in that window, and the package's those in another.</summary>
    [Fact]
    public Task A_host_s_template_on_a_window_wins_in_that_window_alone() => Session.Dispatch(() =>
    {
        foreach (Row row in Rows)
        {
            ContentControl shown = new();
            ShownContent.WhileShown([shown], window =>
            {
                window.DataTemplates.Add(row.Host());
                shown.Content = row.Value;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal("'the host's'", ShownContent.Describe(shown.Presenter?.Child));
                Assert.Equal(row.Shown, ShownNow(row.Value));
            });
        }
    }, CancellationToken.None);

    /// <summary>
    /// Whatever the host does to the list, the package's four are its last, once each and in their order, the same four
    /// throughout, and the host's keep the order the host gave them.
    /// </summary>
    [Fact]
    public Task They_stay_the_owner_s_last_once_each_whatever_the_host_does_to_its_templates() => Session.Dispatch(() =>
    {
        DataTemplates templates = Application.Current!.DataTemplates;
        IDataTemplate[] package = [.. templates];
        Assert.Equal(Package, package.Select(template => template.GetType()));
        IDataTemplate[] host = [.. Rows.Select(row => row.Host())];

        (string What, Action Change, IDataTemplate[] Hosts)[] changes =
        [
            ("adds one", () => templates.Add(host[0]), [host[0]]),
            ("puts one first", () => templates.Insert(0, host[1]), [host[1], host[0]]),
            ("puts one among the package's", () => templates.Insert(templates.Count - 1, host[2]), [host[1], host[0], host[2]]),
            ("moves one of its own last", () => templates.Move(0, templates.Count - 1), [host[0], host[2], host[1]]),
            ("moves one of the package's first", () => templates.Move(templates.Count - 1, 0), [host[0], host[2], host[1]]),
            ("takes one of its own out", () => templates.Remove(host[2]), [host[0], host[1]]),
            ("takes one of the package's out", () => templates.Remove(package[1]), [host[0], host[1]]),
            ("puts one of its own in place of one of the package's", () => templates[^1] = host[2], [host[0], host[1], host[2]]),
            ("clears them all", templates.Clear, []),
            ("adds several", () => templates.AddRange(host), host),
        ];

        foreach ((string what, Action change, IDataTemplate[] hosts) in changes)
        {
            change();
            Assert.True(
                templates.SequenceEqual(hosts.Concat(package)),
                $"Once the host {what}, the templates are {string.Join(", ", templates.Select(NameOf))}, not "
                + $"{string.Join(", ", hosts.Concat(package).Select(NameOf))}.");
        }

        string NameOf(IDataTemplate template)
        {
            int index = Array.IndexOf(host, template);
            return index < 0 ? template.GetType().Name : $"the host's {index}";
        }
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>A host's template for the values of <typeparamref name="T"/> that <paramref name="matches"/> names.</summary>
    private static FuncDataTemplate<T> Hosts<T>(Func<T, bool> matches) =>
        new(matches, (_, _) => new TextBlock { Text = "the host's" });

    private static string BannerOf(string severity, string glyph) =>
        $"Panel named '{severity}' [ Border .DangerBanner.Severity{severity}, Border .DangerBanner.Severity{severity}, "
        + $"StackPanel [ '{glyph}' .SeverityGlyph.Severity{severity}, '{Why}' ] ]";

    private static IEnumerable<Type> TypesIn(IDataTemplateHost owner) => owner.DataTemplates.Select(template => template.GetType());

    /// <summary>
    /// The application with the bundle taken out and Semi's theme in its place, so a control is templated as under the
    /// bundle and nothing of the package's is there.
    /// </summary>
    private static Application WithNothingOfThePackage()
    {
        Application application = Application.Current!;
        Palette.TakeOutEveryTheme(application);
        application.Styles.Add(new SemiTheme());
        Assert.Empty(application.DataTemplates);
        return application;
    }

    /// <summary>
    /// A window that had the include in its styles and showed a value through the package's templates, closed and then
    /// handed to <paramref name="keep"/>.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ShownAndClosed(Action<Window> keep)
    {
        ContentControl severity = new() { Content = AppSeverity.Critical };
        Window window = new() { Width = 400, Height = 200, Content = severity };
        window.Styles.Add(Palette.Include(Palette.EditorsUri));
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Package, TypesIn(window));
        Assert.Equal(Rows[0].Shown, ShownContent.Describe(severity.Presenter?.Child));

        window.Close();
        Dispatcher.UIThread.RunJobs();
        keep(window);
        return new WeakReference(window);
    }

    /// <summary>What a content control in a window of its own shows for <paramref name="value"/> now.</summary>
    private static string ShownNow(object value)
    {
        ContentControl content = new() { Content = value };
        string shown = "";
        ShownContent.WhileShown([content], _ => shown = ShownContent.Describe(content.Presenter?.Child));
        return shown;
    }

    private static void AssertShown(string when, Func<Row, string> expected, Func<Row, object>? value = null)
    {
        Assert.Equal(
            Rows.Select(row => $"{when}: {expected(row)}"),
            Rows.Select(row => $"{when}: {ShownNow(value is null ? row.Value : value(row))}"));
    }
}
