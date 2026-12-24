using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using CommunityToolkit.Mvvm.Input;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// The link beside a row's name, by which a person does what the row's editor offers there, as a jump to another view of the
/// same value: shown while the editor gives it both its words and a command; pressed, reached by Tab and read as any link is;
/// its words drawn whole, in the colour the theme gives a link in each state.
/// </summary>
/// <remarks>
/// ⚠ Under Semi a link draws no fill of its own, and the headless pointer finds no letter: it finds this one by the fill the
/// package gives its words, without which a person's pointer would find the letters and not what is between them.
/// </remarks>
public sealed class PropertyEditorWrapperHeaderActionTests
{
    /// <summary>With an underscore, which a string in a button would lose, and the letter after it become an access key.</summary>
    private const string Words = "View flow_diagram";

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    public static MatrixTheoryData<HostTheme, Pressing> ThemesAndPressings =>
        new([HostTheme.Semi, HostTheme.Fluent], Enum.GetValues<Pressing>());

    public static MatrixTheoryData<HostTheme, bool> ThemesInLightAndDark =>
        new([HostTheme.Semi, HostTheme.Fluent], [false, true]);

    /// <summary>Each way of pressing it runs the editor's command once, in a locked row too, whose value alone is locked.</summary>
    [Theory]
    [MemberData(nameof(ThemesAndPressings))]
    public Task Each_way_of_pressing_it_runs_the_editor_s_command_once_in_a_locked_row_too(HostTheme theme, Pressing pressing) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            int run = 0, runWhileLocked = 0;
            PropertyEditorWrapper row = Row(new RelayCommand(() => run++));
            PropertyEditorWrapper locked = Row(new RelayCommand(() => runWhileLocked++), locked: true);

