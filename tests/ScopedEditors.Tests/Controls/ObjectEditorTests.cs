using System.Collections.ObjectModel;
using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;
using Semi.Avalonia;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// The expander of an object's editor is named by the words its header shows, the host's where it gives any, reports
/// whether it is expanded through its expand and collapse pattern, and has a tooltip that shows over its header and never
/// over the settings inside it (<c>plans/00010</c>, decision 9).
/// </summary>
/// <remarks>
/// ⚠ Avalonia shows the tooltip of the nearest control above the pointer that has one. So one on the expander would show
/// over whatever inside it has none, and say of a setting what is true of the object; and one that the expander held back
/// would hide the host's, given to what the row is in. The expander has none but a host's, and its header has the
/// package's words only while it has none.
/// </remarks>
public sealed class ObjectEditorTests : IDisposable
{
    private const string Shows = "Show or hide this object's settings";

    private const string ObjectPath = "settings.watcher";
    private const string FirstPath = ObjectPath + ".first";
    private const string InnerPath = ObjectPath + ".limits";
    private const string InnerFirstPath = InnerPath + ".first";

    public ObjectEditorTests()
    {
        WrapperStrings.ResetForTesting();
    }

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    public void Dispose()
    {
        WrapperStrings.ResetForTesting();
    }

    /// <summary>
    /// A screen reader reads the expander by the words its header shows, what a press does as its help text, and its state
    /// from its pattern, which folds and unfolds it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task It_is_named_by_the_words_its_header_shows_and_its_state_is_its_pattern_s(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        PropertyEditorWrapper row = Row();

