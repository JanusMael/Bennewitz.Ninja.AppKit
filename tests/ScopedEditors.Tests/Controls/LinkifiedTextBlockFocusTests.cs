using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// The keyboard's focus on a description's link (<c>plans/00010</c>, decision 9, a link reached by the keyboard), under
/// Semi and under Fluent: a link that has it keeps it each time its text is arranged again, shown as it was shown, its
/// ring with it, and at the size a host's style gives a link that has the focus, and nothing above the text is told; Tab
/// to a link out of view brings it into view, and the next Tab goes on from there; and whoever scrolls away from it is
/// not pulled back.
/// </summary>
/// <remarks>
/// ⚠ At each arrange Avalonia 12.1.3's <see cref="TextBlock"/> takes the controls in its line out of the visual tree and
/// puts them back (<c>TextBlock.ArrangeOverride</c>), and an element that leaves the tree loses the focus. A text is
/// arranged whenever it moves in its parent, which is what each change here brings about (measured 2026-12-15).
/// </remarks>
public sealed class LinkifiedTextBlockFocusTests : IDisposable
{
    private const string First = "https://example.com/first";
    private const string Second = "https://example.com/second";

    private readonly ILogSink? _sink = Logger.Sink;
    private readonly List<string> _opened = [];

    public LinkifiedTextBlockFocusTests()
    {
        LinkifiedTextBlock.ResetForTests();
        LinkifiedTextBlock.OpenLink = (_, address) =>
        {
            _opened.Add(address.ToString());
            return Task.FromResult(true);
        };
    }

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public void Dispose()
    {
        LinkifiedTextBlock.ResetForTests();
        Logger.Sink = _sink;
    }

    /// <summary>
    /// A link Tab reached keeps the focus, and shows it, one ring drawn round it, when what sits above its text grows,
    /// when the window narrows, when the theme changes and when Enter has opened it; one the mouse pressed keeps it
    /// unshown; and the text takes no focus from a control that has it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_link_keeps_the_focus_as_it_was_shown_each_time_its_text_is_arranged_and_the_text_takes_none(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            application.RequestedThemeVariant = ThemeVariant.Light;
            Border above = new() { Height = 20 };
            LinkifiedTextBlock text = new() { SourceText = $"See {First} or {Second} in a line that is long enough to wrap in a narrow window" };
            Button after = new() { Content = "after" };
            Window window = new() { Width = 1200, Height = 500, Content = new StackPanel { Children = { above, text, after } } };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                HyperlinkButton link = DescriptionLinks.In(text)[1];
                DescriptionLinks.PressKey(window, PhysicalKey.Tab);
                DescriptionLinks.PressKey(window, PhysicalKey.Tab);
                AssertHasTheFocus("once Tab reached it", shown: true);

                above.Height = 60;
                AssertHasTheFocus("once what sits above its text grew", shown: true);
                window.Width = 500;
                AssertHasTheFocus("once the window narrowed", shown: true);
                application.RequestedThemeVariant = ThemeVariant.Dark;
                AssertHasTheFocus("once the theme changed", shown: true);
                DescriptionLinks.PressKey(window, PhysicalKey.Enter);
                Assert.Equal([Second], _opened);
                Assert.True(link.IsVisited);
                AssertHasTheFocus("once Enter opened it", shown: true);

                DescriptionLinks.PressKey(window, PhysicalKey.Tab);
                Assert.True(after.IsFocused, "Tab did not go on to the control after the text.");
                above.Height = 20;
                Dispatcher.UIThread.RunJobs();
                Assert.True(after.IsFocused, "The text took the focus from the control after it as it was arranged.");

                DescriptionLinks.Press(window, link, Pressing.Click);
                AssertHasTheFocus("once the mouse pressed it", shown: false);
                above.Height = 60;
                AssertHasTheFocus("once what sits above its text grew, pressed by the mouse", shown: false);

