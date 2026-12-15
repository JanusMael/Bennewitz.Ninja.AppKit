using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// The keyboard's focus on a description's link (<c>plans/00010</c>, decision 9, a link reached by the keyboard), under
/// Semi and under Fluent: a link that has it keeps it each time its text is arranged again, shown as it was shown; Tab to
/// a link out of view brings it into view, and the next Tab goes on from there; and whoever scrolls away from it is not
/// pulled back.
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
    }

    /// <summary>
    /// A link Tab reached keeps the focus, and shows it, when what sits above its text grows, when the window narrows,
    /// when the theme changes and when Enter has opened it; one the mouse pressed keeps it unshown; and the text takes no
    /// focus from a control that has it.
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
                }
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
