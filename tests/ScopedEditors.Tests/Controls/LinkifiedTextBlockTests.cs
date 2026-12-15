using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Logging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// A description and its links (<c>plans/00010</c>, decisions 7, 8, 9 and 12). To Avalonia's styling the text is a text
/// block. Tab reaches each link, and a click, Enter, Space and UI Automation's invoke each open its address, or go to its
/// variable through the host's <see cref="IEnvVarLinks"/>; an address is marked visited once it has opened, and only then.
/// A contract reaches a description whenever it is set above it, and without one a variable's name is plain text. Each
/// link is named, tipped and given an automation id of its own, built from the text's.
/// </summary>
/// <remarks>
/// The opener, the addresses opened, the host's words and Avalonia's log sink are all the process's: each test starts with
/// an opener that records what it is given and opens nothing, and <see cref="Dispose"/> puts everything back. How a link
/// looks is held by <see cref="LinkifiedTextBlockLookTests"/>, and what becomes of the keyboard's focus by
/// <see cref="LinkifiedTextBlockFocusTests"/>.
/// </remarks>
public sealed class LinkifiedTextBlockTests : IDisposable
{
    private const string First = "https://example.com/first";
    private const string Second = "https://example.com/second";
    private const string Variable = "EDITOR_HOME_DIR";

    /// <summary>What stands in a text block's text for a control in its line: Unicode's object replacement character.</summary>
    private const char InPlaceOfAControl = '\uFFFC';

    private readonly ILogSink? _sink = Logger.Sink;
    private readonly List<(TopLevel? From, string Address)> _opened = [];

    public LinkifiedTextBlockTests()
    {
        LinkifiedTextBlock.ResetForTests();
        WrapperStrings.ResetForTesting();
        LinkifiedTextBlock.OpenLink = Open;
    }

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    public static MatrixTheoryData<HostTheme, Pressing> ThemesAndPressings =>
        new([HostTheme.Semi, HostTheme.Fluent], Enum.GetValues<Pressing>());

    public static TheoryData<Pressing> Pressings => [.. Enum.GetValues<Pressing>()];

    /// <summary>What an opener does that opens nothing.</summary>
    public static TheoryData<string> Unopened => ["says no", "throws", "fails later", "is the window's own"];

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public void Dispose()
    {
        LinkifiedTextBlock.ResetForTests();
        WrapperStrings.ResetForTesting();
        Logger.Sink = _sink;
    }

    // -----------------------------------------------------------------------
    // A text block to Avalonia's styling
    // -----------------------------------------------------------------------

    /// <summary>
    /// Its style key is a text block's, and it sets no theme of its own: it is drawn as a text block beside it is, in a
    /// disabled control too, where Semi's theme for one gives another colour. A host's style for a text block reaches it;
    /// one for its class reaches it alone, and a class the host gives it stands beside its own; and one naming its type,
    /// <c>:is()</c> included, selects nothing, since a selector reads the style key.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task It_takes_the_theme_and_the_styles_for_a_text_block_is_selected_alone_by_its_class_and_never_by_its_type(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            Thickness margin = new(7);
            application.Styles.Add(new Style(selector => selector.OfType<TextBlock>())
            {
                Setters = { new Setter(Layoutable.MinHeightProperty, 31.0) },
            });
            application.Styles.Add(new Style(selector => selector.OfType<TextBlock>().Class("LinkifiedText"))
            {
                Setters = { new Setter(Layoutable.MarginProperty, margin) },
            });
            application.Styles.Add(new Style(selector => selector.OfType<LinkifiedTextBlock>())
            {
                Setters = { new Setter(Control.TagProperty, "selected by its type") },
            });
            application.Styles.Add(new Style(selector => selector.Is<LinkifiedTextBlock>())
            {
                Setters = { new Setter(Layoutable.MinWidthProperty, 57.0) },
            });
            LinkifiedTextBlock text = new() { Classes = { "Host" }, SourceText = "Plain words" };
            TextBlock plain = new() { Text = "Plain words" };
            Assert.Equal(typeof(TextBlock), text.StyleKey);
            Assert.False(text.IsSet(StyledElement.ThemeProperty), "It sets a control theme of its own.");

