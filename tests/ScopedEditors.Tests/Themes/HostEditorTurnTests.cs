using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Themes;

/// <summary>What shows one of two things in turn and keeps the other, in an editor of a host's own.</summary>
public enum InTurn
{
    /// <summary>A tab control, each tab's content a control.</summary>
    Tabs,

    /// <summary>A page of tabs.</summary>
    TabbedPage,

    /// <summary>A page that turns its pages as a carousel does.</summary>
    CarouselPage,

    /// <summary>A page that keeps the pages a person came by.</summary>
    NavigationPage,

    /// <summary>A list, scrolled from one item to the other, each item a control.</summary>
    List,

    /// <summary>A carousel, each item a control.</summary>
    Carousel,

    /// <summary>A control of the host's own that takes out of view what it does not show.</summary>
    ControlOfTheHosts,
}

/// <summary>
/// In an editor of a host's own that shows one thing and then another and keeps both, each part has the id its place and its
/// row's property give it now, and the words of now, whichever of the two is shown and however often (<c>plans/00010</c>,
/// decision 9).
/// </summary>
/// <remarks>
/// What is not shown stays in the row, the logical child of what shows it, so nothing joins the row as it is shown again and
/// nothing leaves as it goes out of view: until 2026-12-16 two boxes shown together had one id, and what came back had the ids of
/// the property the row showed before.
/// </remarks>
public sealed class HostEditorTurnTests : IDisposable
{
    private const string Path = HostEditors.Path;
    private const string OtherPath = "settings.other";

    public HostEditorTurnTests()
    {
        WrapperStrings.ResetForTesting();
    }

    public static MatrixTheoryData<HostTheme, InTurn> Each => new([HostTheme.Semi, HostTheme.Fluent], Enum.GetValues<InTurn>());

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public void Dispose()
    {
        WrapperStrings.ResetForTesting();
    }

    /// <summary>
    /// The boxes shown, and the one after them, are numbered together from the first as each of the two is shown for the first
    /// time and again; and as the row shows another property meanwhile, and the host has other words, each has that one's path and
    /// those words.
    /// </summary>
    [Theory]
    [MemberData(nameof(Each))]
    public Task What_is_shown_in_turn_has_the_ids_of_its_place_and_what_its_row_has_been_given_meanwhile(HostTheme theme, InTurn way) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        (Control shows, Action<int> show) = Showing(way, Boxes("a", "b"), Boxes("c"));
        Control row = HostEditors.Marked(HostEditors.Property(Path), new StackPanel { Children = { shows, Boxes("after") } });

        ShownContent.WhileShown([row], _ =>
        {
            AssertShows(Path, "a", "b", "after");
            for (int time = 0; time < 2; time++)
            {
                Show(1);
                AssertShows(Path, "c", "after");
                Show(0);
                AssertShows(Path, "a", "b", "after");
            }

            Show(1);
            WrapperStrings.Resolver = static key => $"Other {key}";
            row.DataContext = HostEditors.Property(OtherPath);
            Dispatcher.UIThread.RunJobs();
            AssertShows(OtherPath, "c", "after");
            Show(0);
            AssertShows(OtherPath, "a", "b", "after");
        });

        void Show(int which)
        {
            show(which);
            Dispatcher.UIThread.RunJobs();
        }

        void AssertShows(string path, params string[] texts)
        {
            // A list and a carousel scroll what they show, and their own bar comes first.
            int before = way is InTurn.List or InTurn.Carousel or InTurn.CarouselPage ? 2 : 1;
            string at = path == Path ? "" : path;
            Assert.Equal(texts.Select((text, i) => $"{text} {at}#vscroll{(i + before == 1 ? "" : i + before)}"), HostEditors.Bars(row));

            // The package alone names a bar, in both themes.
            string name = path == Path ? "[NameScrollVertical]" : "Other NameScrollVertical";
            Assert.All(HostEditors.Boxes(row), box => Assert.Equal(name, AutomationProperties.GetName(HostEditors.VerticalBarOf(box))));

            string?[] ids = [.. ThemeParts.ControlsIn(row).Where(part => part.IsEffectivelyVisible).Select(AutomationProperties.GetAutomationId)];
            Assert.All(ids, id => Assert.StartsWith(path + "#", id, StringComparison.Ordinal));
            Assert.Equal(ids.Length, ids.Distinct().Count());
        }
    }, CancellationToken.None);

    private static StackPanel Boxes(params string[] texts)
    {
        StackPanel boxes = new();
        boxes.Children.AddRange(texts.Select(text => new TextBox { Text = text }));
        return boxes;
    }

    /// <summary>What shows <paramref name="first"/> or <paramref name="second"/>, the first at first, and what has it show the one or the other.</summary>
    private static (Control Control, Action<int> Show) Showing(InTurn way, Control first, Control second)
    {
        switch (way)
        {
            case InTurn.Tabs:
                TabControl tabs = new() { Items = { new TabItem { Header = "First", Content = first }, new TabItem { Header = "Second", Content = second } } };
                return (tabs, which => tabs.SelectedIndex = which);

            case InTurn.TabbedPage:
                TabbedPage tabbed = new() { Height = 300, PageTransition = null, Pages = Pages() };
                return (tabbed, which => tabbed.SelectedIndex = which);

            case InTurn.CarouselPage:
                CarouselPage turned = new() { Height = 300, PageTransition = null, Pages = Pages() };
                return (turned, which => turned.SelectedIndex = which);

            case InTurn.NavigationPage:
                ContentPage[] pages = Pages();
                NavigationPage navigation = new() { Height = 300, PageTransition = null, Content = pages[0] };
                return (navigation, which => _ = which == 1 ? navigation.PushAsync(pages[1]) : navigation.PopAsync());

            case InTurn.List:
                ListBox list = new() { Height = 120, Items = { new ListBoxItem { Height = 200, Content = first }, new ListBoxItem { Height = 200, Content = second } } };
                return (list, which => Assert.IsAssignableFrom<ScrollViewer>(list.Scroll).Offset = new Vector(0, which * 280));

            case InTurn.Carousel:
                Carousel carousel = new() { PageTransition = null, Items = { first, second } };
                return (carousel, which => carousel.SelectedIndex = which);

            default:
                OneOfTwo own = new(first, second);
                return (own, own.Show);
        }

        ContentPage[] Pages() => [new() { Header = "First", Content = first }, new() { Header = "Second", Content = second }];
    }

    /// <summary>A control of a host's that keeps two others its logical children and shows one.</summary>
    private sealed class OneOfTwo : Control
    {
        private readonly Control[] _both;

        internal OneOfTwo(params Control[] both)
        {
            _both = both;
            LogicalChildren.AddRange(both);
            Show(0);
        }

        internal void Show(int which)
        {
            VisualChildren.Clear();
            VisualChildren.Add(_both[which]);
            InvalidateMeasure();
        }
    }
}
