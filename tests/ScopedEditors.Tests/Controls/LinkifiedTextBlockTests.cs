using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// A visited link (<c>plans/00010</c>, decision 4): a link whose address was opened in this session carries
/// <c>Visited</c> beside <c>Link</c>, whether the address was opened before the text was built or the link is pressed
/// while shown, and takes <c>LE.VisitedBrush</c> through each change of theme, under Semi and under Fluent; a link not
/// opened keeps <c>LE.LinkBrush</c>.
/// </summary>
/// <remarks>
/// The set of opened addresses is the process's, so each address here is this test's own, and the test takes out what
/// it put in. The headless platform has no launcher, so a press opens nothing. A link's text paints no fill, which the
/// headless mouse needs to find it, so the press is raised on the link itself.
/// </remarks>
public sealed class LinkifiedTextBlockTests
{
    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_link_opened_before_it_is_built_or_pressed_while_shown_takes_VisitedBrush_through_each_change(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            ResourceDictionary palette = Palette.Dictionary();
            application.RequestedThemeVariant = ThemeVariant.Light;
            string token = Guid.NewGuid().ToString("N");
            Uri opened = new($"https://example.com/opened/{token}");
            Uri pressed = new($"https://example.com/pressed/{token}");
            Uri other = new($"https://example.com/other/{token}");
            Assert.True(LinkifiedTextBlock.VisitedUris.Add(opened));

            LinkifiedTextBlock text = new() { SourceText = $"See {opened} or {pressed} or {other}" };
            Window window = new() { Width = 1200, Height = 200, Content = text };

            try
            {
                window.Show();
                Dispatcher.UIThread.RunJobs();
                TextBlock openedLink = LinkTo(text, opened);
                TextBlock pressedLink = LinkTo(text, pressed);
                TextBlock otherLink = LinkTo(text, other);
                Assert.Contains(EditorClasses.Visited, openedLink.Classes);
                Assert.DoesNotContain(EditorClasses.Visited, pressedLink.Classes);

                PressWithTheLeftButton(pressedLink, window);
                Dispatcher.UIThread.RunJobs();

                Assert.Contains(EditorClasses.Visited, pressedLink.Classes);
                Assert.DoesNotContain(EditorClasses.Visited, otherLink.Classes);
                List<string> wrong = [];
                foreach (ThemeVariant variant in Palette.Changes)
                {
                    application.RequestedThemeVariant = variant;
                    Dispatcher.UIThread.RunJobs();
                    Assert.Equal(variant, window.ActualThemeVariant);

                    Check(openedLink, "opened before the text was built", EditorColors.VisitedBrush);
                    Check(pressedLink, "pressed while shown", EditorColors.VisitedBrush);
                    Check(otherLink, "never opened", EditorColors.LinkBrush);

                    void Check(TextBlock link, string what, string key)
                    {
                        Color wanted = Palette.ColourIn(palette, variant, key);
                        if (link.Foreground is not ISolidColorBrush solid || solid.Color != wanted)
                        {
                            wrong.Add($"The link {what} in {variant} is drawn in "
                                      + $"{link.Foreground?.ToString() ?? "nothing"}, where {key} is {wanted}");
                        }
                    }
                }

                Assert.True(wrong.Count == 0, $"Under {theme}:\n  " + string.Join("\n  ", wrong));
            }
            finally
            {
                window.Close();
                LinkifiedTextBlock.VisitedUris.Remove(opened);
                LinkifiedTextBlock.VisitedUris.Remove(pressed);
            }
        }, CancellationToken.None);

    /// <summary>The text block of <paramref name="text"/>'s link to <paramref name="address"/>, which carries <c>Link</c>.</summary>
    private static TextBlock LinkTo(LinkifiedTextBlock text, Uri address)
    {
        TextBlock link = Assert.Single(
            text.Inlines!.OfType<InlineUIContainer>().Select(container => container.Child).OfType<TextBlock>(),
            block => block.Text == address.ToString());
        Assert.Contains(EditorClasses.Link, link.Classes);
        return link;
    }

    /// <summary>Raises on <paramref name="link"/> the press of a mouse's left button, as the platform would.</summary>
    private static void PressWithTheLeftButton(TextBlock link, Window window)
    {
        Avalonia.Input.Pointer mouse = new(Avalonia.Input.Pointer.GetNextFreeId(), PointerType.Mouse, isPrimary: true);
        PointerPointProperties left = new(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
        Point at = link.TranslatePoint(new Point(2, 2), window) ?? throw new InvalidOperationException("The link is not in the window.");
        link.RaiseEvent(new PointerPressedEventArgs(link, mouse, window, at, 0, left, KeyModifiers.None));
    }
}