            ShownContent.WhileShown([row, locked], window =>
            {
                Assert.False(InputOf(locked).IsEffectivelyEnabled, "The second row is not locked.");
                DescriptionLinks.Press(window, LinkOf(row), pressing);
                Assert.Equal((1, 0), (run, runWhileLocked));
                DescriptionLinks.Press(window, LinkOf(locked), pressing);
                Assert.Equal((1, 1), (run, runWhileLocked));
            });
        }, CancellationToken.None);

    /// <summary>Tab goes from it to the row's input, and it is read once, right after the name, by its words.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Tab_goes_on_from_it_to_the_input_and_it_is_read_once_right_after_the_name(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        PropertyEditorWrapper row = Row(new RelayCommand(static () => { }));

        ShownContent.WhileShown([row], window =>
        {
            Assert.True(LinkOf(row).Focus(NavigationMethod.Tab), "The link took no focus.");
            DescriptionLinks.PressKey(window, PhysicalKey.Tab);
            Assert.True(InputOf(row).IsKeyboardFocusWithin, $"Tab went to {window.FocusManager?.GetFocusedElement()}.");
            DescriptionLinks.PressKey(window, PhysicalKey.Tab, RawInputModifiers.Shift);
            Assert.True(LinkOf(row).IsFocused, $"Shift and Tab went to {window.FocusManager?.GetFocusedElement()}.");

            string read = $"Button '{Words}' ({Words})";
            Assert.Equal(["Text 'name'", read], ShownContent.Read(row).SkipWhile(line => line != "Text 'name'").Take(2));
            Assert.Single(ShownContent.Read(row), line => line.Contains(Words, StringComparison.Ordinal));
            Assert.Single(ShownContent.InTheControlView(row), line => line.Contains(Words, StringComparison.Ordinal));
        });
    }, CancellationToken.None);

    /// <summary>Pointed at between its letters too, it shows its words as its tooltip.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Pointed_at_it_shows_its_words_as_its_tooltip(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        OpenTooltips.WithoutDelay(Application.Current!);
        PropertyEditorWrapper row = Row(new RelayCommand(static () => { }));

        ShownContent.WhileShown([row], window =>
            Assert.Equal([$"HyperlinkButton: {Words}"], OpenTooltips.At(window, DescriptionLinks.CentreOf(window, WordsOf(row)))));
    }, CancellationToken.None);

    /// <summary>It is drawn as it was given, its underscore with it, and no letter with Alt presses it.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Its_words_are_drawn_whole_and_no_letter_presses_it(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        int run = 0;
        PropertyEditorWrapper row = Row(new RelayCommand(() => run++));

        ShownContent.WhileShown([row], window =>
        {
            TextBlock drawn = Assert.Single(LinkOf(row).GetVisualDescendants().OfType<TextBlock>());
            Assert.Equal(Words, string.Concat(drawn.TextLayout.TextLines.SelectMany(line => line.TextRuns).Select(part => part.Text.ToString())));

            Assert.True(InputOf(row).Focus(NavigationMethod.Tab), "The row's input took no focus.");
            DescriptionLinks.PressKey(window, PhysicalKey.D, RawInputModifiers.Alt);
            Assert.Equal(0, run);
        });
    }, CancellationToken.None);

    /// <summary>
    /// It is shown while its editor gives it both words and a command, as each comes and goes while the row is shown; and
    /// while it is not, nothing of it is read. Its words, its name and its tooltip follow its editor's.
    /// </summary>
    [Fact]
    public Task It_is_shown_and_read_only_while_it_has_both_words_and_a_command() => Session.Dispatch(() =>
    {
        PropertyEditorWrapper row = Row(command: null, words: null);
        StringPropertyEditorViewModel editor = Assert.IsType<StringPropertyEditorViewModel>(row.DataContext);
        RelayCommand command = new(static () => { });

        ShownContent.WhileShown([row], _ =>
        {
            Check(shown: false);
            editor.HeaderActionText = Words;
            Check(shown: false);
            editor.HeaderActionCommand = command;
            Check(shown: true);
            editor.HeaderActionText = "";
            Check(shown: false);
            editor.HeaderActionText = "View as text";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(("View as text", "View as text"), (WordsOf(row).Text, ToolTip.GetTip(LinkOf(row))));
            Assert.Contains("Button 'View as text' (View as text)", ShownContent.Read(row));
            editor.HeaderActionText = Words;
            Check(shown: true);
            editor.HeaderActionCommand = null;
            Check(shown: false);
        });

        void Check(bool shown)
        {
            Dispatcher.UIThread.RunJobs();
            string what = $"with the words '{editor.HeaderActionText}' and {(editor.HeaderActionCommand is null ? "no" : "a")} command";
            MessageAssert.Equal(shown, LinkOf(row).IsEffectivelyVisible, $"Whether the link is shown {what}");
            MessageAssert.Equal(shown, ShownContent.Read(row).Any(line => line.StartsWith($"Button '{Words}'", StringComparison.Ordinal)), $"Whether the link is read {what}");
        }
    }, CancellationToken.None);

    /// <summary>
    /// At rest, pointed at, pressed and disabled by its command, in Light and in Dark, its words are drawn in the colour the
    /// theme draws a link of a host's own in that state; and it is enabled again as its command is.
    /// </summary>
    [Theory]
    [MemberData(nameof(ThemesInLightAndDark))]
    public Task In_each_state_its_words_take_the_colour_the_theme_gives_a_link(HostTheme theme, bool dark) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        application.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        bool can = true;
        RelayCommand command = new(static () => { }, () => can);
        PropertyEditorWrapper row = Row(command);
        TextBlock hosts = new() { Text = "a link of the host's", Background = Brushes.Transparent };
        HyperlinkButton own = new() { Content = hosts, Command = command };

        ShownContent.WhileShown([row, own], window =>
        {
            HyperlinkButton link = LinkOf(row);
            string[] themes = InEachState(own, hosts);
            Assert.Equal(themes, InEachState(link, WordsOf(row)));

            // Each theme draws one it disables apart from one at rest, so words that kept their colour would show.
            Assert.NotEqual(themes[0], themes[^1]);

            string[] InEachState(HyperlinkButton button, TextBlock words)
            {
                string atRest = Colour();
                Point centre = DescriptionLinks.CentreOf(window, words);
                window.MouseMove(centre, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.True(button.IsPointerOver, "The link is not pointed at.");
                string pointedAt = Colour();
                window.MouseDown(centre, MouseButton.Left, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                Assert.True(button.IsPressed, "The link is not pressed.");
                string pressed = Colour();
                window.MouseUp(centre, MouseButton.Left, RawInputModifiers.None);
                window.MouseMove(new Point(window.Width - 5, window.Height - 5), RawInputModifiers.None);

                Allow(false);
                Assert.False(button.IsEffectivelyEnabled, "The link is not disabled, though its command is.");
                string disabled = Colour();
                Allow(true);
                Assert.True(button.IsEffectivelyEnabled, "The link stayed disabled, though its command is not.");
                Assert.Equal(atRest, Colour());
                return [atRest, pointedAt, pressed, disabled];

                string Colour() => Palette.Describe(words.Foreground);
            }

            void Allow(bool allowed)
            {
                can = allowed;
                command.NotifyCanExecuteChanged();
                Dispatcher.UIThread.RunJobs();
            }
        });
    }, CancellationToken.None);

    /// <summary>
    /// A host's style for every text block, with a condition or without, changes neither the colour nor the size of its words,
    /// where it changes those of a text beside the row.
    /// </summary>
    [Theory]
    [InlineData(HostTheme.Semi, false)]
    [InlineData(HostTheme.Semi, true)]
    [InlineData(HostTheme.Fluent, false)]
    [InlineData(HostTheme.Fluent, true)]
    public Task A_host_s_style_for_every_text_block_changes_neither_its_colour_nor_its_size(HostTheme theme, bool conditional) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            application.Styles.Add(new Style(selector => conditional ? selector.OfType<TextBlock>().Not(not => not.Class("NothingHere")) : selector.OfType<TextBlock>())
            {
                Setters = { new Setter(TextBlock.ForegroundProperty, Brushes.HotPink), new Setter(TextBlock.FontSizeProperty, 31.0) },
            });
            PropertyEditorWrapper row = Row(new RelayCommand(static () => { }));
            HyperlinkButton own = new() { Content = "a link of the host's" };
            TextBlock beside = new() { Text = "a text of the host's" };

            ShownContent.WhileShown([row, own, beside], _ =>
            {
                Assert.Equal((Brushes.HotPink, 31), (beside.Foreground, beside.FontSize));
                Assert.Equal(Palette.Describe(own.Foreground), Palette.Describe(WordsOf(row).Foreground));
                Assert.Equal(12, WordsOf(row).FontSize);
            });
        }, CancellationToken.None);

    private static PropertyEditorWrapper Row(IRelayCommand? command, string? words = Words, bool locked = false) => new()
    {
        DataContext = new StringPropertyEditorViewModel(new FakeEditorSchema("settings.name") { IsReadOnly = locked }, FakeEditorScope.User)
        {
            HeaderActionText = words, HeaderActionCommand = command,
        },
    };

    private static HyperlinkButton LinkOf(PropertyEditorWrapper row) =>
        Assert.Single(row.GetVisualDescendants().OfType<HyperlinkButton>(), button => button.Classes.Contains("HeaderAction"));

    private static TextBlock WordsOf(PropertyEditorWrapper row) => Assert.IsType<TextBlock>(LinkOf(row).Content);

    private static TextBox InputOf(PropertyEditorWrapper row) =>
        Assert.Single(row.GetVisualDescendants().OfType<TextBox>(), box => box.Classes.Contains("StringInput"));
}
