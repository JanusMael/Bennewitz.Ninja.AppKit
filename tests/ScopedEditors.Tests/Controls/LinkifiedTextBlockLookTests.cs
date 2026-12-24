using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Media.Transformation;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// A description's links look like the text of their line (<c>plans/00010</c>, decisions 4 and 7), under Semi and under
/// Fluent, each of which gives a button of the kind they are a size, a weight, a fill and a press of its own: each is set
/// in its line's font, on its baseline and no taller than one of its lines; an address is underlined and a variable not; in each state each
/// is drawn in its key, unfilled, unbordered and unscaled; and the words are drawn whole, an underscore among them.
/// </summary>
/// <remarks>
/// A state is brought about by the headless platform's mouse and keyboard, and what a style sets is read below any
/// transition of the theme's, since Fluent's press shrinks a button over a few frames and a test reads the first.
/// </remarks>
public sealed class LinkifiedTextBlockLookTests : IDisposable
{
    private const string Variable = "EDITOR_HOME_DIR";
    private const string Address = "https://example.com/docs";

    /// <summary>Two of the package's faces, so a font a test gives is there on every machine.</summary>
    private static readonly FontFamily Mono = new("avares://ScopedEditors.AvaloniaUI/Assets/Fonts#JetBrains Mono");

    private static readonly FontFamily MonoNL = new("avares://ScopedEditors.AvaloniaUI/Assets/Fonts#JetBrains Mono NL");

    private readonly List<string> _opened = [];

    /// <summary>What the opener says of each address it is given.</summary>
    private bool _takes = true;

    public LinkifiedTextBlockLookTests()
    {
        LinkifiedTextBlock.ResetForTests();
        LinkifiedTextBlock.OpenLink = Open;
    }

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    public static MatrixTheoryData<HostTheme, bool> ThemesInLightAndDark =>
        new([HostTheme.Semi, HostTheme.Fluent], [false, true]);

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public void Dispose()
    {
        LinkifiedTextBlock.ResetForTests();
    }

    // -----------------------------------------------------------------------
    // The line's font
    // -----------------------------------------------------------------------

    /// <summary>
    /// Each link's words are in their line's family, size, style, weight and stretch, through each change of them while
    /// shown; the link is as big as its words, and no taller than a line of the text that holds no link; its words stand
    /// level with those beside them, within the pixel a control is laid out to; and it makes its line no taller by more than
    /// that and the gap its font asks for between two lines. The text asks for the height its lines have.
    /// </summary>
    /// <remarks>
    /// Avalonia 12.1.3 adds that gap to a line's height once more where the line holds a control whose own words have it
    /// already. Most faces ask for none, as the package's two do; the headless platform's own asks for one.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_link_is_in_its_line_s_font_through_each_change_of_it_no_taller_than_a_line_and_level_with_its_words(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);

            // The first sentence is a paragraph of its own, and holds no link.
            LinkifiedTextBlock text = new() { SourceText = $"No link stands here. Set {Variable} or see {Address}" };
            LinkifiedTextBlock.SetEnvVarLinks(text, new FakeEnvVarLinks());

            ShownContent.WhileShown([text], _ =>
            {
                Check("as the theme gives it");
                new Font(Mono, 24, FontStyle.Italic, FontWeight.Bold, FontStretch.Normal).Give(text);
                Check("large, bold and italic");
                new Font(MonoNL, 10, FontStyle.Normal, FontWeight.Light, FontStretch.Normal).Give(text);
                Check("small and light");
            });

            void Check(string what)
            {
                Dispatcher.UIThread.RunJobs();
                double line = text.TextLayout.TextLines[0].Height;
                AssertAsHighAsItsLines(text, what);
                HyperlinkButton[] links = DescriptionLinks.In(text);
                Assert.Equal([Variable, Address], links.Select(link => DescriptionLinks.WordsOf(link).Text));

                foreach (HyperlinkButton link in links)
                {
                    TextBlock words = DescriptionLinks.WordsOf(link);
                    Assert.Equal(Font.Of(text), Font.Of(words));

                    // Avalonia lays a control out on whole pixels, and a line of text as high as its font makes it.
                    Assert.True(
                        link.Bounds.Height > 0 && link.Bounds.Height <= Math.Ceiling(line),
                        $"{words.Text}, {what}, is {link.Bounds.Height} high, where a line of its text is {line}.");
                    Assert.True(
                        Math.Abs(link.Bounds.Width - words.Bounds.Width) < 1 && Math.Abs(link.Bounds.Height - words.Bounds.Height) < 1,
                        $"{words.Text}, {what}, is {link.Bounds.Size} around words of {words.Bounds.Size}.");

                    (double beside, double own, double height) = Baselines(text, link);
                    Assert.True(Math.Abs(own - beside) <= 1, $"{words.Text}, {what}, stands at {own}, where the words beside it stand at {beside}.");
                    Assert.True(
                        height <= line + GapOf(text) + 1,
                        $"The line of {words.Text}, {what}, is {height} high, where one with no link is {line} and the gap {GapOf(text)}.");
                }
            }

