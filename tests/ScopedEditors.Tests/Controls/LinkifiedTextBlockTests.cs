using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Logging;
using Avalonia.Media;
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

    /// <summary>With an upper-case letter in its path, which no server has to take for a lower-case one.</summary>
    private const string Second = "https://example.com/Second";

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
    public static TheoryData<string> Unopened => ["says no", "throws", "is cancelled", "fails later", "is the window's own"];

    /// <summary>What has a link's text arranged while the mouse's button is down on the link.</summary>
    public static MatrixTheoryData<HostTheme, string> ThemesAndArranging =>
        new([HostTheme.Semi, HostTheme.Fluent], ["the box above grows as the press takes its focus", "what is above grows", "a link half out of view comes into it"]);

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

    /// <summary>A description is a paragraph: it wraps though a host's style keeps every text block on one line.</summary>
    [Fact]
    public Task A_host_s_style_that_keeps_every_text_block_on_one_line_leaves_it_wrapping() => Session.Dispatch(() =>
    {
        Application.Current!.Styles.Add(new Style(selector => selector.OfType<TextBlock>())
        {
            Setters = { new Setter(TextBlock.TextWrappingProperty, TextWrapping.NoWrap) },
        });
        LinkifiedTextBlock text = new() { SourceText = "A description is a paragraph." };
        TextBlock beside = new() { Text = "A text beside it is not.", TextWrapping = TextWrapping.Wrap };
        beside.ClearValue(TextBlock.TextWrappingProperty);

        ShownContent.WhileShown([text, beside], _ =>
            Assert.Equal((TextWrapping.Wrap, TextWrapping.NoWrap), (text.TextWrapping, beside.TextWrapping)));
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

                // Given an address of its own, a link would open it as well, past the opener, through the launcher of this
                // window, a headless one's, which would show nothing of it.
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
    /// A press opens its address, or goes to its variable, once, though its text is arranged before the button is let go:
    /// as the press takes the focus from a box above that then grows, as what is above grows of itself, and as a scroll
    /// viewer brings a link half out of view whole into it.
    /// </summary>
    /// <remarks>
    /// ⚠ An arrange takes a text's links out of the visual tree and puts them back, which ends a press: the link is no
    /// longer pressed by the time the button is let go, and a button that clicks then would not.
    /// </remarks>
    [Theory]
    [MemberData(nameof(ThemesAndArranging))]
    public Task A_press_acts_once_though_its_text_is_arranged_before_the_button_is_let_go(HostTheme theme, string arranging) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            bool outOfView = arranging == "a link half out of view comes into it";
            string filler = outOfView ? string.Join(' ', Enumerable.Repeat("words that fill the view and go on", 40)) : "Plain words";
            FakeEnvVarLinks variables = new();
            TextBox box = new();
            Border above = new() { Height = 20 };
            LinkifiedTextBlock text = new() { SourceText = $"{filler} and {Variable} then {filler} and {First} then {filler}" };
            LinkifiedTextBlock.SetEnvVarLinks(text, variables);

            // A text that a scroll viewer scrolls itself, with no panel between the two, is arranged each time it scrolls.
            ScrollViewer viewer = new() { Content = outOfView ? text : new StackPanel { Children = { box, above, text } } };
            Window window = new() { Width = 600, Height = 200, Content = viewer };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                if (arranging == "the box above grows as the press takes its focus")
                {
                    box.LostFocus += (_, _) => above.Height += 10;
                }

                foreach (HyperlinkButton link in DescriptionLinks.In(text))
                {
                    string words = DescriptionLinks.WordsOf(link).Text!;
                    if (outOfView)
                    {
                        double top = link.TranslatePoint(default, text)!.Value.Y;
                        viewer.Offset = new Vector(0, top + (link.Bounds.Height / 2) - viewer.Viewport.Height);
                    }
                    else
                    {
                        Assert.True(box.Focus(), "The box took no focus, so the press would take none from it.");
                    }

                    Dispatcher.UIThread.RunJobs();
                    Point at = link.TranslatePoint(new Point(8, 3), window) ?? throw new InvalidOperationException("The link is not in the window.");
                    window.MouseMove(at, RawInputModifiers.None);
                    window.MouseDown(at, MouseButton.Left, RawInputModifiers.None);
                    if (arranging == "what is above grows")
                    {
                        above.Height += 10;
                    }

                    Dispatcher.UIThread.RunJobs();
                    Assert.False(link.IsPressed, $"{words} is still pressed, so nothing arranged its text while the button was down.");
                    window.MouseUp(at, MouseButton.Left, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                }

                Assert.Equal([Variable], variables.Navigated);
                Assert.Equal([First], _opened.Select(opened => opened.Address));
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    /// <summary>The links of a row whose value is locked act as any other's, though its editor is disabled.</summary>
    [Fact]
    public Task The_links_of_a_locked_row_open_their_address_and_go_to_their_variable() => Session.Dispatch(() =>
    {
        FakeEnvVarLinks variables = new();
        FakeEditorSchema schema = new("settings.home") { Description = $"Read from {Variable}, see {First}", IsReadOnly = true };
        StringPropertyEditorViewModel editor = new(schema, FakeEditorScope.User);
        PropertyEditorWrapper row = new() { DataContext = editor };
        LinkifiedTextBlock.SetEnvVarLinks(row, variables);
        Assert.True(editor.IsLocked);

        ShownContent.WhileShown([row], window =>
        {
            LinkifiedTextBlock description = Assert.Single(row.GetVisualDescendants().OfType<LinkifiedTextBlock>());
            Assert.All(DescriptionLinks.In(description), link => DescriptionLinks.Press(window, link, Pressing.Click));

            Assert.Equal([Variable], variables.Navigated);
            Assert.Equal([First], _opened.Select(opened => opened.Address));
        });
    }, CancellationToken.None);

    /// <summary>
    /// A press of a link is the link's alone, whichever way it is made and however long its opener takes: a button the
    /// text is in hears nothing of it, where it hears the click of another button in its content.
    /// </summary>
    [Theory]
    [MemberData(nameof(Pressings))]
    public Task A_press_of_a_link_is_no_click_of_a_button_the_text_is_in(Pressing pressing) => Session.Dispatch(() =>
    {
        // It never answers, so a click marked as handled only once the opener has would have gone on up the tree.
        TaskCompletionSource<bool> opening = new();
        LinkifiedTextBlock.OpenLink = (from, address) =>
        {
            _ = Open(from, address);
            return opening.Task;
        };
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
    /// With no test's opener in its place, a link hands its address, spelled as in the text, to the launcher of the window
    /// it is in, and is marked when the launcher takes it and only then.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task A_link_hands_its_address_to_the_launcher_of_its_window_and_is_marked_only_when_that_takes_it(bool takes) =>
        Session.Dispatch(() =>
        {
            LinkifiedTextBlock.ResetForTests();
            RecordingLauncher launcher = new(takes);
            LinkifiedTextBlock text = new() { SourceText = $"See {Second}" };
            Window window = launcher.NewWindow();
            window.Content = text;
            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                HyperlinkButton link = Assert.Single(DescriptionLinks.In(text));
                DescriptionLinks.Press(window, link, Pressing.Invoke);

                Assert.Equal([Second], launcher.Launched);
                Assert.Equal(takes, link.IsVisited);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    /// <summary>
    /// A link whose address did not open is not marked: the opener said no, threw, was cancelled, failed once the press
    /// was over, or is the window's own, which on the headless platform opens nothing. Only what an opener threw is
    /// written, a Warning that names its type and nothing of its message. An opener that opens marks the same link after
    /// that.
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
                case "is cancelled":
                    LinkifiedTextBlock.OpenLink = (_, _) => Task.FromCanceled<bool>(new CancellationToken(canceled: true));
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
                    "is cancelled" => [(LogEventLevel.Warning, LogArea.Control, "[Editor.LinkFailed] reason={Reason}", "TaskCanceledException")],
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
    /// stands in it and however its host is spelled, and no other address is: neither another part of its page nor a page
    /// whose path differs in case alone.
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
            text.SourceText = $"See {First} or {Second} or HTTPS://Example.com/first or {First}#part or https://example.com/FIRST";
            Dispatcher.UIThread.RunJobs();
            HyperlinkButton[] links = DescriptionLinks.In(text);
            Assert.Equal([false, false, false, false, false], links.Select(link => link.IsVisited));

            opening.SetResult(true);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal([true, false, true, false, false], links.Select(link => link.IsVisited));
            Assert.Equal([true, false, true, false, false], links.Select(link => link.Classes.Contains("Visited")));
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
    /// after: the variable's tooltip holds what the contract says of it, and a click goes to it; and one set in its place
    /// takes both over. While none is set, the name is plain text and no control.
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

                FakeEnvVarLinks others = new() { Descriptions = { [Variable] = "Where another editor keeps its files" } };
                LinkifiedTextBlock.SetEnvVarLinks(window, others);
                Dispatcher.UIThread.RunJobs();
                HyperlinkButton now = Assert.Single(DescriptionLinks.In(description));
                Assert.Equal($"{Variable}\nWhere another editor keeps its files\n\nClick to go to it.", ToolTip.GetTip(now));
                DescriptionLinks.Press(window, now, Pressing.Click);
                Assert.Equal([Variable], others.Navigated);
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
        text.SourceText = "It begins with https://...";
        AssertPlainText("It begins with https://...", text);
    }, CancellationToken.None);

    /// <summary>
    /// A link's address ends where the sentence it stands in goes on: before the punctuation, the quote or the bracket that
    /// follows it, however many there are, which stay in the line as text, and before a tag's bracket and the punctuation of a
    /// script that puts no space after it. What stands inside an address is its own, and so is a bracket that closes one opened
    /// in it, where one that closes none ends it wherever it stands.
    /// </summary>
    [Theory]
    [InlineData("See @.", "")]
    [InlineData("Is it @, @; or @: all?", "")]
    [InlineData("Read @!, or @?!", "")]
    [InlineData("More at @… or @...", "")]
    [InlineData("'@' \"@\" ‘@’ “@” «@»", "")]
    [InlineData("`@` *@* **@**", "")]
    [InlineData("(@) [@] {@} <@>", "")]
    [InlineData("(see @).", "")]
    [InlineData("[docs](@), \"(@)\"?!", "")]
    [InlineData("[@](@)", "")]
    [InlineData("(see @)and @", "")]
    [InlineData("<p>See @.<br>or <a href=\"@\">@</a></p>", "")]
    [InlineData("@。@，@、@；@：@！@？", "")]
    [InlineData("（@）「@」『@』【@】《@》", "")]
    [InlineData("[@](@)", "a_(b)")]
    [InlineData("See @.", "a_(b)")]
    [InlineData("(see @).", "a_(b)")]
    [InlineData("(@)", "a_(b)/[c]")]
    [InlineData("See @, or not", "?q=1,2;3&r=a.b:c!d'e#f")]
    [InlineData("See @.", "docs/")]
    public Task An_address_ends_before_the_punctuation_after_it_and_keeps_a_bracket_of_its_own(string line, string rest) =>
        Session.Dispatch(() =>
        {
            string address = "https://example.com/" + rest;
            LinkifiedTextBlock text = new() { SourceText = line.Replace("@", address, StringComparison.Ordinal) };

            ShownContent.WhileShown([text], window =>
            {
                HyperlinkButton[] links = DescriptionLinks.In(text);
                Assert.Equal(Enumerable.Repeat(address, line.Count(letter => letter == '@')), links.Select(link => DescriptionLinks.WordsOf(link).Text));
                Assert.Equal(line.Replace('@', InPlaceOfAControl), text.Inlines?.Text);

                DescriptionLinks.Press(window, links[^1], Pressing.Invoke);
                Assert.Equal([address], _opened.Select(opened => opened.Address));
            });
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
    /// A name and a tooltip the host sets on the text are the host's still once its line has been built, and built again
    /// for another text and another contract.
    /// </summary>
    [Fact]
    public Task A_name_and_a_tooltip_the_host_sets_on_the_text_stand_through_each_line_built() => Session.Dispatch(() =>
    {
        LinkifiedTextBlock text = new();
        AutomationProperties.SetName(text, "the host's name");
        ToolTip.SetTip(text, "the host's tooltip");
        AssertTheHosts();

        text.SourceText = $"Set {Variable} or see {First}";
        AssertTheHosts();
        LinkifiedTextBlock.SetEnvVarLinks(text, new FakeEnvVarLinks());
        Assert.Equal(2, DescriptionLinks.In(text).Length);
        AssertTheHosts();
        text.SourceText = "Plain words";
        AssertTheHosts();

        void AssertTheHosts()
        {
            Assert.Equal("the host's name", AutomationProperties.GetName(text));
            Assert.Equal("the host's tooltip", ToolTip.GetTip(text));
        }
    }, CancellationToken.None);

    /// <summary>
    /// Each link's id is the text's own and then its role, so that each is found whatever words it shows; a variable or an
    /// address the line names again takes its place, from the second on; and each follows an id the host sets on the text.
    /// </summary>
    [Fact]
    public Task Each_link_s_id_is_the_text_s_own_and_its_role_numbered_where_it_repeats_and_follows_an_id_the_host_sets() =>
        Session.Dispatch(() =>
        {
            LinkifiedTextBlock text = new() { SourceText = $"Set A_B or A_B or A_C or A_B, see {First} and {First} or {Second}" };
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
                $"{text}#env:A_B", $"{text}#env2:A_B", $"{text}#env:A_C", $"{text}#env3:A_B",
                $"{text}#link:{First}", $"{text}#link2:{First}", $"{text}#link:{Second}",
            ];
        }, CancellationToken.None);

    /// <summary>
    /// The text's own id is a constant, which its <c>x:Name</c> is no id beside, and one a host's style gives it takes its
    /// place, in each link's id too.
    /// </summary>
    [Fact]
    public Task Its_id_is_a_constant_whatever_its_x_Name_and_gives_way_to_one_a_host_s_style_gives_it() => Session.Dispatch(() =>
    {
        LinkifiedTextBlock text = new() { Name = "About", SourceText = $"See {First}" };

        ShownContent.WhileShown([text], _ =>
        {
            Assert.Equal("LinkifiedText", ControlAutomationPeer.CreatePeerForElement(text).GetAutomationId());

            Application.Current!.Styles.Add(new Style(selector => selector.OfType<TextBlock>().Class("LinkifiedText"))
            {
                Setters = { new Setter(AutomationProperties.AutomationIdProperty, "about") },
            });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(
                ["about", $"about#link:{First}"],
                new Control[] { text, Assert.Single(DescriptionLinks.In(text)) }.Select(AutomationProperties.GetAutomationId));
        });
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