            ShownContent.WhileShown([text, plain], _ =>
            {
                Assert.Equal(["LinkifiedText", "Host"], text.Classes.Where(name => !name.StartsWith(':')));
                Assert.Equal((31, 31), (text.MinHeight, plain.MinHeight));
                Assert.Equal(margin, text.Margin);
                Assert.NotEqual(margin, plain.Margin);
                Assert.Null(text.Tag);
                Assert.Equal(0, text.MinWidth);

                string enabled = Palette.Describe(text.Foreground);
                Assert.Equal(Palette.Describe(plain.Foreground), enabled);
                text.IsEnabled = plain.IsEnabled = false;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(Palette.Describe(plain.Foreground), Palette.Describe(text.Foreground));
                if (theme == HostTheme.Semi)
                {
                    Assert.NotEqual(enabled, Palette.Describe(text.Foreground));
                }
            });
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // What a press does
    // -----------------------------------------------------------------------

    /// <summary>
    /// Tab reaches each link in the order they stand, and each way of pressing one opens its address, once, from the
    /// window it is in, and marks that link alone, or goes to its variable.
    /// </summary>
    [Theory]
    [MemberData(nameof(ThemesAndPressings))]
    public Task Tab_reaches_each_link_and_each_way_of_pressing_one_opens_its_address_and_marks_it_or_goes_to_its_variable(
        HostTheme theme, Pressing pressing) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            FakeEnvVarLinks variables = new();
            LinkifiedTextBlock text = new() { SourceText = $"Set {Variable} or see {First} or {Second}" };
            LinkifiedTextBlock.SetEnvVarLinks(text, variables);