        ShownContent.WhileShown([row], _ =>
        {
            Expander expander = ExpanderOf(row);
            Assert.Equal("2 settings", expander.Header);
            Assert.Equal($"Expander '2 settings' ({Shows})", ShownContent.Describe(ControlAutomationPeer.CreatePeerForElement(expander)));
            Assert.Equal($"Button '2 settings' ({Shows})", ShownContent.Describe(ControlAutomationPeer.CreatePeerForElement(HeaderOf(expander))));

            IExpandCollapseProvider state = Assert.IsAssignableFrom<IExpandCollapseProvider>(ControlAutomationPeer.CreatePeerForElement(expander));
            Assert.Equal(ExpandCollapseState.Expanded, state.ExpandCollapseState);
            state.Collapse();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal((false, ExpandCollapseState.Collapsed), (expander.IsExpanded, state.ExpandCollapseState));
            state.Expand();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal((true, ExpandCollapseState.Expanded), (expander.IsExpanded, state.ExpandCollapseState));
        });
    }, CancellationToken.None);

    /// <summary>Its header and its name count the settings as they come and go, where their list tells of its changes.</summary>
    [Fact]
    public Task Its_words_count_the_settings_as_they_come_and_go() => Session.Dispatch(() =>
    {
        ObservableCollection<PropertyEditorViewModel> settings = [Setting(FirstPath)];
        PropertyEditorWrapper row = new() { DataContext = ObjectOf(ObjectPath, settings) };

        ShownContent.WhileShown([row], _ =>
        {
            Assert.Equal("1 settings", Words());

            settings.Add(Setting(ObjectPath + ".second"));
            settings.Add(Setting(ObjectPath + ".third"));
            Assert.Equal("3 settings", Words());

            settings.RemoveAt(0);
            Assert.Equal("2 settings", Words());
        });

        string? Words()
        {
            Dispatcher.UIThread.RunJobs();
            Expander expander = ExpanderOf(row);
            Assert.Equal(expander.Header, AutomationProperties.GetName(expander));
            return AutomationProperties.GetName(expander);
        }
    }, CancellationToken.None);

    /// <summary>
    /// Pointed at, the header shows the tooltip, while the settings show and while they do not; a setting's description and
    /// the empty end of its row, which have none of their own, show nothing, and its name shows its own. So it is for an
    /// object inside an object too.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Its_tooltip_shows_over_its_header_and_never_over_the_settings_inside_it(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        OpenTooltips.WithoutDelay(application);
        PropertyEditorWrapper row = Row();

        ShownContent.WhileShown([row], window =>
        {
            ToggleButton header = HeaderOf(ExpanderOf(row));
            PropertyEditorWrapper inside = RowAt(row, FirstPath);
            Point emptyEnd = inside.TranslatePoint(new Point(inside.Bounds.Width - 30, 12), window)!.Value;

            Assert.Equal([$"ToggleButton: {Shows}"], TipsOver(header));
            Assert.Empty(TipsOver(DescriptionOf(inside)));
            Assert.Equal([$"Border: {FirstPath}"], TipsOver(NameOf(inside)));
            Assert.Empty(OpenTooltips.At(window, emptyEnd));
            Assert.Equal([$"ToggleButton: {Shows}"], TipsOver(HeaderOf(ExpanderOf(RowAt(row, InnerPath)))));
            Assert.Empty(TipsOver(DescriptionOf(RowAt(row, InnerFirstPath))));

            ExpanderOf(row).IsExpanded = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal([$"ToggleButton: {Shows}"], TipsOver(header));

            string[] TipsOver(Control control) => OpenTooltips.At(window, DescriptionLinks.CentreOf(window, control));
        });
    }, CancellationToken.None);

    /// <summary>
    /// Over the settings inside it a person sees what they see over any other part of the row that has no tooltip of its
    /// own: the one a host gives what the row is in.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_tooltip_a_host_gives_what_the_row_is_in_shows_over_the_settings_inside_it(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        OpenTooltips.WithoutDelay(application);
        PropertyEditorWrapper row = Row();
        Border hosts = new() { Child = row, [ToolTip.TipProperty] = "The host's own" };

        ShownContent.WhileShown([hosts], window =>
        {
            Assert.Equal(["Border: The host's own"], TipsOver(DescriptionOf(RowAt(row, FirstPath))));
            Assert.Equal(["Border: The host's own"], TipsOver(DescriptionOf(RowAt(row, InnerFirstPath))));
            Assert.Equal([$"ToggleButton: {Shows}"], TipsOver(HeaderOf(ExpanderOf(row))));

            string[] TipsOver(Control control) => OpenTooltips.At(window, DescriptionLinks.CentreOf(window, control));
        });
    }, CancellationToken.None);

    /// <summary>
    /// A tooltip a host's style gives the expander is the one that shows over its header too, opened by the expander, and
    /// so after its delays, at its place and heard by the host's handlers there. What it says is read as the help text of
    /// both, or the package's words where it is a control. Once the host takes it away, the header has the package's again.
    /// </summary>
    [Theory]
    [InlineData(HostTheme.Semi, false)]
    [InlineData(HostTheme.Fluent, false)]
    [InlineData(HostTheme.Semi, true)]
    [InlineData(HostTheme.Fluent, true)]
    public Task A_tooltip_a_host_gives_the_expander_is_the_one_over_its_header(HostTheme theme, bool isAControl) => Session.Dispatch(() =>
    {
        const string Hosts = "The host's own";
        Application application = Application.Current!;
        Palette.Use(application, theme);
        OpenTooltips.WithoutDelay(application);
        Style hosts = new(selector => selector.OfType<Expander>().Class("ObjectExpander"))
        {
            Setters = { new Setter(ToolTip.TipProperty, isAControl ? new FuncTemplate<Control>(() => new TextBlock { Text = Hosts }) : Hosts) },
        };
        application.Styles.Add(hosts);
        PropertyEditorWrapper row = Row();

        ShownContent.WhileShown([row], window =>
        {
            Expander expander = ExpanderOf(row);
            ToggleButton header = HeaderOf(expander);
            int opened = 0;
            ToolTip.AddToolTipOpeningHandler(expander, (_, _) => opened++);
            string[] shown = [$"Expander: {ToolTip.GetTip(expander)}"];

            // Away from it and back, so each opens anew: a tooltip that was a control could not open in a second popup.
            for (int time = 1; time <= 2; time++)
            {
                Assert.Equal(shown, TipsOver(header));
                Assert.Equal(time, opened);
                Assert.Equal([$"Border: {ObjectPath}"], TipsOver(NameOf(row)));
            }

            Assert.Equal(shown, TipsOver(DescriptionOf(RowAt(row, FirstPath))));
            Assert.Equal([$"Expander '2 settings' ({(isAControl ? Shows : Hosts)})", $"Button '2 settings' ({(isAControl ? Shows : Hosts)})"], Read());

            application.Styles.Remove(hosts);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal([$"ToggleButton: {Shows}"], TipsOver(header));
            Assert.Equal([$"Expander '2 settings' ({Shows})", $"Button '2 settings' ({Shows})"], Read());

            string[] TipsOver(Control control) => OpenTooltips.At(window, DescriptionLinks.CentreOf(window, control));

            string[] Read() =>
                [.. ((Control[])[expander, header]).Select(control => ShownContent.Describe(ControlAutomationPeer.CreatePeerForElement(control)))];
        });
    }, CancellationToken.None);

    /// <summary>Its header, its name, its help text and its header's tooltip are the host's words, the count put in them.</summary>
    [Fact]
    public Task Its_header_its_name_and_its_tooltip_are_the_host_s_words() => Session.Dispatch(() =>
    {
        WrapperStrings.Resolver = key => key switch
        {
            nameof(WrapperStrings.LabelObjectSettings) => "{0} Einstellungen",
            nameof(WrapperStrings.TipObjectSettings) => "Einstellungen zeigen oder verbergen",
            var _ => key,
        };
        PropertyEditorWrapper row = Row();

        ShownContent.WhileShown([row], _ =>
        {
            Expander expander = ExpanderOf(row);
            Assert.Equal("2 Einstellungen", expander.Header);
            Assert.Equal("2 Einstellungen", AutomationProperties.GetName(expander));
            Assert.Equal("Einstellungen zeigen oder verbergen", AutomationProperties.GetHelpText(expander));
            Assert.Equal("Einstellungen zeigen oder verbergen", ToolTip.GetTip(HeaderOf(expander)));
        });
    }, CancellationToken.None);

    /// <summary>
    /// The header of an expander of the host's own is, with the package's styles, all that its theme alone makes it, but for
    /// the name <c>Themes/AccessibilityNames.axaml</c> gives the header of every expander.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_host_s_own_expander_keeps_the_header_its_theme_gives_it(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        string[] withThePackage = SetOnTheHeader();

        application.Styles.Clear();
        application.Styles.Add(theme == HostTheme.Semi ? new SemiTheme() : new FluentTheme());
        string[] underItsThemeAlone = SetOnTheHeader();

        Assert.NotEmpty(underItsThemeAlone);
        Assert.Equal(underItsThemeAlone, withThePackage);

        // What anything sets on the header and on each control in it, as "ToggleButton.Padding: 8". A transform is told by
        // its kind alone: Fluent turns the header's chevron as it is first shown, and this reads it part-way.
        static string[] SetOnTheHeader()
        {
            Expander expander = new() { Header = "Advanced", Content = "The host's.", [ToolTip.TipProperty] = "The host's own" };
            string[] set = [];
            ShownContent.WhileShown([expander], _ =>
            {
                ToggleButton header = HeaderOf(expander);
                set =
                [
                    .. from control in header.GetVisualDescendants().OfType<Control>().Prepend(header)
                       from property in AvaloniaPropertyRegistry.Instance.GetRegistered(control)
                                                                         .Concat(AvaloniaPropertyRegistry.Instance.GetRegisteredAttached(control.GetType()))
                                                                         .Distinct()
                                                                         .OrderBy(property => property.Name, StringComparer.Ordinal)
                       where property != AutomationProperties.NameProperty && control.IsSet(property)
                       let value = control.GetValue(property)
                       select $"{control.GetType().Name}.{property.Name}: {(value is ITransform ? value.GetType().Name : Palette.Describe(value))}",
                ];
            });
            return set;
        }
    }, CancellationToken.None);

    /// <summary>
    /// A row for an object of two settings: a text with a description, and an object of two texts, the first of them with a
    /// description too.
    /// </summary>
    private static PropertyEditorWrapper Row() => new()
    {
        DataContext = ObjectOf(
            ObjectPath,
            [Setting(FirstPath), ObjectOf(InnerPath, [Setting(InnerFirstPath), Setting(InnerPath + ".second", description: null)])]),
    };

    private static ObjectPropertyEditorViewModel ObjectOf(string path, IReadOnlyList<PropertyEditorViewModel> settings) =>
        new(new FakeEditorSchema(path, EditorValueType.Object), FakeEditorScope.User, settings);

    private static StringPropertyEditorViewModel Setting(string path, string? description = "Which folders are watched for changes.") =>
        new(new FakeEditorSchema(path) { Description = description }, FakeEditorScope.User);

    /// <summary>The expander of <paramref name="row"/>'s own editor, before any of an object inside it.</summary>
    private static Expander ExpanderOf(PropertyEditorWrapper row) =>
        row.GetVisualDescendants().OfType<Expander>().FirstOrDefault(expander => expander.FindAncestorOfType<PropertyEditorWrapper>() == row)
        ?? throw new InvalidOperationException("The row shows no expander.");

    /// <summary>The row inside <paramref name="row"/> for the setting at <paramref name="path"/>.</summary>
    private static PropertyEditorWrapper RowAt(PropertyEditorWrapper row, string path) =>
        Assert.Single(row.GetVisualDescendants().OfType<PropertyEditorWrapper>(), inside => inside.DataContext is PropertyEditorViewModel { Path: { } at } && at == path);

    private static LinkifiedTextBlock DescriptionOf(PropertyEditorWrapper row) => Assert.Single(row.GetVisualDescendants().OfType<LinkifiedTextBlock>());

    /// <summary>The name <paramref name="row"/> shows, before any of a setting inside it.</summary>
    private static TextBlock NameOf(PropertyEditorWrapper row) =>
        row.FindControl<TextBlock>("PropertyNameLabel") ?? throw new InvalidOperationException("The row has no PropertyNameLabel.");

    private static ToggleButton HeaderOf(Expander expander) =>
        Assert.Single(expander.GetVisualDescendants().OfType<ToggleButton>(), button => button.Name == "ExpanderHeader" && button.TemplatedParent == expander);
}