                void AssertHasTheFocus(string when, bool shown)
                {
                    Dispatcher.UIThread.RunJobs();
                    Assert.True(
                        link.IsFocused && ReferenceEquals(window.FocusManager?.GetFocusedElement(), link),
                        $"The link does not have the focus {when}: {window.FocusManager?.GetFocusedElement()?.ToString() ?? "nothing"} has it.");
                    Assert.True(
                        link.Classes.Contains(":focus-visible") == shown,
                        $"The link {(shown ? "does not show" : "shows")} that it has the focus {when}.");

                    // What a person sees of it: the theme's ring, in the layer above the window's content.
                    AdornerLayer layer = AdornerLayer.GetAdornerLayer(link) ?? throw new InvalidOperationException("The window has no layer for a ring.");
                    Visual[] ringed = [.. layer.Children.Select(AdornerLayer.GetAdornedElement).OfType<Visual>()];
                    Assert.True(
                        ringed.SequenceEqual(shown ? [link] : []),
                        $"The rings {when} are round [{string.Join<Visual>(", ", ringed)}], where {(shown ? "the link alone is" : "nothing is")} to have one.");
                }
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    /// <summary>
    /// A link that a host's style makes larger while it has the focus is laid out at that size as Tab reaches it and when
    /// what sits above its text grows, and at its line's once the focus has gone on; and Avalonia's layout settles.
    /// </summary>
    /// <remarks>
    /// Given the focus back only once its text had been arranged, the link was measured without it at each arrange and
    /// changed its size as the focus came back, which had the text arranged again. Avalonia gave up after ten rounds, said
    /// "Layout cycle detected", and left the link cut off at the size of its line.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_link_a_host_s_style_makes_larger_while_it_has_the_focus_is_laid_out_at_that_size_and_settles(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            CapturingSink sink = new();
            Logger.Sink = sink;
            Application application = Application.Current!;
            Palette.Use(application, theme);
            application.Styles.Add(new Style(selector => selector.OfType<HyperlinkButton>().Class("Link").Class(":focus"))
            {
                Setters = { new Setter(TemplatedControl.FontSizeProperty, 30.0) },
            });
            Border above = new() { Height = 20 };
            LinkifiedTextBlock text = new() { SourceText = $"See {First} and go on" };
            Button after = new() { Content = "after" };