            ShownContent.WhileShown([text], window =>
            {
                HyperlinkButton[] links = DescriptionLinks.In(text);
                Assert.Equal([Variable, First, Second], links.Select(link => DescriptionLinks.WordsOf(link).Text));

                // Given an address of its own, a link would open it as well, past the opener; and on the headless platform,
                // whose launcher opens nothing, nothing but this would show it.
                Assert.All(links, link => Assert.Null(link.NavigateUri));
                foreach (HyperlinkButton link in links)
                {
                    DescriptionLinks.PressKey(window, PhysicalKey.Tab);
                    Assert.True(link.IsFocused, $"Tab did not reach {DescriptionLinks.WordsOf(link).Text}.");
                }

                DescriptionLinks.Press(window, links[2], pressing);
                (TopLevel? From, string Address)[] once = [(window, Second)];
                Assert.Equal(once, _opened);
                Assert.Equal([false, false, true], links.Select(link => link.IsVisited));
                Assert.Equal([false, false, true], links.Select(link => link.Classes.Contains("Visited")));
                Assert.Empty(variables.Navigated);

                DescriptionLinks.Press(window, links[0], pressing);
                Assert.Equal([Variable], variables.Navigated);
                Assert.Equal(once, _opened);
                Assert.Equal([false, false, true], links.Select(link => link.IsVisited));
            });
        }, CancellationToken.None);

    /// <summary>
    /// A press of a link is the link's alone, whichever way it is made: a button the text is in hears nothing of it, where
    /// it hears the click of another button in its content.
    /// </summary>
    [Theory]
    [MemberData(nameof(Pressings))]
    public Task A_press_of_a_link_is_no_click_of_a_button_the_text_is_in(Pressing pressing) => Session.Dispatch(() =>
    {
        FakeEnvVarLinks variables = new();
        LinkifiedTextBlock text = new() { SourceText = $"Set {Variable} or see {First}" };
        LinkifiedTextBlock.SetEnvVarLinks(text, variables);
        Button beside = new() { Name = "Beside", Content = "Another" };
        Button around = new() { Content = new StackPanel { Children = { text, beside } } };
        List<string> heard = [];
        around.Click += (_, e) => heard.Add((e.Source as Control)?.Name ?? "a link");

        ShownContent.WhileShown([around], window =>
        {
            DescriptionLinks.Press(window, beside, pressing);
            Assert.Equal(["Beside"], heard);

            Assert.All(DescriptionLinks.In(text), link => DescriptionLinks.Press(window, link, pressing));

            Assert.Equal([Variable], variables.Navigated);
            Assert.Equal([First], _opened.Select(opened => opened.Address));
            Assert.Equal(["Beside"], heard);
        });
    }, CancellationToken.None);

    /// <summary>
    /// A link whose address did not open is not marked: the opener said no, threw, failed once the press was over, or is
    /// the window's own, which on the headless platform opens nothing. Only what an opener threw is written, a Warning
    /// that names its type and nothing of its message. An opener that opens marks the same link after that.
    /// </summary>
    [Theory]
    [MemberData(nameof(Unopened))]
    public Task A_link_that_did_not_open_is_not_marked_and_what_its_opener_threw_is_one_Warning(string opener) =>
        Session.Dispatch(() =>
        {
            CapturingSink sink = new();
            Logger.Sink = sink;
            TaskCompletionSource<bool> later = new();
            switch (opener)
            {
                case "says no":
                    LinkifiedTextBlock.OpenLink = (_, _) => Task.FromResult(false);
                    break;
                case "throws":
                    LinkifiedTextBlock.OpenLink = (_, _) => throw new InvalidOperationException("no browser is set");
                    break;
                case "fails later":
                    LinkifiedTextBlock.OpenLink = (_, _) => later.Task;
                    break;
                default:
                    LinkifiedTextBlock.ResetForTests();
                    break;
            }

            LinkifiedTextBlock text = new() { SourceText = $"See {First}" };
            ShownContent.WhileShown([text], window =>
            {
                HyperlinkButton link = Assert.Single(DescriptionLinks.In(text));
                DescriptionLinks.Press(window, link, Pressing.Invoke);
                if (opener == "fails later")
                {
                    later.SetException(new TimeoutException("the browser did not answer"));
                    Dispatcher.UIThread.RunJobs();
                }

                Assert.False(link.IsVisited);
                Assert.DoesNotContain("Visited", link.Classes);
                (LogEventLevel Level, string Area, string Template, string Values)[] written = opener switch
                {
                    "throws" => [(LogEventLevel.Warning, LogArea.Control, "[Editor.LinkFailed] reason={Reason}", "InvalidOperationException")],
                    "fails later" => [(LogEventLevel.Warning, LogArea.Control, "[Editor.LinkFailed] reason={Reason}", "TimeoutException")],
                    var _ => [],
                };
                Assert.Equal(written, sink.Tagged("[Editor."));

                LinkifiedTextBlock.OpenLink = Open;
                DescriptionLinks.Press(window, link, Pressing.Invoke);
                Assert.True(link.IsVisited);
                Assert.Contains("Visited", link.Classes);
            });
        }, CancellationToken.None);

    /// <summary>
    /// An address that opens once its line has been built again is marked in the line as it is by then, wherever it
    /// stands in it and however its host is spelled, and no other address is, one of another part of its page included.
    /// </summary>
    [Fact]
    public Task Each_link_to_an_address_is_marked_once_it_opened_in_a_line_built_again_meanwhile_too() => Session.Dispatch(() =>
    {
        TaskCompletionSource<bool> opening = new();
        LinkifiedTextBlock.OpenLink = (_, _) => opening.Task;
        LinkifiedTextBlock text = new() { SourceText = $"See {First}" };

        ShownContent.WhileShown([text], window =>
        {
            DescriptionLinks.Press(window, Assert.Single(DescriptionLinks.In(text)), Pressing.Invoke);
            text.SourceText = $"See {First} or {Second} or HTTPS://Example.com/first or {First}#part";
            Dispatcher.UIThread.RunJobs();
            HyperlinkButton[] links = DescriptionLinks.In(text);
            Assert.Equal([false, false, false, false], links.Select(link => link.IsVisited));

            opening.SetResult(true);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal([true, false, true, false], links.Select(link => link.IsVisited));
            Assert.Equal([true, false, true, false], links.Select(link => link.Classes.Contains("Visited")));
        });
    }, CancellationToken.None);

    /// <summary>
    /// An address opened before marks the link of a text built after, until <c>ResetForTests</c> forgets it and puts the
    /// window's own opener back.
    /// </summary>
    [Fact]
    public Task An_address_opened_before_marks_a_text_built_after_until_ResetForTests_forgets_it_and_puts_the_opener_back() =>
        Session.Dispatch(() =>
        {
            LinkifiedTextBlock text = new() { SourceText = $"See {First}" };
            ShownContent.WhileShown([text], window => DescriptionLinks.Press(window, Assert.Single(DescriptionLinks.In(text)), Pressing.Invoke));
            Assert.Single(_opened);
            HyperlinkButton after = Assert.Single(DescriptionLinks.In(new LinkifiedTextBlock { SourceText = $"See {First}" }));
            Assert.True(after.IsVisited);
            Assert.Contains("Visited", after.Classes);

            LinkifiedTextBlock.ResetForTests();

            LinkifiedTextBlock again = new() { SourceText = $"See {First}" };
            HyperlinkButton link = Assert.Single(DescriptionLinks.In(again));
            Assert.False(link.IsVisited);
            Assert.DoesNotContain("Visited", link.Classes);
            ShownContent.WhileShown([again], window => DescriptionLinks.Press(window, link, Pressing.Invoke));
            Assert.Single(_opened);
            Assert.False(link.IsVisited);
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Which words are links
    // -----------------------------------------------------------------------

    /// <summary>
    /// A contract set on a window reaches the description of a row in it, whether it is set before the row is shown or
    /// after: the variable's tooltip holds what the contract says of it, and a click goes to it. While none is set, the
    /// name is plain text and no control.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task A_contract_set_on_a_window_before_its_row_is_shown_or_after_reaches_the_row_s_description(bool before) =>
        Session.Dispatch(() =>
        {
            FakeEnvVarLinks variables = new() { Descriptions = { [Variable] = "Where the editor keeps its files" } };
            PropertyEditorWrapper row = new()
            {
                DataContext = new StringPropertyEditorViewModel(
                    new FakeEditorSchema("settings.home") { Description = $"Read from {Variable} at each start" }, FakeEditorScope.User),
            };
            Window window = new() { Width = 900, Height = 300, Content = row };
            if (before)
            {
                LinkifiedTextBlock.SetEnvVarLinks(window, variables);
            }

            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                LinkifiedTextBlock description = Assert.Single(row.GetVisualDescendants().OfType<LinkifiedTextBlock>());
                if (!before)
                {
                    AssertPlainText($"Read from {Variable} at each start", description);
                    LinkifiedTextBlock.SetEnvVarLinks(window, variables);
                    Dispatcher.UIThread.RunJobs();
                }

                Assert.Same(variables, LinkifiedTextBlock.GetEnvVarLinks(description));
                HyperlinkButton link = Assert.Single(DescriptionLinks.In(description));
                Assert.Equal(Variable, DescriptionLinks.WordsOf(link).Text);
                Assert.Equal($"{Variable}\nWhere the editor keeps its files\n\nClick to go to it.", ToolTip.GetTip(link));
                DescriptionLinks.Press(window, link, Pressing.Click);
                Assert.Equal([Variable], variables.Navigated);

                LinkifiedTextBlock.SetEnvVarLinks(window, null);
                Dispatcher.UIThread.RunJobs();
                AssertPlainText($"Read from {Variable} at each start", description);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    /// <summary>
    /// A text its host fills itself, through <c>Text</c> or <c>Inlines</c> and not <c>SourceText</c>, keeps its words when a
    /// contract comes in reach, and when it goes: there is no line of the control's own to build again.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task A_text_its_host_fills_itself_keeps_its_words_through_each_change_of_the_contract(bool inlines) =>
        Session.Dispatch(() =>
        {
            LinkifiedTextBlock text = new();
            if (inlines)
            {
                text.Inlines = [new Run { Text = $"Read from {Variable}" }];
            }
            else
            {
                text.Text = $"Read from {Variable}";
            }

            ShownContent.WhileShown([text], window =>
            {
                AssertItsOwn();
                LinkifiedTextBlock.SetEnvVarLinks(window, new FakeEnvVarLinks());
                AssertItsOwn();
                LinkifiedTextBlock.SetEnvVarLinks(window, null);
                AssertItsOwn();
            });

            void AssertItsOwn()
            {
                Dispatcher.UIThread.RunJobs();
                Assert.Equal($"Read from {Variable}", inlines ? text.Inlines?.Text : text.Text);
            }
        }, CancellationToken.None);

    /// <summary>What looks like an address and is no absolute one is plain text, and the address after it a link.</summary>
    [Fact]
    public Task An_address_that_is_no_absolute_one_is_plain_text() => Session.Dispatch(() =>
    {
        LinkifiedTextBlock text = new() { SourceText = $"See http://[not-an-address or {First}" };

        Assert.Equal(First, DescriptionLinks.WordsOf(Assert.Single(DescriptionLinks.In(text))).Text);
        Assert.Equal($"See http://[not-an-address or {InPlaceOfAControl}", text.Inlines?.Text);

        text.SourceText = "See http://[not-an-address";
        AssertPlainText("See http://[not-an-address", text);
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Names, tooltips and ids
    // -----------------------------------------------------------------------

    /// <summary>
    /// A screen reader reads the line and then each link once, by what a press does and not by its words a second time;
    /// and each link's tooltip says what a press does.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_link_is_read_once_by_what_a_press_does_and_its_tooltip_says_so(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        LinkifiedTextBlock text = new() { SourceText = $"Set {Variable} or see {First}" };
        LinkifiedTextBlock.SetEnvVarLinks(text, new FakeEnvVarLinks());

        ShownContent.WhileShown([text], _ =>
        {
            string[] read =
            [
                $"Text 'Set {InPlaceOfAControl} or see {InPlaceOfAControl}'",
                $"Button 'Go to {Variable}' ({Variable} — click to go to it)",
                $"Button 'Open {First}' (Open {First})",
            ];
            Assert.Equal(read, ShownContent.Read(text));
            Assert.Equal(read, ShownContent.InTheControlView(text));
            Assert.Equal(
                [$"{Variable} — click to go to it", $"Open {First}"],
                DescriptionLinks.In(text).Select(ToolTip.GetTip));
        });
    }, CancellationToken.None);

    /// <summary>A link's name and its tooltip are the host's words, what the host says of a variable put in.</summary>
    [Fact]
    public Task A_link_s_name_and_its_tooltip_are_the_host_s_words() => Session.Dispatch(() =>
    {
        WrapperStrings.Resolver = key => key switch
        {
            nameof(WrapperStrings.TipOpenLink) => "{0} öffnen",
            nameof(WrapperStrings.NameGoToEnvVar) => "Zu {0} gehen",
            nameof(WrapperStrings.TipEnvVar) => "{0}: klicken, um hinzugehen",
            nameof(WrapperStrings.TipEnvVarDescribed) => "{0}: {1}",
            var _ => key,
        };
        FakeEnvVarLinks variables = new() { Descriptions = { ["A_B"] = "der erste", ["A_C"] = "  " } };
        LinkifiedTextBlock text = new();
        LinkifiedTextBlock.SetEnvVarLinks(text, variables);
        text.SourceText = $"Set A_B or A_C or A_D or see {First}";

        HyperlinkButton[] links = DescriptionLinks.In(text);

        Assert.Equal(["Zu A_B gehen", "Zu A_C gehen", "Zu A_D gehen", $"{First} öffnen"], links.Select(ShownContent.PeerName));
        Assert.Equal(
            ["A_B: der erste", "A_C: klicken, um hinzugehen", "A_D: klicken, um hinzugehen", $"{First} öffnen"],
            links.Select(ToolTip.GetTip));
    }, CancellationToken.None);

    /// <summary>
    /// Each link's id is the text's own and then its role, so that each is found whatever words it shows; a variable or an
    /// address the line names twice takes its place from the second; and each follows an id the host sets on the text.
    /// </summary>
    [Fact]
    public Task Each_link_s_id_is_the_text_s_own_and_its_role_numbered_where_it_repeats_and_follows_an_id_the_host_sets() =>
        Session.Dispatch(() =>
        {
            LinkifiedTextBlock text = new() { SourceText = $"Set A_B or A_B or A_C, see {First} and {First} or {Second}" };
            LinkifiedTextBlock.SetEnvVarLinks(text, new FakeEnvVarLinks());

            Assert.Equal("LinkifiedText", AutomationProperties.GetAutomationId(text));
            Assert.Equal(IdsOf("LinkifiedText"), DescriptionLinks.In(text).Select(AutomationProperties.GetAutomationId));

            AutomationProperties.SetAutomationId(text, "about");
            Assert.Equal("about", AutomationProperties.GetAutomationId(text));
            Assert.Equal(IdsOf("about"), DescriptionLinks.In(text).Select(AutomationProperties.GetAutomationId));

            text.SourceText = $"Set A_C, see {Second}";
            Assert.Equal(["about#env:A_C", $"about#link:{Second}"], DescriptionLinks.In(text).Select(AutomationProperties.GetAutomationId));

            static string[] IdsOf(string text) =>
            [
                $"{text}#env:A_B", $"{text}#env2:A_B", $"{text}#env:A_C",
                $"{text}#link:{First}", $"{text}#link2:{First}", $"{text}#link:{Second}",
            ];
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private static void AssertPlainText(string expected, LinkifiedTextBlock text)
    {
        Assert.NotNull(text.Inlines);
        Assert.All(text.Inlines, inline => Assert.IsType<Run>(inline));
        Assert.Equal(expected, text.Inlines.Text);
    }

    private Task<bool> Open(Visual from, Uri address)
    {
        _opened.Add((TopLevel.GetTopLevel(from), address.ToString()));
        return Task.FromResult(true);
    }
}
