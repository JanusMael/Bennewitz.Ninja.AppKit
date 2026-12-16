using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// The expander of an object's editor is named by the words its header shows, the host's where it gives any, reports
/// whether it is expanded through its expand and collapse pattern, and has a tooltip that shows over its header and never
/// over the settings inside it (<c>plans/00010</c>, decision 9).
/// </summary>
public sealed class ObjectEditorTests : IDisposable
{
    private const string Shows = "Show or hide this object's settings";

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

    /// <summary>
    /// Pointed at, the header shows the tooltip; a setting's description and the empty end of its row, which have none of
    /// their own, show nothing, and its name shows its own.
    /// </summary>
    /// <remarks>
    /// ⚠ Avalonia opens the tooltip of the nearest control above the pointer that has one, so the expander's own would open
    /// over whatever inside it has none, and say of a setting what is true of the object.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Its_tooltip_shows_over_its_header_and_never_over_the_settings_inside_it(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        application.Styles.Add(new Style(selector => selector.Is<Control>()) { Setters = { new Setter(ToolTip.ShowDelayProperty, 0) } });
        PropertyEditorWrapper row = Row();

        ShownContent.WhileShown([row], window =>
        {
            Expander expander = ExpanderOf(row);
            PropertyEditorWrapper inside = expander.GetVisualDescendants().OfType<PropertyEditorWrapper>().First();
            LinkifiedTextBlock description = Assert.Single(inside.GetVisualDescendants().OfType<LinkifiedTextBlock>());
            TextBlock name = Assert.Single(inside.GetVisualDescendants().OfType<TextBlock>(), text => text.Name == "PropertyNameLabel");

            Assert.Equal([$"ToggleButton: {Shows}"], TipsShownAt(Middle(HeaderOf(expander))));
            Assert.Empty(TipsShownAt(description.TranslatePoint(new Point(10, description.Bounds.Height / 2), window)!.Value));
            Assert.Equal(["Border: settings.watcher.first"], TipsShownAt(Middle(name)));
            Assert.Empty(TipsShownAt(inside.TranslatePoint(new Point(inside.Bounds.Width - 30, 12), window)!.Value));
            Assert.Equal([$"ToggleButton: {Shows}"], TipsShownAt(Middle(HeaderOf(expander))));

            string[] TipsShownAt(Point at)
            {
                window.MouseMove(at);
                Dispatcher.UIThread.RunJobs();
                return
                [
                    .. window.GetVisualDescendants()
                             .OfType<Control>()
                             .Where(ToolTip.GetIsOpen)
                             .Select(control => $"{control.GetType().Name}: {ToolTip.GetTip(control)}"),
                ];
            }

            Point Middle(Control control) => control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        });
    }, CancellationToken.None);

    /// <summary>Its header, its name and its tooltip are the host's words, the count put in them.</summary>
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
            Assert.Equal(
                ["Einstellungen zeigen oder verbergen", "Einstellungen zeigen oder verbergen"],
                new Control[] { expander, HeaderOf(expander) }.Select(ToolTip.GetTip));
        });
    }, CancellationToken.None);

    /// <summary>The header of an expander of the host's own, beside a row, shows the tooltip its theme gives it, none.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_host_s_own_expander_keeps_the_header_its_theme_gives_it(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        Expander expander = new() { Header = "Advanced", Content = "The host's.", [ToolTip.TipProperty] = "The host's own" };

        ShownContent.WhileShown([Row(), expander], _ => Assert.Null(ToolTip.GetTip(HeaderOf(expander))));
    }, CancellationToken.None);

    /// <summary>A row for an object of two settings, the first with a description.</summary>
    private static PropertyEditorWrapper Row() => new()
    {
        DataContext = new ObjectPropertyEditorViewModel(
            new FakeEditorSchema("settings.watcher", EditorValueType.Object),
            FakeEditorScope.User,
            [
                new StringPropertyEditorViewModel(
                    new FakeEditorSchema("settings.watcher.first") { Description = "Which folders are watched for changes." }, FakeEditorScope.User),
                new StringPropertyEditorViewModel(new FakeEditorSchema("settings.watcher.second"), FakeEditorScope.User),
            ]),
    };

    private static Expander ExpanderOf(PropertyEditorWrapper row) => Assert.Single(row.GetVisualDescendants().OfType<Expander>());

    private static ToggleButton HeaderOf(Expander expander) =>
        Assert.Single(expander.GetVisualDescendants().OfType<ToggleButton>(), button => button.Name == "ExpanderHeader");
}