            ShownContent.WhileShown([above, text, after], window =>
            {
                HyperlinkButton link = Assert.Single(DescriptionLinks.In(text));
                TextBlock words = DescriptionLinks.WordsOf(link);
                Size atRest = link.Bounds.Size;

                DescriptionLinks.PressKey(window, PhysicalKey.Tab);
                AssertLarger("once Tab reached it");
                above.Height = 60;
                Dispatcher.UIThread.RunJobs();
                AssertLarger("once what sits above its text grew");

                DescriptionLinks.PressKey(window, PhysicalKey.Tab);
                Assert.True(after.IsFocused, "Tab did not go on to the control after the text.");
                Assert.Equal(atRest, link.Bounds.Size);
                Assert.Empty(sink.Tagged("Layout cycle detected"));

                void AssertLarger(string when)
                {
                    Assert.True(link.IsFocused, $"The link does not have the focus {when}.");
                    Assert.Equal(30, words.FontSize);
                    Assert.True(
                        link.Bounds.Height >= words.TextLayout.Height && link.Bounds.Width >= words.TextLayout.Width && link.Bounds.Height > atRest.Height,
                        $"The link, {when}, is {link.Bounds.Size} around words of {words.TextLayout.Width} by {words.TextLayout.Height}; it was {atRest} at rest.");
                }
            });
        }, CancellationToken.None);

    /// <summary>
    /// What is above a text hears of a link's focus as a person takes it there and as they take it on, and of nothing as the
    /// text is arranged between the two, though the link itself loses the focus then and is given it back.
    /// </summary>
    /// <remarks>
    /// A scroll viewer that heard it come back would scroll to the link. Avalonia 12.2 makes that request only once the
    /// layout is done, so a text that stopped the request, as this one did, no longer knew it for its own (measured
    /// 2026-12-16 on 12.2.1: the wheel could not leave the link that had the focus).
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Nothing_above_a_text_hears_of_the_focus_its_link_is_given_back(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            Border above = new() { Height = 20 };
            LinkifiedTextBlock text = new() { SourceText = $"See {First} or {Second}" };

            ShownContent.WhileShown([above, text], window =>
            {
                HyperlinkButton[] links = DescriptionLinks.In(text);
                List<string> heard = [];
                List<string> itself = [];
                window.AddHandler(InputElement.GotFocusEvent, (_, e) => heard.Add($"came to {Array.IndexOf(links, e.Source)}"));
                window.AddHandler(InputElement.LostFocusEvent, (_, e) => heard.Add($"left {Array.IndexOf(links, e.Source)}"));
                links[0].GotFocus += (_, _) => itself.Add("came");
                links[0].LostFocus += (_, _) => itself.Add("left");

                DescriptionLinks.PressKey(window, PhysicalKey.Tab);
                above.Height = 60;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(["came", "left", "came"], itself);
                Assert.True(links[0].IsFocused, "The link was not given the focus back.");
                Assert.Equal(["came to 0"], heard);

                DescriptionLinks.PressKey(window, PhysicalKey.Tab);
                Assert.Equal(["came to 0", "left 0", "came to 1"], heard);
            });
        }, CancellationToken.None);

    /// <summary>
    /// Where a host's handler moves the focus on to another link of the text as the text gives it back, what is above hears
    /// that link's focus come, whether the handler acts as the focus is coming back or once it has.
    /// </summary>
    [Theory]
    [InlineData(HostTheme.Semi, true)]
    [InlineData(HostTheme.Semi, false)]
    [InlineData(HostTheme.Fluent, true)]
    [InlineData(HostTheme.Fluent, false)]
    public Task A_link_a_host_moves_the_focus_on_to_as_it_is_given_back_is_heard_above_the_text(HostTheme theme, bool asItComes) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            LinkifiedTextBlock text = new() { SourceText = $"See {First} or {Second}" };

            ShownContent.WhileShown([text], window =>
            {
                HyperlinkButton[] links = DescriptionLinks.In(text);
                List<int> heard = [];
                window.AddHandler(InputElement.GotFocusEvent, (_, e) => heard.Add(Array.IndexOf(links, e.Source)));
                links[1].Focus(NavigationMethod.Tab);
                Assert.Equal([1], heard);

                if (asItComes)
                {
                    window.AddHandler(InputElement.GettingFocusEvent, (_, e) =>
                    {
                        if (ReferenceEquals(e.NewFocusedElement, links[1]))
                        {
                            Assert.True(e.TrySetNewFocusedElement(links[0]), "The focus could not be sent to the other link.");
                        }
                    });
                }
                else
                {
                    links[1].GotFocus += (_, _) => links[0].Focus();
                }

                text.Margin = new Thickness(0, 3, 0, 0);
                Dispatcher.UIThread.RunJobs();
                Assert.True(links[0].IsFocused, "The other link does not have the focus the host gave it.");
                Assert.Equal([1, 0], heard);
            });
        }, CancellationToken.None);

    /// <summary>
    /// A control that a host's handler gives the focus as a link loses it to an arrange keeps it, and what is above hears it
    /// come: a link is given the focus back only while nothing else has it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_control_a_host_gives_the_focus_as_a_link_loses_it_keeps_it(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            Border above = new() { Height = 20 };
            LinkifiedTextBlock text = new() { SourceText = $"See {First} and go on" };
            Button after = new() { Content = "after" };

            ShownContent.WhileShown([above, text, after], window =>
            {
                HyperlinkButton link = Assert.Single(DescriptionLinks.In(text));
                DescriptionLinks.PressKey(window, PhysicalKey.Tab);
                Assert.True(link.IsFocused, "Tab did not reach the link.");
                List<object?> heard = [];
                window.AddHandler(InputElement.GotFocusEvent, (_, e) => heard.Add(e.Source));
                int lost = 0;
                link.LostFocus += (_, _) =>
                {
                    lost++;
                    after.Focus();
                };

                above.Height = 60;
                Dispatcher.UIThread.RunJobs();

                Assert.True(lost > 0, "The link never lost the focus, so this shows nothing.");
                Assert.True(
                    after.IsFocused && ReferenceEquals(window.FocusManager?.GetFocusedElement(), after),
                    $"The control the host gave the focus does not have it: {window.FocusManager?.GetFocusedElement()?.ToString() ?? "nothing"} has it.");
                Assert.Equal([after], heard);
            });
        }, CancellationToken.None);

    /// <summary>
    /// Where a host refuses a link the focus it is given back, the text stops nothing after that: a person who goes to that link
    /// again finds it brought into view.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_text_whose_link_was_refused_the_focus_still_brings_its_links_into_view(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            (LinkifiedTextBlock text, ScrollViewer viewer, Window window) = ShowAScrolledText();

            try
            {
                HyperlinkButton[] links = DescriptionLinks.In(text);
                DescriptionLinks.PressKey(window, PhysicalKey.Tab);
                Assert.True(links[0].IsFocused, "Tab did not reach the first link.");
                bool refuses = true;
                bool refused = false;
                window.AddHandler(InputElement.GettingFocusEvent, (_, e) =>
                {
                    if (refuses && ReferenceEquals(e.NewFocusedElement, links[0]))
                    {
                        refused = e.TryCancel();
                    }
                });

                text.Margin = new Thickness(0, 3, 0, 0);
                Dispatcher.UIThread.RunJobs();
                Assert.True(refused, "The link was not given the focus back, so nothing refused it.");
                Assert.False(links[0].IsFocused, "The link has the focus it was refused.");

                // The host refuses no more, and the person comes back to the link from the end of the text.
                refuses = false;
                viewer.ScrollToEnd();
                Dispatcher.UIThread.RunJobs();
                double end = viewer.Offset.Y;
                links[0].Focus(NavigationMethod.Tab);
                Dispatcher.UIThread.RunJobs();
                Assert.True(links[0].IsFocused, "The link does not have the focus the person gave it.");
                Assert.True(viewer.Offset.Y < end, $"The text is still at {viewer.Offset.Y}: the link was not brought into view.");
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    /// <summary>
    /// In a text a scroll viewer scrolls, Tab brings the next link into view and gives it the focus, which it keeps, so
    /// that the next Tab goes on to the link after it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Tab_brings_each_link_of_a_scrolled_text_into_view_with_the_focus_and_goes_on_from_there(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            (LinkifiedTextBlock text, ScrollViewer viewer, Window window) = ShowAScrolledText();

            try
            {
                foreach (HyperlinkButton link in DescriptionLinks.In(text))
                {
                    double before = viewer.Offset.Y;
                    DescriptionLinks.PressKey(window, PhysicalKey.Tab);

                    string words = DescriptionLinks.WordsOf(link).Text!;
                    Assert.True(link.IsFocused, $"{words} does not have the focus Tab gave it.");
                    Assert.True(viewer.Offset.Y > before, $"{words} was in view before Tab reached it, so nothing scrolled.");
                    double top = link.TranslatePoint(default, viewer)?.Y ?? double.NaN;
                    Assert.True(
                        top >= -1 && top + link.Bounds.Height <= viewer.Viewport.Height + 1,
                        $"{words} is {link.Bounds.Height} high at {top} of a view of {viewer.Viewport.Height}, so it is not whole in view.");
                }
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    /// <summary>Each step of the wheel away from the link that has the focus scrolls the text, and the link keeps the focus.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_wheel_scrolls_away_from_the_link_that_has_the_focus_and_is_not_pulled_back(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            (LinkifiedTextBlock text, ScrollViewer viewer, Window window) = ShowAScrolledText();

            try
            {
                HyperlinkButton link = DescriptionLinks.In(text)[^1];
                foreach (HyperlinkButton _ in DescriptionLinks.In(text))
                {
                    DescriptionLinks.PressKey(window, PhysicalKey.Tab);
                }

                Assert.True(link.IsFocused, "Tab did not reach the last link.");
                for (int step = 1; step <= 6; step++)
                {
                    double before = viewer.Offset.Y;
                    window.MouseWheel(new Point(100, 60), new Vector(0, 1), RawInputModifiers.None);
                    Dispatcher.UIThread.RunJobs();
                    Assert.True(viewer.Offset.Y < before, $"Step {step} of the wheel left the text at {viewer.Offset.Y}, where it was at {before}.");
                }

                double top = link.TranslatePoint(default, viewer)?.Y ?? double.NaN;
                Assert.True(top > viewer.Viewport.Height, $"The link is still in view, at {top} of {viewer.Viewport.Height}, so nothing could have pulled it back.");
                Assert.True(link.IsFocused, "The link lost the focus as the text was scrolled away from it.");
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    /// <summary>Shows a text with two links, each a few views below what is above it, in a scroll viewer that scrolls the text itself.</summary>
    private static (LinkifiedTextBlock Text, ScrollViewer Viewer, Window Window) ShowAScrolledText()
    {
        string words = string.Join(' ', Enumerable.Repeat("words that fill the view and go on", 60));
        LinkifiedTextBlock text = new() { SourceText = $"{words} {First} {words} {Second} and no further" };
        ScrollViewer viewer = new() { Content = text };
        Window window = new() { Width = 300, Height = 120, Content = viewer };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (text, viewer, window);
    }
}