            static double GapOf(TextBlock text)
            {
                FontMetrics metrics = new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch).GlyphTypeface.Metrics;
                return metrics.LineGap * text.FontSize / metrics.DesignEmHeight;
            }
        }, CancellationToken.None);

    /// <summary>
    /// A link a host's own style gives room around its words, in the button and around it, stands level with its line all the
    /// same, and so does one on the same line whose room is below its words alone.
    /// </summary>
    /// <remarks>
    /// Two links with their room on different sides, on one line: on a line of its own a link makes the line as high as it is
    /// itself, and stands level with it however it is placed there.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_link_given_room_around_its_words_by_a_host_s_style_stands_level_with_its_line(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        application.Styles.Add(new Style(selector => selector.OfType<TextBlock>().Class("LinkifiedText").Descendant().OfType<HyperlinkButton>())
        {
            Setters =
            {
                new Setter(Layoutable.MarginProperty, new Thickness(3, 7, 3, 1)),
                new Setter(TemplatedControl.PaddingProperty, new Thickness(4, 5, 4, 2)),
                new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(1, 2, 1, 1)),
            },
        });
        application.Styles.Add(new Style(selector => selector.OfType<HyperlinkButton>().Descendant().OfType<TextBlock>())
        {
            Setters = { new Setter(Layoutable.MarginProperty, new Thickness(0, 6, 0, 0)), new Setter(TextBlock.PaddingProperty, new Thickness(0, 4, 0, 0)) },
        });
        application.Styles.Add(new Style(selector => selector.OfType<HyperlinkButton>().Template().OfType<ContentPresenter>())
        {
            Setters = { new Setter(Layoutable.MarginProperty, new Thickness(0, 9, 0, 0)) },
        });
        application.Styles.Add(new Style(selector => selector.OfType<TextBlock>().Class("LinkifiedText").Descendant().OfType<HyperlinkButton>().Class("EnvVar"))
        {
            Setters =
            {
                new Setter(Layoutable.MarginProperty, new Thickness(0, 0, 0, 30)),
                new Setter(TemplatedControl.PaddingProperty, default(Thickness)),
                new Setter(TemplatedControl.BorderThicknessProperty, default(Thickness)),
            },
        });
        LinkifiedTextBlock text = new() { SourceText = $"No link stands here. Set {Variable} or see {Address}", FontSize = 20, Width = 1200 };
        LinkifiedTextBlock.SetEnvVarLinks(text, new FakeEnvVarLinks());

        ShownContent.WhileShown([text], _ =>
        {
            HyperlinkButton[] links = DescriptionLinks.In(text);
            Assert.Equal([new Thickness(0, 0, 0, 30), new Thickness(3, 7, 3, 1)], links.Select(link => link.Margin));
            Assert.All(links, link => Assert.Equal(new Thickness(0, 9, 0, 0), link.Presenter!.Margin));
            AssertLevelOnOneLine(text, "as it is first shown");
        });
    }, CancellationToken.None);

    /// <summary>
    /// The links stay level with their line, and the text as high as its lines, as a host's style gives them room and takes it
    /// away again, and as Fluent takes Semi's place, all while they are shown.
    /// </summary>
    [Fact]
    public Task A_link_stays_level_with_its_line_as_styles_and_the_theme_change_while_it_is_shown() => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Style aroundTheWords = new(selector => selector.OfType<HyperlinkButton>().Descendant().OfType<TextBlock>())
        {
            Setters = { new Setter(Layoutable.MarginProperty, new Thickness(0, 11, 0, 0)), new Setter(TextBlock.PaddingProperty, new Thickness(0, 5, 0, 0)) },
        };
        Style aroundTheVariable = new(selector => selector.OfType<HyperlinkButton>().Class("EnvVar"))
        {
            Setters = { new Setter(Layoutable.MarginProperty, new Thickness(0, 13, 0, 0)) },
        };
        LinkifiedTextBlock text = new() { SourceText = $"No link stands here. Set {Variable} or see {Address}", Width = 1200 };
        LinkifiedTextBlock.SetEnvVarLinks(text, new FakeEnvVarLinks());

        ShownContent.WhileShown([text], _ =>
        {
            Check("as it is first shown");
            foreach (Style style in (Style[])[aroundTheWords, aroundTheVariable])
            {
                double height = text.Bounds.Height;
                application.Styles.Add(style);
                Check("given room");
                Assert.True(text.Bounds.Height > height, "The style gave no link any room.");
                application.Styles.Remove(style);
                Check("with the room taken away");
            }

            Palette.Use(application, HostTheme.Fluent);
            Check("under Fluent");
            application.Styles.Add(aroundTheWords);
            Check("given room under Fluent");
        });

        void Check(string what)
        {
            Dispatcher.UIThread.RunJobs();
            AssertLevelOnOneLine(text, what);
        }
    }, CancellationToken.None);

    /// <summary>
    /// A host's style for every text block reaches a link through its line alone: the link is in the font the style gives
    /// its line, and in its line's own where the line has one; and it keeps its key's colour, and an address its
    /// underline. So it does whether the host's style has a condition or not.
    /// </summary>
    /// <remarks>
    /// A value the words only inherited from their button would lose to such a style, and one set on them by a style of
    /// the package's to such a style with a condition.
    /// </remarks>
    [Theory]
    [InlineData(HostTheme.Semi, false)]
    [InlineData(HostTheme.Semi, true)]
    [InlineData(HostTheme.Fluent, false)]
    [InlineData(HostTheme.Fluent, true)]
    public Task A_host_s_style_for_every_text_block_reaches_a_link_through_its_line_alone_and_changes_no_colour_or_underline(
        HostTheme theme, bool conditional) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            application.RequestedThemeVariant = ThemeVariant.Light;
            ResourceDictionary palette = Palette.Dictionary();
            Font hosts = new(Mono, 21, FontStyle.Italic, FontWeight.Bold, FontStretch.Expanded);
            Font own = new(MonoNL, 12, FontStyle.Normal, FontWeight.Light, FontStretch.Condensed);
            application.Styles.Add(new Style(selector => conditional ? selector.OfType<TextBlock>().Not(not => not.Class("NothingHere")) : selector.OfType<TextBlock>())
            {
                Setters =
                {
                    new Setter(TextBlock.ForegroundProperty, Brushes.HotPink),
                    new Setter(TextBlock.TextDecorationsProperty, TextDecorations.Strikethrough),
                    new Setter(TextBlock.FontFamilyProperty, hosts.Family),
                    new Setter(TextBlock.FontSizeProperty, hosts.Size),
                    new Setter(TextBlock.FontStyleProperty, hosts.Style),
                    new Setter(TextBlock.FontWeightProperty, hosts.Weight),
                    new Setter(TextBlock.FontStretchProperty, hosts.Stretch),
                },
            });
            LinkifiedTextBlock plain = new() { SourceText = $"Set {Variable} or see {Address}" };
            LinkifiedTextBlock inItsOwnFont = new() { SourceText = $"Set {Variable} or see {Address}" };
            own.Give(inItsOwnFont);
            LinkifiedTextBlock.SetEnvVarLinks(plain, new FakeEnvVarLinks());
            LinkifiedTextBlock.SetEnvVarLinks(inItsOwnFont, new FakeEnvVarLinks());

            ShownContent.WhileShown([plain, inItsOwnFont], _ =>
            {
                Check(plain, hosts);
                Check(inItsOwnFont, own);
            });

            void Check(LinkifiedTextBlock text, Font font)
            {
                Assert.Equal(font, Font.Of(text));
                Assert.Same(Brushes.HotPink, text.Foreground);
                Assert.Equal([TextDecorationLocation.Strikethrough], DecorationsOf(text));

                TextBlock variable = DescriptionLinks.WordsOf(DescriptionLinks.OfKind(text, "EnvVar"));
                TextBlock address = DescriptionLinks.WordsOf(DescriptionLinks.OfKind(text, "Link"));
                Assert.Equal(font, Font.Of(variable));
                Assert.Equal(font, Font.Of(address));
                Assert.Equal(Palette.ColourIn(palette, ThemeVariant.Light, EditorColors.EnvVarBrush), Palette.Drawn(variable.Foreground));
                Assert.Equal(Palette.ColourIn(palette, ThemeVariant.Light, EditorColors.LinkBrush), Palette.Drawn(address.Foreground));
                Assert.Empty(DecorationsOf(variable));
                Assert.Equal([TextDecorationLocation.Underline], DecorationsOf(address));
            }
        }, CancellationToken.None);

    /// <summary>
    /// A host's plain style for every link button, as one for the links of its own pages, changes nothing of a
    /// description's links that makes them look like the text of their line: their font, their keys' colours, the
    /// underline an address alone has, and no padding, border, margin, smallest size, fill or transform. A link of the
    /// host's own beside them takes the style whole.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_host_s_style_for_every_link_button_leaves_a_description_s_links_as_the_text_of_their_line(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            application.RequestedThemeVariant = ThemeVariant.Light;
            ResourceDictionary palette = Palette.Dictionary();
            Font hosts = new(MonoNL, 30, FontStyle.Italic, FontWeight.Black, FontStretch.Expanded);
            application.Styles.Add(new Style(selector => selector.OfType<HyperlinkButton>())
            {
                Setters =
                {
                    new Setter(TemplatedControl.FontFamilyProperty, hosts.Family),
                    new Setter(TemplatedControl.FontSizeProperty, hosts.Size),
                    new Setter(TemplatedControl.FontStyleProperty, hosts.Style),
                    new Setter(TemplatedControl.FontWeightProperty, hosts.Weight),
                    new Setter(TemplatedControl.FontStretchProperty, hosts.Stretch),
                    new Setter(TemplatedControl.ForegroundProperty, Brushes.HotPink),
                    new Setter(TextBlock.TextDecorationsProperty, TextDecorations.Strikethrough),
                    new Setter(TemplatedControl.PaddingProperty, new Thickness(7)),
                    new Setter(TemplatedControl.BorderThicknessProperty, new Thickness(3)),
                    new Setter(Layoutable.MarginProperty, new Thickness(4)),
                    new Setter(Layoutable.MinWidthProperty, 500.0),
                    new Setter(Layoutable.MinHeightProperty, 60.0),
                    new Setter(TemplatedControl.BackgroundProperty, Brushes.Yellow),
                    new Setter(Visual.RenderTransformProperty, TransformOperations.Parse("scale(2)")),
                },
            });
            LinkifiedTextBlock text = new() { SourceText = $"Set {Variable} or see {Address}" };
            LinkifiedTextBlock.SetEnvVarLinks(text, new FakeEnvVarLinks());
            HyperlinkButton own = new() { Content = new TextBlock { Text = "a page of the host's" } };

            ShownContent.WhileShown([text, own], _ =>
            {
                Assert.Equal(
                    new Look(hosts, Colors.HotPink, "Strikethrough", new Thickness(7), new Thickness(3), new Thickness(4), new Size(500, 60), Colors.Yellow, Matrix.CreateScale(2, 2)),
                    Look.Of(own));
                Assert.Equal(AsTheLine(EditorColors.EnvVarBrush, ""), Look.Of(DescriptionLinks.OfKind(text, "EnvVar")));
                Assert.Equal(AsTheLine(EditorColors.LinkBrush, "Underline"), Look.Of(DescriptionLinks.OfKind(text, "Link")));
            });

            Look AsTheLine(string key, string decorations) =>
                new(Font.Of(text), Palette.ColourIn(palette, ThemeVariant.Light, key), decorations, default, default, default, default, Colors.Transparent, Matrix.Identity);
        }, CancellationToken.None);

    /// <summary>
    /// A link button of the host's own, outside a description, takes the palette's colour by the class <c>Link</c> or
    /// <c>EnvVar</c> and keeps everything else its theme gives one, at rest, pointed at and pressed: what takes a
    /// description's links back to the text of their line reaches no other.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_host_s_own_link_of_either_class_takes_its_colour_and_keeps_the_rest_of_its_theme_s_look(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            application.RequestedThemeVariant = ThemeVariant.Light;
            ResourceDictionary palette = Palette.Dictionary();
            HyperlinkButton[] own = [Own(), Own("Link"), Own("EnvVar")];

            ShownContent.WhileShown(own, window =>
            {
                Assert.Equal(Palette.ColourIn(palette, ThemeVariant.Light, EditorColors.LinkBrush), Palette.Drawn(own[1].Foreground));
                Assert.Equal(Palette.ColourIn(palette, ThemeVariant.Light, EditorColors.EnvVarBrush), Palette.Drawn(own[2].Foreground));

                (Look Look, Color? Behind)[] themes = InEachState(own[0]);
                Assert.Equal(themes, InEachState(own[1]));
                Assert.Equal(themes, InEachState(own[2]));

                // Fluent gives a link button each thing a description's links are taken back from, so a loss of any would show.
                if (theme == HostTheme.Fluent)
                {
                    Look atRest = themes[0].Look;
                    Assert.NotEqual(default, atRest.Padding);
                    Assert.NotEqual(default, atRest.Border);
                    Assert.Equal("Underline", atRest.Decorations);
                    Assert.True(themes[1].Behind is { A: > 0 }, "Fluent fills no link that is pointed at.");
                    Assert.False(themes[2].Look.Transform.IsIdentity, "Fluent's press shrinks no link.");
                }

                (Look Look, Color? Behind)[] InEachState(HyperlinkButton link)
                {
                    (Look, Color?) atRest = AsItIs();
                    Point centre = DescriptionLinks.CentreOf(window, link);
                    window.MouseMove(centre, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    Assert.True(link.IsPointerOver, "The link is not pointed at.");
                    (Look, Color?) pointedAt = AsItIs();
                    window.MouseDown(centre, MouseButton.Left, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    Assert.True(link.IsPressed, "The link is not pressed.");
                    (Look, Color?) pressed = AsItIs();
                    window.MouseUp(centre, MouseButton.Left, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    return [atRest, pointedAt, pressed];

                    (Look, Color?) AsItIs() =>
                        (Look.Of(link) with { Colour = null }, Palette.Drawn(link.Presenter?.GetBaseValue(ContentPresenter.BackgroundProperty).GetValueOrDefault()));
                }
            });

            // The headless platform's mouse finds it by the fill of what it holds, since under Semi it draws none itself.
            static HyperlinkButton Own(params string[] classes)
            {
                HyperlinkButton link = new() { Content = new Border { Background = Brushes.Transparent, Child = new TextBlock { Text = "a page of the host's" } } };
                link.Classes.AddRange(classes);
                return link;
            }
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Its colour, in each state
    // -----------------------------------------------------------------------

    /// <summary>
    /// At rest, pointed at, pressed by the mouse or by Space, with the keyboard's focus and in a disabled line, an address
    /// and a variable are each drawn in its key, the address underlined and the variable not, with no fill, no border, no
    /// press that shrinks them and no size of their own, under a hand; and so is a visited address, in its own key.
    /// </summary>
    [Theory]
    [MemberData(nameof(ThemesInLightAndDark))]
    public Task In_each_state_each_link_is_drawn_in_its_key_unfilled_unbordered_and_unscaled(HostTheme theme, bool dark) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            ThemeVariant variant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
            application.RequestedThemeVariant = variant;
            ResourceDictionary palette = Palette.Dictionary();
            FakeEnvVarLinks variables = new();
            LinkifiedTextBlock text = new() { SourceText = $"Set {Variable} or see {Address}" };
            LinkifiedTextBlock.SetEnvVarLinks(text, variables);
            List<string> wrong = [];

            ShownContent.WhileShown([text], window =>
            {
                HyperlinkButton variable = DescriptionLinks.OfKind(text, "EnvVar");
                HyperlinkButton address = DescriptionLinks.OfKind(text, "Link");
                (Size Variable, Size Address) atRest = (variable.Bounds.Size, address.Bounds.Size);
                Point elsewhere = new(window.Width - 5, window.Height - 5);

                // A press acts as it begins, so the opener takes nothing while the states of a link never opened are looked
                // at. Each is pressed twice, by the mouse and by Space, and acts once each time, wherever it is let go.
                _takes = false;
                InEachState(variable, EditorColors.EnvVarBrush, "", underlined: false, atRest.Variable);
                Assert.Equal([Variable, Variable], variables.Navigated);
                InEachState(address, EditorColors.LinkBrush, "", underlined: true, atRest.Address);
                Assert.Equal([Address, Address], _opened);
                Assert.False(address.IsVisited);

                _takes = true;
                DescriptionLinks.Press(window, address, Pressing.Invoke);
                Assert.True(address.IsVisited);
                InEachState(address, EditorColors.VisitedBrush, "visited, ", underlined: true, atRest.Address);

                void InEachState(HyperlinkButton link, string key, string visited, bool underlined, Size atRest)
                {
                    Check("at rest");

                    Point centre = DescriptionLinks.CentreOf(window, link);
                    window.MouseMove(centre, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    Assert.True(link.IsPointerOver, "The link is not pointed at.");
                    Check("pointed at");

                    window.MouseDown(centre, MouseButton.Left, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    Assert.True(link.IsPressed, "The link is not pressed.");
                    Check("pressed");

                    window.MouseMove(elsewhere, RawInputModifiers.None);
                    window.MouseUp(elsewhere, MouseButton.Left, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    Assert.False(link.IsPointerOver || link.IsPressed, "The link is still pointed at, or pressed.");

                    Assert.True(link.Focus(NavigationMethod.Tab), "The link took no focus.");
                    Dispatcher.UIThread.RunJobs();
                    Check("with the keyboard's focus");

                    window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    Assert.True(link.IsPressed, "The link is not pressed by Space.");
                    Check("pressed by Space");

                    text.IsEnabled = false;
                    window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    Assert.False(link.IsEffectivelyEnabled || link.IsFocused || link.IsPressed, "The link is not disabled, or still focused or pressed.");
                    Check("in a disabled line");
                    text.IsEnabled = true;
                    Dispatcher.UIThread.RunJobs();

                    void Check(string state)
                    {
                        TextBlock words = DescriptionLinks.WordsOf(link);
                        ContentPresenter presenter = link.Presenter ?? throw new InvalidOperationException("The link has no presenter.");
                        Color wanted = Palette.ColourIn(palette, variant, key);
                        ITransform? scale = link.GetBaseValue(Visual.RenderTransformProperty).GetValueOrDefault();
                        IBrush? fill = presenter.GetBaseValue(ContentPresenter.BackgroundProperty).GetValueOrDefault();
                        Expect(Palette.Drawn(words.Foreground) == wanted, $"is drawn in {Palette.Describe(words.Foreground)}, where {key} is {wanted}");
                        Expect((words.Opacity, presenter.Opacity, link.Opacity) == (1, 1, 1), $"is faded to {words.Opacity}, {presenter.Opacity} and {link.Opacity}");
                        Expect(DecorationsOf(words).SequenceEqual(underlined ? [TextDecorationLocation.Underline] : []), $"has the decorations [{string.Join(", ", DecorationsOf(words))}]");
                        Expect(!Paints(link.Background) && !Paints(fill), $"is filled with {Palette.Describe(link.Background)}, its presenter with {Palette.Describe(fill)}");
                        Expect(link.BorderThickness == default && presenter.BorderThickness == default, $"has a border of {link.BorderThickness}, its presenter one of {presenter.BorderThickness}");
                        Expect((scale?.Value ?? Matrix.Identity).IsIdentity, $"is drawn through {scale?.Value}");
                        Expect(link.Bounds.Size == atRest, $"is {link.Bounds.Size}, where it was {atRest} at first");
                        Expect(link.Cursor?.ToString() == "Hand", $"is under the cursor {link.Cursor?.ToString() ?? "of what is around it"}");

                        void Expect(bool right, string what)
                        {
                            if (!right)
                            {
                                wrong.Add($"{words.Text}, {visited}{state}, {what}");
                            }
                        }
                    }
                }
            });

            Assert.True(wrong.Count == 0, $"Under {theme} in {variant}:\n  " + string.Join("\n  ", wrong));
        }, CancellationToken.None);

    /// <summary>
    /// Through each change of theme while shown, an address opened before its text was built, and one opened while it is
    /// shown, are drawn in <c>LE.VisitedBrush</c>, and one never opened in <c>LE.LinkBrush</c>.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_link_opened_before_its_text_was_built_or_while_shown_takes_VisitedBrush_through_each_change(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            ResourceDictionary palette = Palette.Dictionary();
            application.RequestedThemeVariant = ThemeVariant.Light;
            (string Before, string Shown, string Never) to = ("https://example.com/before", "https://example.com/shown", "https://example.com/never");
            LinkifiedTextBlock earlier = new() { SourceText = $"See {to.Before}" };
            ShownContent.WhileShown([earlier], window => DescriptionLinks.Press(window, Assert.Single(DescriptionLinks.In(earlier)), Pressing.Invoke));
            LinkifiedTextBlock text = new() { SourceText = $"See {to.Before} or {to.Shown} or {to.Never}" };
            List<string> wrong = [];

            ShownContent.WhileShown([text], window =>
            {
                HyperlinkButton[] links = DescriptionLinks.In(text);

                // Looked at first, since a link of this text that opens marks every one whose address was opened by then.
                Check(links[0], "opened before its text was built, with none of its links pressed yet", EditorColors.VisitedBrush);
                Check(links[1], "not yet opened", EditorColors.LinkBrush);
                DescriptionLinks.Press(window, links[1], Pressing.Click);
                Assert.Equal([to.Before, to.Shown], _opened);

                foreach (ThemeVariant variant in Palette.Changes)
                {
                    application.RequestedThemeVariant = variant;
                    Dispatcher.UIThread.RunJobs();
                    Assert.Equal(variant, window.ActualThemeVariant);
                    Check(links[0], "opened before its text was built", EditorColors.VisitedBrush);
                    Check(links[1], "opened while shown", EditorColors.VisitedBrush);
                    Check(links[2], "never opened", EditorColors.LinkBrush);
                }

                void Check(HyperlinkButton link, string what, string key)
                {
                    ThemeVariant variant = window.ActualThemeVariant;
                    IBrush? drawn = DescriptionLinks.WordsOf(link).Foreground;
                    Color wanted = Palette.ColourIn(palette, variant, key);
                    if (Palette.Drawn(drawn) != wanted)
                    {
                        wrong.Add($"The link {what} in {variant} is drawn in {Palette.Describe(drawn)}, where {key} is {wanted}");
                    }
                }
            });

            Assert.True(wrong.Count == 0, $"Under {theme}:\n  " + string.Join("\n  ", wrong));
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Its words, drawn whole
    // -----------------------------------------------------------------------

    /// <summary>
    /// A name and an address that hold underscores are drawn whole, and no letter with Alt presses them. A link that holds
    /// the same words as a string stands below, and shows what each theme makes of one: drawn without its first
    /// underscore, and pressed by the letter after it. The letter clicks it because nothing else in the window answers to
    /// that letter: where two do, Avalonia gives the next one the focus and clicks neither.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_name_and_an_address_with_underscores_are_drawn_whole_and_no_letter_presses_them(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            FakeEnvVarLinks variables = new();
            LinkifiedTextBlock text = new() { SourceText = "Set A_B_C or see https://example.com/a_page_here" };
            LinkifiedTextBlock.SetEnvVarLinks(text, variables);
            HyperlinkButton name = new() { Content = "A_B_C" };
            HyperlinkButton address = new() { Content = "https://example.com/a_page_here" };
            List<string> clicked = [];
            name.Click += (_, _) => clicked.Add("the name");
            address.Click += (_, _) => clicked.Add("the address");

            ShownContent.WhileShown([text, name, address], window =>
            {
                Assert.Equal(["A_B_C", "https://example.com/a_page_here"], DescriptionLinks.In(text).Select(DrawnIn));
                Assert.Equal(["AB_C", "https://example.com/apage_here"], new[] { name, address }.Select(DrawnIn));

                Assert.True(address.Focus(NavigationMethod.Tab));
                DescriptionLinks.PressKey(window, PhysicalKey.B, RawInputModifiers.Alt);
                DescriptionLinks.PressKey(window, PhysicalKey.P, RawInputModifiers.Alt);

                Assert.Equal(["the name", "the address"], clicked);
                Assert.Empty(variables.Navigated);
                Assert.Empty(_opened);
            });
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>
    /// Where the words of the line of <paramref name="text"/> that holds the middle of <paramref name="link"/> stand, where
    /// the link's own stand, both from the text's top, and how high that line is.
    /// </summary>
    private static (double Beside, double Own, double Height) Baselines(LinkifiedTextBlock text, HyperlinkButton link)
    {
        TextBlock words = DescriptionLinks.WordsOf(link);
        double own = words.TranslatePoint(new Point(0, words.Padding.Top + words.TextLayout.Baseline), text)!.Value.Y;
        double top = 0;
        foreach (TextLine line in text.TextLayout.TextLines)
        {
            if (link.Bounds.Center.Y < top + line.Height)
            {
                return (top + line.Baseline, own, line.Height);
            }

            top += line.Height;
        }

        throw new InvalidOperationException($"No line of the text holds {link.Bounds}.");
    }

    /// <summary>The two links of <paramref name="text"/> are on one line, each level with it, and the text is as high as its lines.</summary>
    private static void AssertLevelOnOneLine(LinkifiedTextBlock text, string what)
    {
        AssertAsHighAsItsLines(text, what);
        HyperlinkButton[] links = DescriptionLinks.In(text);
        Assert.Equal(2, links.Length);
        (double Beside, double Own, double Height)[] baselines = [.. links.Select(link => Baselines(text, link))];
        Assert.True(baselines[0].Beside.Equals(baselines[1].Beside), $"The two links, {what}, are on two lines, so neither makes the other's line higher.");
        Assert.All(
            links.Zip(baselines),
            pair => Assert.True(
                Math.Abs(pair.Second.Own - pair.Second.Beside) <= 1,
                $"{DescriptionLinks.WordsOf(pair.First).Text}, {what}, stands at {pair.Second.Own}, where the words beside it stand at {pair.Second.Beside}."));
    }

    /// <summary><paramref name="text"/> asks for the height its lines have, within the pixel it is laid out to.</summary>
    /// <remarks>
    /// ⚠ A line's own height tells nothing of what the text was measured at: read after the text is arranged, its lines are
    /// built again, with what each link says by then.
    /// </remarks>
    private static void AssertAsHighAsItsLines(TextBlock text, string what)
    {
        double lines = text.TextLayout.TextLines.Sum(line => line.Height);
        Assert.True(Math.Abs(text.DesiredSize.Height - lines) <= 1, $"The text, {what}, asks for {text.DesiredSize.Height}, where its lines are {lines} high.");
    }

    /// <summary>The text <paramref name="link"/> draws, which a theme's template makes of a string it holds too.</summary>
    private static string DrawnIn(HyperlinkButton link)
    {
        TextBlock drawn = Assert.Single(link.GetVisualDescendants().OfType<TextBlock>());
        return string.Concat(drawn.TextLayout.TextLines.SelectMany(line => line.TextRuns).Select(run => run.Text.ToString()));
    }

    private static TextDecorationLocation[] DecorationsOf(TextBlock text) =>
        [.. text.TextDecorations?.Select(decoration => decoration.Location) ?? []];

    /// <summary>Whether <paramref name="brush"/> puts any colour on the screen.</summary>
    private static bool Paints(IBrush? brush) => brush is not null && Palette.Drawn(brush) is not { A: 0 };

    private Task<bool> Open(Visual from, Uri address)
    {
        _opened.Add(address.ToString());
        return Task.FromResult(_takes);
    }

    /// <summary>What a text is set in.</summary>
    private sealed record Font(FontFamily Family, double Size, FontStyle Style, FontWeight Weight, FontStretch Stretch)
    {
        internal static Font Of(TextBlock text) => new(text.FontFamily, text.FontSize, text.FontStyle, text.FontWeight, text.FontStretch);

        /// <summary>Sets it on <paramref name="text"/> itself, as a host's markup does.</summary>
        internal void Give(TextBlock text) =>
            (text.FontFamily, text.FontSize, text.FontStyle, text.FontWeight, text.FontStretch) = (Family, Size, Style, Weight, Stretch);
    }

    /// <summary>What a style gives a link button, which its words and its presenter take from it.</summary>
    private sealed record Look(
        Font Font, Color? Colour, string Decorations, Thickness Padding, Thickness Border, Thickness Margin, Size Smallest, Color? Fill, Matrix Transform)
    {
        internal static Look Of(HyperlinkButton link) => new(
            new Font(link.FontFamily, link.FontSize, link.FontStyle, link.FontWeight, link.FontStretch),
            Palette.Drawn(link.Foreground),
            string.Join(", ", link.GetValue(TextBlock.TextDecorationsProperty)?.Select(decoration => decoration.Location) ?? []),
            link.Padding,
            link.BorderThickness,
            link.Margin,
            new Size(link.MinWidth, link.MinHeight),
            Palette.Drawn(link.Background),
            link.GetBaseValue(Visual.RenderTransformProperty).GetValueOrDefault()?.Value ?? Matrix.Identity);
    }
}
