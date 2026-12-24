using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// <c>JsonHighlightBlock</c>'s runs coloured by their classes (<c>plans/00010</c>, decision 4): each token's run takes its
/// key and follows a change of theme while shown, under Semi and under Fluent, and the punctuation and white space
/// between the tokens carry no class and take the text's colour; a host's style for each token's class wins; and a
/// style added while the text is shown leaves every run coloured, and a description's link and variable beside it. To
/// Avalonia's styling the block is a scroll viewer (decision 7), and it scrolls as one; and it has a name, a tooltip and an
/// id, its text a tooltip and an id of its own (decision 9).
/// </summary>
/// <remarks>
/// ⚠ <b>A style added while shown takes every element's styles away, and Avalonia applies them again only to a layoutable
/// element, at its next measure</b> (measured 2026-12-11, Avalonia 12.1.3). A <see cref="Run"/> is none, so the block
/// applies its runs' styles again at its own measure; without that a run keeps the text's colour until it is attached
/// again. A description's link and variable are buttons inside the text, which are layoutable.
/// </remarks>
public sealed class JsonHighlightBlockTests : IDisposable
{
    private const string Json = """{"name": "text", "count": 42, "on": true, "none": null}""";

    public JsonHighlightBlockTests()
    {
        WrapperStrings.ResetForTesting();
    }

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    /// <summary>The class each kind of token's run carries, and the key it takes.</summary>
    private static readonly (string Class, string Key)[] Tokens =
    [
        (EditorClasses.JsonKey, EditorColors.JsonKeyBrush),
        (EditorClasses.JsonString, EditorColors.JsonStringBrush),
        (EditorClasses.JsonNumber, EditorColors.JsonNumberBrush),
        (EditorClasses.JsonKeyword, EditorColors.JsonKeywordBrush),
    ];

    public void Dispose()
    {
        WrapperStrings.ResetForTesting();
    }

    // -----------------------------------------------------------------------
    // The colours of its runs
    // -----------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_token_s_run_takes_its_key_and_follows_a_change_of_theme_while_shown(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            ResourceDictionary palette = Palette.Dictionary();
            application.RequestedThemeVariant = ThemeVariant.Light;
            JsonHighlightBlock block = new() { Json = Json };
            Window window = new() { Width = 600, Height = 200, Content = block };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                Run[] runs = RunsOf(block);
                List<string> wrong = [];
                foreach (ThemeVariant variant in Palette.Changes)
                {
                    application.RequestedThemeVariant = variant;
                    Dispatcher.UIThread.RunJobs();
                    Assert.Equal(variant, window.ActualThemeVariant);
                    AssertColoured(runs, [], palette, variant, wrong);
                }

                Assert.True(wrong.Count == 0, $"Under {theme}:\n  " + string.Join("\n  ", wrong));
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    /// <summary>
    /// A host's style for each token's class, declared after the include as a host's <c>App.axaml</c> declares it, wins
    /// over the palette's in every theme; a run coloured on itself, as each was before <c>plans/00010</c>, would not.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_host_s_style_for_each_token_s_class_wins_over_the_palette_s(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            application.RequestedThemeVariant = ThemeVariant.Light;
            foreach ((string name, string key) in Tokens)
            {
                application.Styles.Add(new Style(selector => selector.Class(name))
                {
                    Setters = { new Setter(TextElement.ForegroundProperty, new SolidColorBrush(Palette.HostColour(key, ThemeVariant.Dark))) },
                });
            }

            JsonHighlightBlock block = new() { Json = Json };
            Window window = new() { Width = 600, Height = 200, Content = block };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                Run[] runs = RunsOf(block);
                List<string> wrong = [];
                foreach (ThemeVariant variant in Palette.Changes)
                {
                    application.RequestedThemeVariant = variant;
                    Dispatcher.UIThread.RunJobs();
                    Assert.Equal(variant, window.ActualThemeVariant);
                    foreach ((string name, string key) in Tokens)
                    {
                        Color wanted = Palette.HostColour(key, ThemeVariant.Dark);
                        foreach (Run run in runs.Where(run => run.Classes.Contains(name)))
                        {
                            if (Palette.Drawn(run.Foreground) != wanted)
                            {
                                wrong.Add($"The run of {name} \"{run.Text}\" in {variant} is drawn in "
                                          + $"{Palette.Describe(run.Foreground)}, where the host's style gives {wanted}");
                            }
                        }
                    }
                }

