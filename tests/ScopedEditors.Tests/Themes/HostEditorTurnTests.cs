using System.Diagnostics;
using System.Reflection;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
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
/// row's property give it now, and the words of now, whichever of the two is shown and however often, and while both are, as a
/// transition goes on or a person swipes (<c>plans/00010</c>, decision 9).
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

    /// <summary>Those of them that show both while a transition goes on.</summary>
    public static MatrixTheoryData<HostTheme, InTurn> EachWithATransition => new(
        [HostTheme.Semi, HostTheme.Fluent],
        [InTurn.Tabs, InTurn.TabbedPage, InTurn.CarouselPage, InTurn.NavigationPage, InTurn.Carousel]);

    /// <summary>Those of them that a person swipes.</summary>
    public static MatrixTheoryData<HostTheme, InTurn> EachThatIsSwiped => new([HostTheme.Semi, HostTheme.Fluent], [InTurn.CarouselPage, InTurn.Carousel]);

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
            AssertShows(row, way, Path, "a", "b", "after");
            for (int time = 0; time < 2; time++)
            {
                Show(1);
                AssertShows(row, way, Path, "c", "after");
                Show(0);
                AssertShows(row, way, Path, "a", "b", "after");
            }

            Show(1);
            ShowTheOtherProperty(row);
            AssertShows(row, way, OtherPath, "c", "after");
            Show(0);
            AssertShows(row, way, OtherPath, "a", "b", "after");
        });

        void Show(int which)
        {
            show(which);
            Dispatcher.UIThread.RunJobs();
        }
    }, CancellationToken.None);

    /// <summary>
    /// While a transition shows what goes and what comes, each part in either has an id of its own, and what has come has the ids of
    /// its place once the other is gone. A carousel counts what comes first, which so keeps the ids it takes.
    /// </summary>
    [Theory]
    [MemberData(nameof(EachWithATransition))]
    public Task What_a_transition_shows_at_once_has_ids_of_its_own(HostTheme theme, InTurn way) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        HeldTransition transition = new();
        (Control shows, Action<int> show) = Showing(way, Boxes("a", "b"), Boxes("c"), transition);
        Control row = HostEditors.Marked(HostEditors.Property(Path), new StackPanel { Children = { shows, Boxes("after") } });

        ShownContent.WhileShown([row], _ =>
        {
            show(1);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["a", "after", "b", "c"], HostEditors.Boxes(row).Select(box => box.Text).Order(StringComparer.Ordinal));
            AssertEachPartHasAnIdOfItsOwn(row, Path);
            if (way is InTurn.Carousel or InTurn.CarouselPage)
            {
                Assert.Equal(["a #vscroll3", "b #vscroll4", "c #vscroll2", "after #vscroll5"], HostEditors.Bars(row));
            }

            transition.End();
            Dispatcher.UIThread.RunJobs();
            AssertShows(row, way, Path, "c", "after");
        });
    }, CancellationToken.None);

    /// <summary>
    /// What a person swipes to has what it takes while the finger is still down, numbered after the current item, which keeps its
    /// ids. Once the finger is off, what is left has the ids of its place, whether the swipe is taken back or goes through; and what
    /// is swiped to again has the path of the property its row has been given meanwhile, and the words.
    /// </summary>
    [Theory]
    [MemberData(nameof(EachThatIsSwiped))]
    public Task What_is_swiped_to_is_numbered_after_the_current_item_until_it_is_that_one(HostTheme theme, InTurn way) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        (Control shows, _) = Showing(way, Boxes("a", "b"), Boxes("c"));
        Control row = HostEditors.Marked(HostEditors.Property(Path), new StackPanel { Children = { shows, Boxes("after") } });

        ShownContent.WhileShown([row], _ =>
        {
            Finger finger = new(shows);
            finger.Swipe(100);
            Assert.Equal(["a #vscroll2", "b #vscroll3", "c #vscroll4", "after #vscroll5"], HostEditors.Bars(row));
            AssertEachPartHasAnIdOfItsOwn(row, Path);
            finger.LiftUntil(() => HostEditors.Boxes(row).Length == 3, speed: 0);
            AssertShows(row, way, Path, "a", "b", "after");

            finger.Swipe(100);
            finger.LiftUntil(() => HostEditors.Boxes(row).Length == 2, speed: 2000);
            AssertShows(row, way, Path, "c", "after");

            ShowTheOtherProperty(row);
            finger.Swipe(-100);
            Assert.Equal(
                [$"a {OtherPath}#vscroll3", $"b {OtherPath}#vscroll4", $"c {OtherPath}#vscroll2", $"after {OtherPath}#vscroll5"],
                HostEditors.Bars(row));
            AssertEachPartHasAnIdOfItsOwn(row, OtherPath);
            finger.LiftUntil(() => HostEditors.Boxes(row).Length == 3, speed: 2000);
            AssertShows(row, way, OtherPath, "a", "b", "after");
        });
    }, CancellationToken.None);

    /// <summary>
    /// So has what a person swipes to from something that has no part and no text, whose going asks for nothing: it has what it takes
    /// from the swipe itself, or never.
    /// </summary>
    [Theory]
    [MemberData(nameof(EachThatIsSwiped))]
    public Task What_is_swiped_to_from_what_has_no_part_has_the_ids_of_its_place(HostTheme theme, InTurn way) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        (Control shows, _) = Showing(way, new Border { Height = 40 }, Boxes("c"));
        Control row = HostEditors.Marked(HostEditors.Property(Path), new StackPanel { Children = { shows, Boxes("after") } });

        ShownContent.WhileShown([row], _ =>
        {
            AssertShows(row, way, Path, "after");
            Finger finger = new(shows);
            finger.Swipe(100);
            finger.LiftUntil(() => finger.Current == 1, speed: 2000);
            AssertShows(row, way, Path, "c", "after");
        });
    }, CancellationToken.None);

    /// <summary>
    /// What gives way to something that has no part and no text is counted no more, though what comes asks for nothing, and is counted
    /// as it was once it is back.
    /// </summary>
    [Theory]
    [MemberData(nameof(Each))]
    public Task What_gives_way_to_what_has_no_part_is_counted_no_more(HostTheme theme, InTurn way) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        (Control shows, Action<int> show) = Showing(way, Boxes("a"), new Border { Height = 40 });
        Control row = HostEditors.Marked(HostEditors.Property(Path), new StackPanel { Children = { shows, Boxes("after") } });

        ShownContent.WhileShown([row], _ =>
        {
            AssertShows(row, way, Path, "a", "after");
            for (int time = 0; time < 2; time++)
            {
                show(1);
                Dispatcher.UIThread.RunJobs();
                AssertShows(row, way, Path, "after");
                show(0);
                Dispatcher.UIThread.RunJobs();
                AssertShows(row, way, Path, "a", "after");
            }
        });
    }, CancellationToken.None);

    /// <summary>What was out of view for one pass alone, which gave the row another property's path and words, has them once it is back.</summary>
    [Theory]
    [InlineData(HostTheme.Semi)]
    [InlineData(HostTheme.Fluent)]
    public Task What_missed_one_pass_alone_has_what_it_gave_once_it_is_back(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        OneOfTwo shows = new(Boxes("a", "b"), Boxes("c"));
        Control row = HostEditors.Marked(HostEditors.Property(Path), new StackPanel { Children = { shows, Boxes("after") } });

        ShownContent.WhileShown([row], _ =>
        {
            shows.Show(1);
            ShowTheOtherProperty(row);
            AssertShows(row, InTurn.ControlOfTheHosts, OtherPath, "c", "after");
            shows.Show(0);
            Dispatcher.UIThread.RunJobs();
            AssertShows(row, InTurn.ControlOfTheHosts, OtherPath, "a", "b", "after");
        });
    }, CancellationToken.None);

    /// <summary>A tree item whose header shows one text and then another has its chevron told by the one it shows.</summary>
    [Theory]
    [InlineData(HostTheme.Semi)]
    [InlineData(HostTheme.Fluent)]
    public Task A_chevron_takes_the_text_its_header_shows_in_turn(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        OneOfTwo header = new(new TextBlock { Text = "One" }, new TextBlock { Text = "Two" });
        TreeView tree = new() { Items = { new TreeViewItem { Header = header, Items = { new TreeViewItem { Header = "Inside" } } } } };
        Control row = HostEditors.Marked(HostEditors.Property(Path), tree);

        ShownContent.WhileShown([row], _ =>
        {
            Assert.Equal(Path + "#expand:One", IdOfTheChevron());
            foreach ((int which, string text) in new[] { (1, "Two"), (0, "One"), (1, "Two") })
            {
                header.Show(which);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal($"{Path}#expand:{text}", IdOfTheChevron());
            }
        });

        string? IdOfTheChevron() => Assert.Single(
            ThemeParts.ControlsIn(row).Select(AutomationProperties.GetAutomationId),
            static id => id?.Contains("#expand:", StringComparison.Ordinal) is true);
    }, CancellationToken.None);

    private static void ShowTheOtherProperty(Control row)
    {
        WrapperStrings.Resolver = static key => $"Other {key}";
        row.DataContext = HostEditors.Property(OtherPath);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>That <paramref name="row"/> shows a box of each of <paramref name="texts"/>, in order, each numbered by its place.</summary>
    private static void AssertShows(Control row, InTurn way, string path, params string[] texts)
    {
        // A list and a carousel scroll what they show, and their own bar comes first.
        int before = way is InTurn.List or InTurn.Carousel or InTurn.CarouselPage ? 2 : 1;
        string at = path == Path ? "" : path;
        Assert.Equal(texts.Select((text, i) => $"{text} {at}#vscroll{(i + before == 1 ? "" : i + before)}"), HostEditors.Bars(row));

        // The package alone names a bar, in both themes.
        string name = path == Path ? "[NameScrollVertical]" : "Other NameScrollVertical";
        Assert.All(HostEditors.Boxes(row), box => Assert.Equal(name, AutomationProperties.GetName(HostEditors.VerticalBarOf(box))));
        AssertEachPartHasAnIdOfItsOwn(row, path);
    }

    /// <summary>
    /// That each part of what <paramref name="row"/> shows has an id of its own from <paramref name="path"/>, one its control hides
    /// among them, as a box hides its bars while its text fits.
    /// </summary>
    private static void AssertEachPartHasAnIdOfItsOwn(Control row, string path)
    {
        string?[] ids = [.. ThemeParts.ControlsIn(row).Where(static part => IsOfWhatIsShown(part)).Select(AutomationProperties.GetAutomationId)];
        Assert.NotEmpty(ids);
        Assert.All(ids, id => Assert.StartsWith(path + "#", id, StringComparison.Ordinal));
        Assert.Equal(ids.Length, ids.Distinct().Count());

        static bool IsOfWhatIsShown(Control part) => part.TemplatedParent is Control above ? IsOfWhatIsShown(above) : part.IsEffectivelyVisible;
    }

    private static StackPanel Boxes(params string[] texts)
    {
        StackPanel boxes = new();
        boxes.Children.AddRange(texts.Select(text => new TextBox { Text = text }));
        return boxes;
    }

    /// <summary>
    /// What shows <paramref name="first"/> or <paramref name="second"/>, the first at first, from one to the other at once or with
    /// <paramref name="transition"/>, and what has it show the one or the other.
    /// </summary>
    private static (Control Control, Action<int> Show) Showing(InTurn way, Control first, Control second, IPageTransition? transition = null)
    {
        switch (way)
        {
            case InTurn.Tabs:
                TabControl tabs = new()
                {
                    PageTransition = transition,
                    Items = { new TabItem { Header = "First", Content = first }, new TabItem { Header = "Second", Content = second } },
                };
                return (tabs, which => tabs.SelectedIndex = which);

            case InTurn.TabbedPage:
                TabbedPage tabbed = new() { Height = 300, PageTransition = transition, Pages = Pages() };
                return (tabbed, which => tabbed.SelectedIndex = which);

            case InTurn.CarouselPage:
                CarouselPage turned = new() { Height = 300, PageTransition = transition, Pages = Pages() };
                return (turned, which => turned.SelectedIndex = which);

            case InTurn.NavigationPage:
                ContentPage[] pages = Pages();
                NavigationPage navigation = new() { Height = 300, PageTransition = transition, Content = pages[0] };
                return (navigation, which => _ = which == 1 ? navigation.PushAsync(pages[1]) : navigation.PopAsync());

            case InTurn.List:
                ListBox list = new() { Height = 120, Items = { new ListBoxItem { Height = 200, Content = first }, new ListBoxItem { Height = 200, Content = second } } };
                return (list, which => Assert.IsAssignableFrom<ScrollViewer>(list.Scroll).Offset = new Vector(0, which * 280));

            case InTurn.Carousel:
                Carousel carousel = new() { PageTransition = transition, IsSwipeEnabled = true, Items = { first, second } };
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

    /// <summary>A transition that shows what goes and what comes until the test ends it, and hides what went then, as Avalonia's own do.</summary>
    private sealed class HeldTransition : IPageTransition
    {
        private readonly TaskCompletionSource _end = new();

        public async Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
        {
            if (to is not null)
            {
                to.IsVisible = true;
            }

            await _end.Task;
            if (from is not null && !cancellationToken.IsCancellationRequested)
            {
                from.IsVisible = false;
            }
        }

        internal void End() => _end.SetResult();
    }

    /// <summary>A finger that swipes the carousel <paramref name="shows"/> is, or holds, as Avalonia tells its panel of one.</summary>
    private sealed class Finger(Control shows)
    {
        private readonly VirtualizingCarouselPanel _panel = Assert.Single(shows.GetVisualDescendants().OfType<VirtualizingCarouselPanel>());
        private int _swipe;

        /// <summary>The place of the item the carousel shows.</summary>
        internal int Current => Assert.IsAssignableFrom<Carousel>(_panel.TemplatedParent).SelectedIndex;

        /// <summary>Comes down and moves by <paramref name="distance"/>, to the next item or, below zero, to the one before.</summary>
        internal void Swipe(double distance)
        {
            _swipe++;
            _panel.RaiseEvent(new SwipeGestureEventArgs(_swipe, new Vector(distance, 0), default));
            Dispatcher.UIThread.RunJobs();
        }

        /// <summary>
        /// Comes off at <paramref name="speed"/>, which takes so short a swipe back at none, and waits while the carousel moves on to
        /// what it then shows, for ten seconds at most.
        /// </summary>
        /// <remarks>It moves by an animation, whose time a timer tells, and only a dispatcher that runs hears one.</remarks>
        internal void LiftUntil(Func<bool> isThere, double speed)
        {
            _panel.RaiseEvent(new SwipeGestureEndedEventArgs(_swipe, new Vector(speed, 0)));
            DispatcherFrame moving = new();
            long lifted = Stopwatch.GetTimestamp();
            using (DispatcherTimer.Run(IsMoving, TimeSpan.FromMilliseconds(10)))
            {
                Dispatcher.UIThread.PushFrame(moving);
            }

            Assert.True(isThere());
            Dispatcher.UIThread.RunJobs();

            bool IsMoving() => moving.Continue = !isThere() && Stopwatch.GetElapsedTime(lifted) < TimeSpan.FromSeconds(10);
        }
    }
}