                Assert.True(wrong.Count == 0, $"Under {theme}:\n  " + string.Join("\n  ", wrong));
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_style_added_while_shown_leaves_every_run_coloured_and_a_description_s_link_and_variable(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            ResourceDictionary palette = Palette.Dictionary();
            application.RequestedThemeVariant = ThemeVariant.Light;
            JsonHighlightBlock block = new() { Json = Json };
            LinkifiedTextBlock description = new() { SourceText = "Read from EDITOR_HOME_DIR. See https://example.com/docs" };
            LinkifiedTextBlock.SetEnvVarLinks(description, new FakeEnvVarLinks());
            Window window = new() { Width = 600, Height = 300, Content = new StackPanel { Children = { block, description } } };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                Run[] runs = RunsOf(block);
                HyperlinkButton[] links = DescriptionLinks.In(description);
                Assert.Equal(2, links.Length);
                List<string> wrong = [];
                AssertColoured(runs, links, palette, ThemeVariant.Light, wrong);
                Assert.True(wrong.Count == 0, "Before any style is added:\n  " + string.Join("\n  ", wrong));

                application.Styles.Add(new Style(selector => selector.OfType<Border>().Class("NothingHere"))
                {
                    Setters = { new Setter(Border.TagProperty, "unrelated") },
                });
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                AssertColoured(runs, links, palette, ThemeVariant.Light, wrong);

                application.RequestedThemeVariant = ThemeVariant.Dark;
                Dispatcher.UIThread.RunJobs();
                AssertColoured(runs, links, palette, ThemeVariant.Dark, wrong);

                Assert.True(wrong.Count == 0, $"Under {theme}, after a style was added while shown:\n  " + string.Join("\n  ", wrong));
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // A scroll viewer to Avalonia's styling
    // -----------------------------------------------------------------------

    /// <summary>
    /// Its style key is a scroll viewer's, and of a scroll viewer's properties it gives itself its padding and its
    /// horizontal bar alone, no template, no theme and no fill: it shows its text through the template one beside it takes.
    /// A host's style for a scroll viewer reaches it; one for its class reaches it alone,
    /// and a class the host gives it stands beside its own; and one naming its type, <c>:is()</c> included, selects
    /// nothing, since a selector reads the style key. Its text is a host's to style in the same way, by its own class.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task It_takes_the_theme_and_the_styles_for_a_scroll_viewer_is_selected_alone_by_its_class_and_never_by_its_type(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            Thickness margin = new(7);
            Thickness padding = new(5);
            application.Styles.Add(new Style(selector => selector.OfType<ScrollViewer>())
            {
                Setters = { new Setter(Layoutable.MinHeightProperty, 31.0) },
            });
            application.Styles.Add(new Style(selector => selector.OfType<ScrollViewer>().Class("JsonHighlight"))
            {
                Setters = { new Setter(Layoutable.MarginProperty, margin) },
            });
            application.Styles.Add(new Style(selector => selector.OfType<JsonHighlightBlock>())
            {
                Setters = { new Setter(Control.TagProperty, "selected by its type") },
            });
            application.Styles.Add(new Style(selector => selector.Is<JsonHighlightBlock>())
            {
                Setters = { new Setter(Layoutable.MinWidthProperty, 57.0) },
            });
            application.Styles.Add(new Style(selector => selector.OfType<SelectableTextBlock>())
            {
                Setters = { new Setter(TextBlock.LetterSpacingProperty, 2.0) },
            });
            application.Styles.Add(new Style(selector => selector.OfType<SelectableTextBlock>().Class("JsonHighlightText"))
            {
                Setters = { new Setter(TextBlock.PaddingProperty, padding) },
            });
            JsonHighlightBlock block = new() { Classes = { "Host" }, Json = Json };
            SelectableTextBlock beside = new() { Text = "beside it" };
            ScrollViewer plain = new() { Content = beside };
            Assert.Equal(typeof(ScrollViewer), block.StyleKey);
            Assert.Equal(
                ["AutomationId", "Content", "HorizontalScrollBarVisibility", "Json", "Name", "Padding", "Tip"],
                PropertiesOtherThanAScrollViewerS());

            ShownContent.WhileShown([block, plain], _ =>
            {
                Assert.Equal(["JsonHighlight", "Host"], block.Classes.Where(name => !name.StartsWith(':')));
                Assert.NotNull(plain.Template);
                Assert.Same(plain.Template, block.Template);
                Assert.Equal((31, 31), (block.MinHeight, plain.MinHeight));
                Assert.Equal(margin, block.Margin);
                Assert.NotEqual(margin, plain.Margin);
                Assert.Null(block.Tag);
                Assert.Equal(0, block.MinWidth);

                SelectableTextBlock text = TextOf(block);
                Assert.Equal(["JsonHighlightText"], text.Classes.Where(name => !name.StartsWith(':')));
                Assert.Equal((2, 2), (text.LetterSpacing, beside.LetterSpacing));
                Assert.Equal(padding, text.Padding);
                Assert.NotEqual(padding, beside.Padding);
            });
        }, CancellationToken.None);

    /// <summary>
    /// Its text stands 12 in from its edges, and each bar shows once the text is larger than the view. Both are default
    /// values of its own, as <c>TipCell</c>'s fill is, so a host's plain style for a scroll viewer replaces them.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Its_padding_and_its_bars_are_default_values_which_a_host_s_style_for_a_scroll_viewer_replaces(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            JsonHighlightBlock block = new() { Json = Json, Width = 600, Height = 100 };

            ShownContent.WhileShown([block], window =>
            {
                Assert.Equal(new Point(12, 12), TextOf(block).TranslatePoint(default, block));
                Assert.Equal(
                    (ScrollBarVisibility.Auto, ScrollBarVisibility.Auto),
                    (block.HorizontalScrollBarVisibility, block.VerticalScrollBarVisibility));

                application.Styles.Add(new Style(selector => selector.OfType<ScrollViewer>())
                {
                    Setters =
                    {
                        new Setter(Decorator.PaddingProperty, new Thickness(3, 4, 5, 6)),
                        new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden),
                        new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Visible),
                    },
                });
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                Assert.Equal(new Point(3, 4), TextOf(block).TranslatePoint(default, block));
                Assert.Equal(
                    (ScrollBarVisibility.Hidden, ScrollBarVisibility.Visible),
                    (block.HorizontalScrollBarVisibility, block.VerticalScrollBarVisibility));
            });
        }, CancellationToken.None);

    /// <summary>
    /// A text that fits shows no bar. One larger than the view shows both, its lines unwrapped, and scrolls: by the wheel,
    /// by Page Down with the keyboard's focus in the text, and by the scroll pattern UI Automation finds on the block.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task It_scrolls_a_text_larger_than_itself_by_the_wheel_by_the_keyboard_and_by_UI_Automation(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            JsonHighlightBlock block = new() { Json = Json, Width = 800, Height = 120 };

            ShownContent.WhileShown([block], window =>
            {
                Assert.Empty(BarsShown());

                block.Json = string.Join('\n', Enumerable.Repeat(string.Concat(Enumerable.Repeat(Json, 5)), 60));
                Dispatcher.UIThread.RunJobs();
                Assert.Equal([Orientation.Horizontal, Orientation.Vertical], BarsShown().Order());
                Assert.True(
                    block.Extent.Width > 2 * block.Viewport.Width && block.Extent.Height > 4 * block.Viewport.Height,
                    $"A text of sixty long lines is {block.Extent} in a view of {block.Viewport}: its lines wrapped, or it is not all there to scroll to.");
                Assert.Equal(default, block.Offset);

                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                Point over = DescriptionLinks.CentreOf(window, block);
                window.MouseMove(over, RawInputModifiers.None);
                window.MouseWheel(over, new Vector(0, -1), RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
                double wheeled = block.Offset.Y;
                Assert.True(wheeled > 0, "The wheel scrolled nothing.");

                Assert.True(TextOf(block).Focus(NavigationMethod.Tab), "The text took no focus, so no key would reach it.");
                Dispatcher.UIThread.RunJobs();
                double before = block.Offset.Y;
                DescriptionLinks.PressKey(window, PhysicalKey.PageDown);
                Assert.Equal(before + block.Viewport.Height, block.Offset.Y);

                IScrollProvider scroll = Assert.IsAssignableFrom<IScrollProvider>(ControlAutomationPeer.CreatePeerForElement(block));
                Assert.True(scroll.HorizontallyScrollable && scroll.VerticallyScrollable);
                scroll.SetScrollPercent(100, 100);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(
                    new Vector(block.Extent.Width - block.Viewport.Width, block.Extent.Height - block.Viewport.Height), block.Offset);
            });

            IEnumerable<Orientation> BarsShown() =>
                block.GetVisualDescendants().OfType<ScrollBar>().Where(bar => bar.IsVisible).Select(bar => bar.Orientation);
        }, CancellationToken.None);

    /// <summary>The wheel over a block whose text fits scrolls the page the block is on, as over any text.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_wheel_over_a_block_whose_text_fits_scrolls_the_page_around_it(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        JsonHighlightBlock block = new() { Json = Json, Height = 100 };
        ScrollViewer page = new() { Height = 300, Content = new StackPanel { Children = { block, new Border { Height = 900 } } } };

        ShownContent.WhileShown([page], window =>
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Point over = DescriptionLinks.CentreOf(window, block);
            window.MouseMove(over, RawInputModifiers.None);
            window.MouseWheel(over, new Vector(0, -1), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(default, block.Offset);
            Assert.True(page.Offset.Y > 0, "The wheel scrolled nothing.");
        });
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Its text
    // -----------------------------------------------------------------------

    /// <summary>
    /// Its text stands at the top, 12 high in a font of even width, its lines as they are written, and is the block's one
    /// stop of the Tab key, from what is before the block to what is after it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Its_text_is_drawn_in_its_own_font_and_size_and_is_its_one_stop_of_the_Tab_key(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        JsonHighlightBlock block = new() { Json = Json, Height = 200 };
        Button before = new() { Content = "before" };
        Button after = new() { Content = "after" };

        ShownContent.WhileShown([before, block, after], window =>
        {
            SelectableTextBlock text = TextOf(block);
            Assert.Equal(["Cascadia Mono", "Consolas", "Courier New", "monospace"], text.FontFamily.FamilyNames);
            Assert.Equal((12, TextWrapping.NoWrap, VerticalAlignment.Top), (text.FontSize, text.TextWrapping, text.VerticalAlignment));

            Assert.True(before.Focus(NavigationMethod.Tab));
            List<IInputElement?> stops = [];
            for (int press = 0; press < 2; press++)
            {
                DescriptionLinks.PressKey(window, PhysicalKey.Tab);
                stops.Add(window.FocusManager?.GetFocusedElement());
            }

            Assert.Equal([text, after], stops);
        });
    }, CancellationToken.None);

    /// <summary>A text given later takes the place of the one before, whole, and none empties the block.</summary>
    [Fact]
    public Task Another_text_takes_the_place_of_the_one_before() => Session.Dispatch(() =>
    {
        JsonHighlightBlock block = new() { Json = Json };

        ShownContent.WhileShown([block], _ =>
        {
            Assert.Equal(Json, WordsOf(block));
            block.Json = "[1, 2]";
            Assert.Equal("[1, 2]", WordsOf(block));
            block.Json = null;
            Assert.Equal("", WordsOf(block));
        });
    }, CancellationToken.None);

    /// <summary>
    /// A text cut off anywhere, as one a host shortens is, is shown whole as far as it goes: inside a string, at its end, and
    /// between the backslash of an escape and what it escapes.
    /// </summary>
    [Fact]
    public Task A_text_cut_off_anywhere_is_shown_as_far_as_it_goes() => Session.Dispatch(() =>
    {
        const string Whole = @"{ ""a\""b"": ""C:\\dir\u00e9\n"", ""on"": true, ""n"": -1.5e3 }";
        JsonHighlightBlock block = new();

        ShownContent.WhileShown([block], _ =>
        {
            foreach (string cut in Enumerable.Range(1, Whole.Length).Select(length => Whole[..length]))
            {
                block.Json = cut;
                Assert.Equal(cut, WordsOf(block));
            }

            block.Json = @"[""C:\";
            Assert.Equal(["[", @"""C:\"], TextOf(block).Inlines!.OfType<Run>().Select(run => run.Text));
            Assert.Contains(EditorClasses.JsonString, TextOf(block).Inlines!.OfType<Run>().Last().Classes);
        });
    }, CancellationToken.None);

    /// <summary>The whole of what <paramref name="block"/> shows.</summary>
    private static string WordsOf(JsonHighlightBlock block) => string.Concat(TextOf(block).Inlines!.OfType<Run>().Select(run => run.Text));

    // -----------------------------------------------------------------------
    // Its name, its tooltip and its ids
    // -----------------------------------------------------------------------

    /// <summary>
    /// A screen reader stops at the text alone, and reads what can be done with it; whoever walks the controls finds the
    /// block around it, by its name. Each has an id, the text's its block's and then its role.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task It_is_named_and_it_and_its_text_each_have_a_tooltip_and_an_id(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        JsonHighlightBlock block = new() { Json = Json };

        ShownContent.WhileShown([block], _ =>
        {
            string text = $"Text '{Json}' (Formatted JSON, which you can select and copy)";
            Assert.Equal([text], ShownContent.Read(block));
            Assert.Equal(["ScrollViewer 'JSON' (Formatted JSON, which you can select and copy)", text], ShownContent.InTheControlView(block));
            Assert.Equal(
                ["Formatted JSON, which you can select and copy", "Formatted JSON, which you can select and copy"],
                new Control[] { block, TextOf(block) }.Select(ToolTip.GetTip));
            Assert.Equal(("JsonHighlight", "JsonHighlight#text"), IdsOf(block));
        });
    }, CancellationToken.None);

    /// <summary>
    /// What a host sets on the block wins, whether it is set before the block is shown or after: its name, its tooltip,
    /// which shows over the text as well, and its id, from which the text's follows. A tooltip it takes away shows over
    /// neither.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task A_name_a_tooltip_and_an_id_a_host_sets_on_it_win_and_reach_its_text(bool before) => Session.Dispatch(() =>
    {
        JsonHighlightBlock block = new() { Json = Json };
        if (before)
        {
            SetItsOwn();
        }

        ShownContent.WhileShown([block], _ =>
        {
            if (!before)
            {
                SetItsOwn();
            }

            Assert.Equal(
                ["ScrollViewer 'Settings file' (As it is saved)", $"Text '{Json}' (As it is saved)"],
                ShownContent.InTheControlView(block));
            Assert.Equal("As it is saved", ToolTip.GetTip(TextOf(block)));
            Assert.Equal(("raw", "raw#text"), IdsOf(block));

            ToolTip.SetTip(block, null);
            Assert.Null(ToolTip.GetTip(TextOf(block)));
        });

        void SetItsOwn()
        {
            AutomationProperties.SetName(block, "Settings file");
            ToolTip.SetTip(block, "As it is saved");
            AutomationProperties.SetAutomationId(block, "raw");
        }
    }, CancellationToken.None);

    /// <summary>
    /// A host's style gives the block its name, its tooltip and its id, whether it selects the block by its class or every
    /// scroll viewer, and gives its text a tooltip and an id in the same way. What a host sets on a block wins over both.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task A_host_s_style_gives_it_its_name_its_tooltip_and_its_id(bool byClass) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        application.Styles.Add(new Style(selector => byClass ? selector.OfType<ScrollViewer>().Class("JsonHighlight") : selector.OfType<ScrollViewer>())
        {
            Setters =
            {
                new Setter(AutomationProperties.NameProperty, "Settings file"),
                new Setter(ToolTip.TipProperty, "As it is saved"),
                new Setter(AutomationProperties.AutomationIdProperty, "raw"),
            },
        });
        JsonHighlightBlock styled = new() { Json = Json };
        JsonHighlightBlock set = new() { Json = Json };
        AutomationProperties.SetName(set, "Backup");
        ToolTip.SetTip(set, "As it was saved");
        AutomationProperties.SetAutomationId(set, "backup");

        ShownContent.WhileShown([styled, set], _ =>
        {
            Assert.Equal(
                ["ScrollViewer 'Settings file' (As it is saved)", $"Text '{Json}' (As it is saved)"],
                ShownContent.InTheControlView(styled));
            Assert.Equal(("raw", "raw#text"), IdsOf(styled));
            Assert.Equal(
                ["ScrollViewer 'Backup' (As it was saved)", $"Text '{Json}' (As it was saved)"],
                ShownContent.InTheControlView(set));
            Assert.Equal(("backup", "backup#text"), IdsOf(set));

            application.Styles.Add(new Style(selector => selector.OfType<SelectableTextBlock>().Class("JsonHighlightText"))
            {
                Setters = { new Setter(ToolTip.TipProperty, "Any text"), new Setter(AutomationProperties.AutomationIdProperty, "text") },
            });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(("raw", "text"), IdsOf(styled));
            Assert.Equal(["As it is saved", "Any text"], new Control[] { styled, TextOf(styled) }.Select(ToolTip.GetTip));
        });
    }, CancellationToken.None);

    /// <summary>
    /// An element that labels the block names it, as it would any control, until it labels it no more. The block's
    /// <c>x:Name</c>, which Avalonia takes for the id of a control that has none, is no id of one that has.
    /// </summary>
    [Fact]
    public Task An_element_that_labels_it_names_it_and_its_x_Name_is_not_its_id() => Session.Dispatch(() =>
    {
        TextBlock label = new() { Text = "Settings file" };
        JsonHighlightBlock block = new() { Name = "Preview", Json = Json };
        AutomationProperties.SetLabeledBy(block, label);

        ShownContent.WhileShown([label, block], _ =>
        {
            Assert.Equal("Settings file", ShownContent.PeerName(block));
            Assert.Equal("JsonHighlight", ControlAutomationPeer.CreatePeerForElement(block).GetAutomationId());

            block.ClearValue(AutomationProperties.LabeledByProperty);
            Assert.Equal("JSON", ShownContent.PeerName(block));
        });
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Its tooltip, pointed at
    // -----------------------------------------------------------------------

    /// <summary>
    /// The pointer finds the text between its words and its lines too, so its tooltip opens once and stays as the pointer
    /// moves over the text, and does not open while a person drags over the text to select it.
    /// </summary>
    /// <remarks>
    /// ⚠ The headless platform's pointer finds a fill and no letter, so here the text's fill is all it finds of the text;
    /// where letters are drawn, the fill is what closes the gaps between them.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Its_tooltip_opens_once_as_the_pointer_moves_over_its_text_and_never_while_it_selects(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        OpenTooltips.WithoutDelay(application);
        JsonHighlightBlock block = new() { Json = "{\n  \"name\":   \"text\",\n\n  \"on\": true\n}", Width = 400, Height = 200 };

        ShownContent.WhileShown([block], window =>
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            SelectableTextBlock text = TextOf(block);
            int opened = 0;
            ToolTip.AddToolTipOpeningHandler(text, (_, _) => opened++);
            Point[] across = [.. PointsAcross(text, window)];
            Assert.True(across.Length > 100, $"The text is {text.Bounds}, with {across.Length} places to point at.");

            foreach (Point at in across)
            {
                Assert.Equal(["SelectableTextBlock: Formatted JSON, which you can select and copy"], OpenTooltips.At(window, at));
            }

            Assert.Equal(1, opened);

            window.MouseDown(across[0], MouseButton.Left, RawInputModifiers.None);
            foreach (Point at in across)
            {
                window.MouseMove(at, RawInputModifiers.LeftMouseButton);
                Dispatcher.UIThread.RunJobs();
            }

            window.MouseUp(across[^1], MouseButton.Left, RawInputModifiers.None);
            Assert.NotEqual("", text.SelectedText);
            Assert.Equal((1, false), (opened, ToolTip.GetIsOpen(text)));
        });
    }, CancellationToken.None);

    /// <summary>
    /// Over the text as beside it, the block's tooltip waits as long as a host has it wait, and what the host does as it
    /// opens holds: a tooltip the host keeps shut stays shut, and words it gives then are those shown. The host hears each
    /// opening of the block's tooltip once, and its closing.
    /// </summary>
    [Fact]
    public Task Its_tooltip_waits_opens_and_closes_over_its_text_as_the_host_has_the_block_s() => Session.Dispatch(() =>
    {
        JsonHighlightBlock block = new() { Json = Json, Width = 400, Height = 200 };
        SelectableTextBlock text = TextOf(block);
        ToolTip.SetShowDelay(block, 1200);
        ToolTip.SetBetweenShowDelay(block, -1);
        Assert.Equal((1200, -1), (ToolTip.GetShowDelay(text), ToolTip.GetBetweenShowDelay(text)));

        ToolTip.SetShowDelay(block, 0);
        bool shut = true;
        List<string> heard = [];
        ToolTip.AddToolTipOpeningHandler(block, (_, e) =>
        {
            heard.Add("opens");
            e.Cancel = shut;
            ToolTip.SetTip(block, "Saved just now");
        });
        ToolTip.AddToolTipClosingHandler(block, (_, _) => heard.Add("closes"));

        ShownContent.WhileShown([block], window =>
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Point over = DescriptionLinks.CentreOf(window, text);
            Assert.Empty(OpenTooltips.At(window, over));

            shut = false;
            Assert.Empty(OpenTooltips.At(window, new Point(899, 899)));
            Assert.Equal(["SelectableTextBlock: Saved just now"], OpenTooltips.At(window, over));
            Assert.Empty(OpenTooltips.At(window, new Point(899, 899)));
            Assert.Equal(["opens", "opens", "closes"], heard);
        });
    }, CancellationToken.None);

    public static TheoryData<string> KindsOfControl => ["a text", "a border around one"];

    /// <summary>
    /// A tooltip that is a control can be in one popup alone, so the text takes none of those, whatever control it is:
    /// pointed at, it shows the block's, which opens each time, over the text as beside it.
    /// </summary>
    [Theory]
    [MemberData(nameof(KindsOfControl))]
    public Task A_tooltip_of_a_host_s_that_is_a_control_is_the_block_s_alone_and_opens_each_time(string kind) => Session.Dispatch(() =>
    {
        OpenTooltips.WithoutDelay(Application.Current!);
        TextBlock words = new() { Text = "As it is saved" };
        Control tip = kind == "a text" ? words : new Border { Child = words };
        JsonHighlightBlock block = new() { Json = Json, Width = 400, Height = 200 };
        ToolTip.SetTip(block, tip);

        ShownContent.WhileShown([block], window =>
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Assert.Null(ToolTip.GetTip(TextOf(block)));
            Point overTheText = DescriptionLinks.CentreOf(window, TextOf(block));
            Point besideIt = DescriptionLinks.CentreOf(window, block);
            foreach (Point at in (Point[])[overTheText, besideIt, overTheText])
            {
                Assert.Equal([$"JsonHighlightBlock: {tip}"], OpenTooltips.At(window, at));
                Assert.True(tip.IsAttachedToVisualTree(), "The tooltip's popup does not show the host's control.");
                Assert.Empty(OpenTooltips.At(window, new Point(899, 899)));
            }
        });
    }, CancellationToken.None);

    /// <summary>Its name and its tooltip are the host's words, read as it is built.</summary>
    [Fact]
    public Task Its_name_and_its_tooltip_are_the_host_s_words() => Session.Dispatch(() =>
    {
        WrapperStrings.Resolver = key => key switch
        {
            nameof(WrapperStrings.NameJson) => "JSON-Text",
            nameof(WrapperStrings.TipJson) => "Formatiertes JSON zum Markieren und Kopieren",
            var _ => key,
        };
        JsonHighlightBlock block = new() { Json = Json };

        Assert.Equal("JSON-Text", ShownContent.PeerName(block));
        Assert.Equal(
            ["Formatiertes JSON zum Markieren und Kopieren", "Formatiertes JSON zum Markieren und Kopieren"],
            new Control[] { block, TextOf(block) }.Select(ToolTip.GetTip));
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private static SelectableTextBlock TextOf(JsonHighlightBlock block) => Assert.IsType<SelectableTextBlock>(block.Content);

    /// <summary>
    /// The properties that have another value on a new block than on a new scroll viewer, by name, before any style or
    /// theme reaches either: those the block gives itself, as a value or as a default.
    /// </summary>
    private static string[] PropertiesOtherThanAScrollViewerS()
    {
        JsonHighlightBlock block = new() { Json = Json };
        ScrollViewer plain = new();
        AvaloniaPropertyRegistry registry = AvaloniaPropertyRegistry.Instance;
        AvaloniaProperty[] all = [.. registry.GetRegistered(block), .. registry.GetRegisteredAttached(block.GetType())];
        Assert.Contains(TemplatedControl.TemplateProperty, all);
        Assert.Contains(StyledElement.ThemeProperty, all);
        Assert.Contains(TemplatedControl.BackgroundProperty, all);
        return
        [
            .. all.Where(property => !property.IsDirect && !Equals(block.GetValue(property), plain.GetValue(property)))
                  .Select(property => property.Name)
                  .Distinct()
                  .Order(StringComparer.Ordinal),
        ];
    }

    /// <summary>Places all over <paramref name="control"/>, as points of <paramref name="window"/>.</summary>
    private static IEnumerable<Point> PointsAcross(Control control, Window window)
    {
        Point origin = control.TranslatePoint(default, window) ?? throw new InvalidOperationException("The control is not in the window.");
        for (double y = 1; y < control.Bounds.Height; y += 5)
        {
            for (double x = 1; x < control.Bounds.Width; x += 10)
            {
                yield return origin + new Point(x, y);
            }
        }
    }

    private static (string? Block, string? Text) IdsOf(JsonHighlightBlock block) =>
        (AutomationProperties.GetAutomationId(block), AutomationProperties.GetAutomationId(TextOf(block)));

    /// <summary>
    /// The runs of <paramref name="block"/>'s text, each kind of token among them, asserting that each run between the
    /// tokens, of punctuation or white space, carries no class and takes the text's colour.
    /// </summary>
    private static Run[] RunsOf(JsonHighlightBlock block)
    {
        SelectableTextBlock text = TextOf(block);
        Run[] runs = [.. text.Inlines!.OfType<Run>()];
        Assert.All(Tokens, token => Assert.Contains(runs, run => run.Classes.Contains(token.Class)));

        Run[] between = [.. runs.Where(run => run.Text!.All(c => char.IsWhiteSpace(c) || "{}[]:,".Contains(c)))];
        Assert.NotEmpty(between);
        Assert.All(between, run => Assert.True(
            run.Classes.Count == 0 && ReferenceEquals(run.Foreground, text.Foreground),
            $"The run \"{run.Text}\" between the tokens carries [{string.Join(", ", run.Classes)}] and is drawn in "
            + $"{run.Foreground?.ToString() ?? "nothing"}, where it carries no class and takes the text's colour, "
            + $"{text.Foreground?.ToString() ?? "nothing"}"));
        return runs;
    }

    /// <summary>
    /// Adds to <paramref name="wrong"/> each run of a token, and the words of each of <paramref name="links"/>, not drawn in
    /// its key's colour for <paramref name="variant"/>.
    /// </summary>
    private static void AssertColoured(
        Run[] runs, HyperlinkButton[] links, ResourceDictionary palette, ThemeVariant variant, List<string> wrong)
    {
        foreach ((string name, string key) in Tokens)
        {
            Color wanted = Palette.ColourIn(palette, variant, key);
            foreach (Run run in runs.Where(run => run.Classes.Contains(name)))
            {
                Check($"The run of {name} \"{run.Text}\"", run.Foreground, wanted, key);
            }
        }

        foreach (HyperlinkButton link in links)
        {
            string key = link.Classes.Contains(EditorClasses.Link) ? EditorColors.LinkBrush : EditorColors.EnvVarBrush;
            TextBlock words = DescriptionLinks.WordsOf(link);
            Check($"The description's \"{words.Text}\"", words.Foreground, Palette.ColourIn(palette, variant, key), key);
        }

        void Check(string what, IBrush? foreground, Color wanted, string key)
        {
            if (Palette.Drawn(foreground) != wanted)
            {
                wrong.Add($"{what} in {variant} is drawn in {Palette.Describe(foreground)}, where {key} is {wanted}");
            }
        }
    }
}
