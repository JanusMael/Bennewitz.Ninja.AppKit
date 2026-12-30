using System.Collections.ObjectModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;
using Calendar = Avalonia.Controls.Calendar;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Themes;

/// <summary>
/// The wrapper's helper gives the parts of a host's editor what they take again on each event that changes the editor, and
/// touches no part the event does not concern but for a number its place now gives it; and it starts to hear those events once
/// in the process, whichever of the three that start it comes first (<c>plans/00010</c>, decision 9).
/// </summary>
/// <remarks>
/// A part given anew hears its name, its tooltip and its id taken back and given again, the same or not, so what each part
/// hears as a test changes the editor tells which of them a pass touched.
/// </remarks>
public sealed class HostEditorEventTests : IDisposable
{
    private const string Path = HostEditors.Path;
    private const string NamesUri = "avares://ScopedEditors.AvaloniaUI/Themes/AccessibilityNames.axaml";

    public HostEditorEventTests()
    {
        WrapperStrings.ResetForTesting();
    }

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    /// <summary>A grid whose cells keep the box each shows as their row shows another item, and one whose cells build it anew.</summary>
    public static MatrixTheoryData<HostTheme, bool> GridsOfBoxes => new([HostTheme.Semi, HostTheme.Fluent], [true, false]);

    /// <summary>A row of a property that has a path, and one of a property that has none, in which no part has an id.</summary>
    public static MatrixTheoryData<HostTheme, string> RowsWithAPathAndWithNone => new([HostTheme.Semi, HostTheme.Fluent], [Path, ""]);

    /// <summary>The style classes by which a box shows a button of its theme's beside its text.</summary>
    public static MatrixTheoryData<HostTheme, string> ButtonsInABox => new([HostTheme.Semi, HostTheme.Fluent], ["clearButton", "revealPasswordButton"]);

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public void Dispose()
    {
        WrapperStrings.ResetForTesting();
        EditorParts.Register();
    }

    // -----------------------------------------------------------------------
    // Each event, and what it concerns
    // -----------------------------------------------------------------------

    /// <summary>A template applied anew gives its new parts what the old ones had, which keep nothing, and no other part anything.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_template_applied_anew_concerns_its_control_s_parts_alone(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        TextBox first = new() { Text = "first" };
        TextBox second = new() { Text = "second" };
        Control row = HostEditors.Row(Path, new StackPanel { Children = { first, second } });

        ShownContent.WhileShown([row], _ =>
        {
            ThemeParts.Part[] given = ThemeParts.InOrder(ThemeParts.In(second));
            Control[] left = ThemeParts.ControlsIn(second);
            Assert.Equal(theme == HostTheme.Semi ? 4 : 2, left.Length);

            Heard heard = WhatIsHeard(row, () => second.Template = new ThemeParts.Again(second.Template!));

            Assert.Equal(given.Select(part => part.Id), heard.Left);
            Assert.All(left, AssertHasNothingOfTheRow);
            Assert.Empty(heard.Any);
            Assert.Equal(given, ThemeParts.InOrder(ThemeParts.In(second)));
        });
    }, CancellationToken.None);

    /// <summary>
    /// As an item comes, moves or goes, in a list that virtualizes its items and in one that does not, the parts of each other
    /// that the list leaves shown take no more than their new numbers.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task An_item_that_comes_moves_or_goes_gives_the_others_their_numbers_alone(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        foreach (ItemsControl list in (ItemsControl[])[new ItemsControl(), new ListBox()])
        {
            ObservableCollection<string> items = ["a", "b", "c"];
            list.ItemsSource = items;
            list.ItemTemplate = new FuncDataTemplate<string>((item, _) => new TextBox { Text = item });
            Control row = HostEditors.Row(Path, list);

            ShownContent.WhileShown([row], _ =>
            {
                AssertBars(list, "a", "b", "c");

                AssertNumbersAlone(row, () => items.Insert(0, "added"));
                AssertBars(list, "added", "a", "b", "c");

                AssertNumbersAlone(row, () => items.Move(3, 0));
                AssertBars(list, "c", "added", "a", "b");

                AssertNumbersAlone(row, () => items.RemoveAt(0));
                AssertBars(list, "added", "a", "b");
            });
        }

        static void AssertNumbersAlone(Control row, Action change)
        {
            Heard heard = WhatIsHeard(row, change);
            Assert.NotEmpty(heard.Any);
            Assert.Empty(heard.Words);
        }

        // A list box scrolls its items, and its own bar comes before theirs.
        static void AssertBars(ItemsControl list, params string[] texts)
        {
            int before = list is ListBox ? 1 : 0;
            Assert.Equal(texts.Select((text, at) => $"{text} #vscroll{(at + before == 0 ? "" : at + before + 1)}"), HostEditors.Bars(list));
        }
    }, CancellationToken.None);

    /// <summary>
    /// The children a host moves in their panel, one or several at once, which raises nothing on them, are concerned, and those they
    /// pass are numbered again.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Children_moved_in_a_panel_are_concerned_and_those_they_pass_are_numbered_again(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        TextBox[] boxes = [.. "abcd".Select(text => new TextBox { Text = $"{text}" })];
        StackPanel editor = new();
        editor.Children.AddRange(boxes);
        Control row = HostEditors.Row(Path, editor);

        ShownContent.WhileShown([row], _ =>
        {
            AssertMoves(() => editor.Children.Move(2, 0), moved: "c", passed: "ab", now: "cabd");
            AssertMoves(() => editor.Children.MoveRange(0, 2, 3), moved: "ca", passed: "bd", now: "bdca");
        });

        void AssertMoves(Action move, string moved, string passed, string now)
        {
            string[] ofTheMoved = IdsInBoxes(moved);
            string[] ofEither = IdsInBoxes(moved + passed);

            Heard heard = WhatIsHeard(row, move);

            Assert.Equal(ofTheMoved, heard.Words);
            Assert.Equal(ofEither, heard.Any);
            Assert.Equal(now.Select((text, at) => $"{text} #vscroll{(at == 0 ? "" : at + 1)}"), HostEditors.Bars(editor));
        }

        string[] IdsInBoxes(string texts) => [.. boxes.Where(box => texts.Contains(box.Text!, StringComparison.Ordinal)).SelectMany(IdsIn).Order(StringComparer.Ordinal)];
    }, CancellationToken.None);

    /// <summary>
    /// The children of a panel, and the rows and groups of a grid, are heard once, however many passes walk the two: a handler more at
    /// each would be one more to run at each change, for as long as the control lives.
    /// </summary>
    [Fact]
    public Task A_panel_and_a_grid_are_heard_once_however_many_passes_walk_them() => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Semi);
        DataGrid grid = WithABoxInEachRow(["a"]);
        StackPanel editor = new() { Children = { grid } };
        Control row = HostEditors.Marked(HostEditors.Property(Path), editor);

        ShownContent.WhileShown([row], _ =>
        {
            for (int time = 0; time < 3; time++)
            {
                row.DataContext = HostEditors.Property($"settings.{time}");
                Dispatcher.UIThread.RunJobs();
                Assert.Equal($"a settings.{time}#vscroll2", Assert.Single(HostEditors.Bars(grid)));
            }

            Assert.Equal(1, HandlersIn(editor.Children, typeof(AvaloniaList<Control>), "_collectionChanged"));
            Assert.All(
                [nameof(grid.LoadingRow), nameof(grid.UnloadingRow), nameof(grid.LoadingRowGroup), nameof(grid.UnloadingRowGroup)],
                name => Assert.Equal(1, HandlersIn(grid, typeof(DataGrid), name)));
        });

        // The package's alone, since a panel hears its children too. Nothing public tells who hears an event.
        static int HandlersIn(object raises, Type declares, string field) =>
            Assert.IsAssignableFrom<Delegate>(declares.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(raises))
                  .GetInvocationList()
                  .Count(handler => handler.Method.Module == typeof(EditorParts).Module);
    }, CancellationToken.None);

    /// <summary>
    /// The button Fluent puts in a box as it takes the focus is given what it takes, and gives it up as it goes, and no other
    /// part hears of either.
    /// </summary>
    [Fact]
    public Task A_button_Fluent_puts_in_a_box_is_concerned_alone() => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Fluent);
        TextBox first = new() { Text = "first", Classes = { "clearButton" } };
        TextBox second = new() { Text = "second", Classes = { "clearButton" } };
        Control row = HostEditors.Row(Path, new StackPanel { Children = { first, second } });

        ShownContent.WhileShown([row], _ =>
        {
            Assert.Empty(WhatIsHeard(row, () => second.Focus()).Any);
            Button shown = Assert.IsType<Button>(second.InnerRightContent);
            Assert.Equal((Path + "#clear2", "[TipClearText]"), (AutomationProperties.GetAutomationId(shown), ToolTip.GetTip(shown)));

            Assert.Empty(WhatIsHeard(row, () => first.Focus()).Any);
            Assert.Null(second.InnerRightContent);
            AssertHasNothingOfTheRow(shown);
            Assert.Equal(Path + "#clear", AutomationProperties.GetAutomationId(Assert.IsType<Button>(first.InnerRightContent)));
        });
    }, CancellationToken.None);

    /// <summary>
    /// The button Fluent puts in a box is given its number once, that of the box's place by then, where another box comes before
    /// its own in the same turn, after the button or ahead of it.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task A_button_Fluent_puts_in_a_box_is_given_its_number_once(bool comesFirst) => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Fluent);
        TextBox[] boxes = [.. "ab".Select(text => new TextBox { Text = $"{text}", Classes = { "clearButton" } })];
        StackPanel editor = new();
        editor.Children.AddRange(boxes);

        ShownContent.WhileShown([HostEditors.Row(Path, editor)], _ =>
        {
            Focus(boxes[1]);
            Button button = Assert.IsType<Button>(boxes[1].InnerRightContent);
            Focus(boxes[0]);
            Assert.Null(boxes[1].InnerRightContent);
            List<string?> given = [];
            button.PropertyChanged += (_, e) =>
            {
                if (e.Property == AutomationProperties.AutomationIdProperty)
                {
                    given.Add((string?)e.NewValue);
                }
            };

            Action[] turn = [() => editor.Children.Insert(0, new TextBox()), () => Assert.True(boxes[1].Focus())];
            Array.ForEach(comesFirst ? turn : [turn[1], turn[0]], change => change());
            Dispatcher.UIThread.RunJobs();
            Assert.Same(button, boxes[1].InnerRightContent);
            Assert.Equal([Path + "#clear3"], given);
        });

        static void Focus(TextBox box)
        {
            Assert.True(box.Focus());
            Dispatcher.UIThread.RunJobs();
        }
    }, CancellationToken.None);

    /// <summary>
    /// The tooltip of a button that a box shows while it has the focus and a text stays open as a person points at it, the first
    /// time and every other, whatever has come to the row since the button was last there.
    /// </summary>
    /// <remarks>
    /// What a tooltip shows asks for a pass as it opens, and a part that is given everything anew has its tooltip shut: until
    /// 2026-12-16 the one over Fluent's button, given what it takes without a pass, shut as it opened.
    /// </remarks>
    [Theory]
    [MemberData(nameof(ButtonsInABox))]
    public Task The_tooltip_of_a_button_in_a_box_stays_open_as_a_person_points_at_it(HostTheme theme, string shownBy) => Session.Dispatch(() =>
    {
        OpenTooltips.WithoutDelay(HostEditors.Start(theme));
        TextBox box = new() { Width = 300, Classes = { shownBy } };
        TextBox other = new() { Width = 300 };
        StackPanel editor = new() { Children = { box, other } };

        ShownContent.WhileShown([HostEditors.Row(Path, editor)], window =>
        {
            for (int time = 0; time < 2; time++)
            {
                Assert.True(box.Focus());
                box.Text = "filled";
                Dispatcher.UIThread.RunJobs();
                Button button = Assert.Single(box.GetVisualDescendants().OfType<Button>(), static button => button.IsEffectivelyVisible);
                for (int pointed = 0; pointed < 2; pointed++)
                {
                    string open = Assert.Single(OpenTooltips.At(window, DescriptionLinks.CentreOf(window, button)));
                    Assert.EndsWith(shownBy == "clearButton" ? ": [TipClearText]" : ": [TipRevealText]", open, StringComparison.Ordinal);
                    Assert.Empty(OpenTooltips.At(window, new Point(899, 899)));
                }

                box.Text = "";
                Assert.True(other.Focus());
                editor.Children.Add(new TextBox());
                Dispatcher.UIThread.RunJobs();
            }
        });
    }, CancellationToken.None);

    /// <summary>
    /// A pass walks the whole row, so only what may change something it gives asks for one: a control with parts that comes or
    /// goes, and a part that comes as its control's template writes it. A part that goes does not, nor does any other control that
    /// comes or goes: the icon Semi's clear button first shows with the focus, Fluent's clear button, which comes and goes with the
    /// focus and is given what the last pass made for it, and a button of the host's, in a box too. What a tab holds asks for one as
    /// it is shown and as it is shown no more, where it has a part, though the row holds it throughout; and what a popup holds is
    /// counted open and closed.
    /// </summary>
    [Theory]
    [MemberData(nameof(RowsWithAPathAndWithNone))]
    public Task Only_what_may_change_something_a_pass_gives_asks_for_one(HostTheme theme, string path) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        CountingPanel panel = new();
        ListBox list = new() { ItemsSource = new[] { "one" }, ItemsPanel = new FuncTemplate<Panel?>(() => panel) };
        TextBox[] boxes = [.. "ab".Select(text => new TextBox { Text = $"{text}", Classes = { "clearButton" } })];
        Slider slider = new();
        Button hosts = new() { Content = new PathIcon() };
        TabControl tabs = new() { Items = { new TabItem { Header = "a", Content = new PathIcon() }, new TabItem { Header = "b", Content = new Border() }, new TabItem { Header = "c", Content = new TextBox() } } };
        ComboBox combo = new() { ItemsSource = new[] { "fast" } };
        StackPanel editor = new() { Children = { list, boxes[0], boxes[1], slider, hosts, tabs, combo } };
        int moved = 0;
        using IDisposable heard = EditorParts.RowProperty.Changed.AddClassHandler<Control>((_, _) => moved++);

        ShownContent.WhileShown([HostEditors.Row(path, editor)], _ =>
        {
            bool isFluent = theme == HostTheme.Fluent;
            NumericUpDown withParts = new() { IsVisible = false };
            Button withNone = new() { Content = new PathIcon() };
            (string What, Action Change, bool Moves, bool Asks)[] changes =
            [
                // Hidden, it has no part yet, and counts.
                ("a control with parts comes", () => editor.Children.Add(withParts), true, true),
                ("a control with parts goes", () => editor.Children.Remove(withParts), true, true),
                ("the parts of a control come anew", () => slider.Template = new ThemeParts.Again(slider.Template!), true, true),
                ("a control with no part comes", () => editor.Children.Add(withNone), true, false),
                ("a control with no part goes", () => editor.Children.Remove(withNone), true, false),
                ("a tab shows what has no part", () => tabs.SelectedIndex = 1, false, false),
                ("a tab shows a box first", () => tabs.SelectedIndex = 2, true, true),
                ("a tab shows what has no part in its place", () => tabs.SelectedIndex = 1, false, true),
                ("the tab shows its box again", () => tabs.SelectedIndex = 2, false, true),
                ("a box takes the focus first", () => boxes[0].Focus(), true, false),
                ("another takes it", () => boxes[1].Focus(), true, false),
                ("the first takes it again", () => boxes[0].Focus(), isFluent, false),
                ("the host's button takes it", () => hosts.Focus(), isFluent, false),
                ("the host puts a button in a box", () => boxes[0].InnerRightContent = new Button { Theme = new ControlTheme(typeof(Button)) }, true, false),
                ("a popup opens first", () => combo.IsDropDownOpen = true, true, true),
                ("it closes", () => combo.IsDropDownOpen = false, true, false),
            ];

            Assert.Equal(
                changes.Select(change => $"{change.What}: moves {change.Moves}, asks {change.Asks}"),
                changes.Select(change => $"{change.What}: {WhatFollows(change.Change)}").ToArray());
        });

        // A pass asks a list for the place of each item it shows, and here nothing else does.
        string WhatFollows(Action change)
        {
            (moved, panel.Asked) = (0, 0);
            change();
            Dispatcher.UIThread.RunJobs();
            return $"moves {moved > 0}, asks {panel.Asked > 0}";
        }
    }, CancellationToken.None);

    /// <summary>
    /// A row that leaves its window and comes back shows what it showed, so it asks for no pass, where nothing in it is built anew
    /// meanwhile, as a text a presenter shows is.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_row_that_leaves_its_window_and_comes_back_asks_for_no_pass(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        CountingPanel panel = new();
        ListBox list = new() { Items = { new ListBoxItem { Content = new PathIcon() } }, ItemsPanel = new FuncTemplate<Panel?>(() => panel) };
        Control row = HostEditors.Marked(HostEditors.Property(Path), list);

        ShownContent.WhileShown([row], _ =>
        {
            Panel view = Assert.IsAssignableFrom<Panel>(row.Parent);
            Assert.False(Asks(() => view.Children.Remove(row)));
            Assert.False(Asks(() => view.Children.Add(row)));
            Assert.True(Asks(() => row.DataContext = HostEditors.Property("settings.other")));
        });

        bool Asks(Action change)
        {
            panel.Asked = 0;
            change();
            Dispatcher.UIThread.RunJobs();
            return panel.Asked > 0;
        }
    }, CancellationToken.None);

    /// <summary>What a popup shows is concerned each time it opens, and nothing beside it, and nothing as it closes.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task What_a_popup_shows_is_concerned_alone_as_it_opens(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        string[] values = ["fast", "safe"];
        ComboBox combo = new() { ItemsSource = values };
        AutoCompleteBox suggests = new() { ItemsSource = values, MinimumPrefixLength = 0, FilterMode = AutoCompleteFilterMode.None };
        Control row = HostEditors.Row(Path, new StackPanel { Children = { combo, suggests, new TextBox { Text = "beside" } } });

        ShownContent.WhileShown([row], _ =>
        {
            AssertConcernsWhatItShows(combo, open => combo.IsDropDownOpen = open, "#hscroll2", "#vscroll2");

            // The list is the box's own part, and its bars are the list's.
            AssertConcernsWhatItShows(
                suggests, open => suggests.IsDropDownOpen = open, "#suggestion-list", "#suggestion-list#hscroll", "#suggestion-list#vscroll");
        });

        // What a popup holds is there before it first opens, but for what a template not applied yet writes.
        void AssertConcernsWhatItShows(Control control, Action<bool> open, params string[] roles)
        {
            Control shown = Assert.IsAssignableFrom<Control>(Assert.Single(control.GetVisualDescendants().OfType<Popup>()).Child);
            string[] before = IdsIn(shown);
            Assert.Equal(before, WhatIsHeard(row, () => open(true)).Any);
            string[] given = [.. roles.Select(role => Path + role)];
            Assert.Equal(given, IdsIn(shown));

            Assert.Empty(WhatIsHeard(row, () => open(false)).Any);
            Assert.Equal(given, WhatIsHeard(row, () => open(true)).Words);
            Assert.Equal(given, IdsIn(shown));
            open(false);
            Dispatcher.UIThread.RunJobs();
        }
    }, CancellationToken.None);

    /// <summary>
    /// What an open popup and an open flyout show is given everything anew with the rest of their row as the row's data changes,
    /// the words a host has changed meanwhile among it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task What_a_popup_shows_is_given_everything_anew_with_its_row(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        ComboBox combo = new() { ItemsSource = new[] { "fast", "safe" } };
        TextBox inside = new() { Text = "inside" };
        Button opens = new() { Content = "Open", Flyout = new Flyout { Content = inside } };
        Control row = HostEditors.Marked(HostEditors.Property(Path), new StackPanel { Children = { combo, opens } });

        ShownContent.WhileShown([row], _ =>
        {
            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            AssertIsGivenAnew(Assert.IsAssignableFrom<Control>(Assert.Single(combo.GetVisualDescendants().OfType<Popup>()).Child));
            combo.IsDropDownOpen = false;

            opens.Flyout.ShowAt(opens);
            Dispatcher.UIThread.RunJobs();
            AssertIsGivenAnew(Assert.IsAssignableFrom<Control>(inside.FindAncestorOfType<FlyoutPresenter>()));
        });

        void AssertIsGivenAnew(Control shown)
        {
            ThemeParts.Part[] before = ThemeParts.In(shown);
            Assert.Contains("[NameScrollVertical]", before.Select(part => part.Name));

            GiveOthers(static key => $"Other {key}", "settings.other");
            Assert.Equal(
                before.Select(part => new ThemeParts.Part("settings.other" + HostEditors.After(part.Id), InOthers(part.Name), InOthers(part.Tip))),
                ThemeParts.In(shown));

            GiveOthers(ThemeParts.InBrackets, Path);
            Assert.Equal(before, ThemeParts.In(shown));
        }

        void GiveOthers(Func<string, string> words, string path)
        {
            WrapperStrings.Resolver = words;
            row.DataContext = HostEditors.Property(path);
            Dispatcher.UIThread.RunJobs();
        }

        // What a theme names itself, as a bar's buttons, keeps its name.
        static string? InOthers(object? words) => words is string text && text.StartsWith('[') ? $"Other {text[1..^1]}" : words as string;
    }, CancellationToken.None);

    /// <summary>What two popups of the host's show at once is numbered by the places of the two, whichever opened first.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task What_two_popups_show_at_once_is_numbered_by_their_places(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        Popup[] popups = [.. "ab".Select(text => new Popup { Child = new TextBox { Text = $"{text}" } })];
        StackPanel editor = new();
        editor.Children.AddRange(popups);

        ShownContent.WhileShown([HostEditors.Row(Path, editor)], _ =>
        {
            foreach (Popup popup in (Popup[])[popups[1], popups[0]])
            {
                popup.IsOpen = true;
                Dispatcher.UIThread.RunJobs();
            }

            Assert.Equal(["a #vscroll", "b #vscroll2"], popups.Select(popup => HostEditors.BarOf(Assert.IsType<TextBox>(popup.Child))));
        });
    }, CancellationToken.None);

    /// <summary>
    /// What a host's flyout shows is given what it takes as it opens, its numbers after those of the row itself, and gives it up
    /// as the flyout closes, and nothing beside it hears of either.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task What_a_flyout_shows_is_concerned_alone_as_it_opens_and_gives_it_up_as_it_closes(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        TextBox inside = new() { Text = "inside" };
        Button opens = new() { Content = "Open", Flyout = new Flyout { Content = inside } };
        Control row = HostEditors.Row(Path, new StackPanel { Children = { opens, new TextBox { Text = "beside" } } });

        ShownContent.WhileShown([row], _ =>
        {
            for (int time = 0; time < 2; time++)
            {
                Assert.Empty(WhatIsHeard(row, () => opens.Flyout.ShowAt(opens)).Any);

                // The flyout scrolls what it shows, and its own bars come first.
                Control presenter = Assert.IsAssignableFrom<Control>(inside.FindAncestorOfType<FlyoutPresenter>());
                Control[] shown = ThemeParts.ControlsIn(presenter);
                Assert.Equal("inside #vscroll3", HostEditors.BarOf(inside));
                Assert.Equal(shown.Length, IdsIn(presenter).Except(IdsIn(row)).Count());

                Assert.Empty(WhatIsHeard(row, () => opens.Flyout.Hide()).Any);
                Assert.All(shown, AssertHasNothingOfTheRow);
            }
        });
    }, CancellationToken.None);

    /// <summary>What a flyout two of a host's buttons share shows is numbered by the one it is open on, whichever it was open on before.</summary>
    [Fact]
    public Task What_a_flyout_two_buttons_share_shows_is_numbered_by_the_one_it_is_open_on() => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Semi);
        TextBox inside = new() { Text = "inside" };
        Flyout shared = new() { Content = inside };
        Button[] buttons = [.. new[] { "first", "second" }.Select(name => new Button { Content = name, Flyout = shared })];
        StackPanel editor = new();
        foreach (Button button in buttons)
        {
            AutomationProperties.SetAutomationId(button, (string)button.Content!);
            editor.Children.Add(button);
        }

        ShownContent.WhileShown([HostEditors.Row(Path, editor)], _ =>
        {
            foreach (Button button in (Button[])[.. buttons, buttons[0]])
            {
                shared.ShowAt(button);
                Dispatcher.UIThread.RunJobs();

                // The flyout scrolls what it shows, and its own bar is the first.
                Assert.Equal($"inside {button.Content}#vscroll2", HostEditors.BarOf(inside));
                shared.Hide();
                Dispatcher.UIThread.RunJobs();
            }
        });
    }, CancellationToken.None);

    /// <summary>
    /// What a flyout shows that a host opens on one control while it is open on another is counted once, at the one it has moved to.
    /// </summary>
    [Fact]
    public Task What_a_flyout_shows_is_counted_once_as_it_moves_from_one_control_to_another() => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Semi);
        TextBox inside = new() { Text = "inside" };
        Flyout shared = new() { Content = inside };
        Button first = new() { Content = "first", Flyout = shared };
        Button second = new() { Content = "second", Flyout = shared };

        ShownContent.WhileShown([HostEditors.Row(Path, new StackPanel { Children = { first, second } })], _ =>
        {
            foreach (Button button in (Button[])[first, second, first])
            {
                shared.ShowAt(button);
                Dispatcher.UIThread.RunJobs();

                // The flyout scrolls what it shows, and its own bar is the first.
                Assert.Equal("inside #vscroll2", HostEditors.BarOf(inside));
            }

            shared.Hide();
        });
    }, CancellationToken.None);

    /// <summary>A host that adds to its editor as a part in it takes its name has what it adds covered with the rest.</summary>
    [Fact]
    public Task What_a_host_adds_as_a_part_takes_its_name_is_covered_too() => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Semi);
        StackPanel editor = new() { Children = { new TextBox { Text = "first" }, new TextBox { Text = "second" } } };
        using IDisposable heard = AutomationProperties.NameProperty.Changed.AddClassHandler<ScrollBar>((bar, _) =>
        {
            if (editor.Children.Count == 2 && bar.FindAncestorOfType<StackPanel>() == editor)
            {
                editor.Children.Add(new TextBox { Text = "added" });
            }
        });

        ShownContent.WhileShown([HostEditors.Row(Path, editor)], _ =>
            Assert.Equal(["first #vscroll", "second #vscroll2", "added #vscroll3"], HostEditors.Bars(editor)));
    }, CancellationToken.None);

    /// <summary>
    /// A menu a host gives a control is covered as it opens, whether a flyout or a context menu, its two scroll buttons the only
    /// parts of it a theme writes; and the one a theme gives a text box, selectable text or a scroll bar stays the theme's, as
    /// does one a host gives such a control through a style, which nothing tells from a theme's. One the host shows at such a control
    /// beside the theme's is the host's.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_menu_of_the_host_s_is_covered_and_a_theme_s_is_passed_over(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = HostEditors.Start(theme);
        application.Styles.Add(new Style(selector => selector.OfType<TextBox>().Class("styled"))
        {
            Setters =
            {
                new Setter(Control.ContextMenuProperty, new FuncTemplate<Control>(static () => new ContextMenu { Items = { new MenuItem { Header = "A style's" } } })),
            },
        });
        TextBox styled = new() { Classes = { "styled" } };
        Control[] withThemes = [new TextBox(), new SelectableTextBlock { Text = "text" }, new ScrollBar { IsVisible = true }];
        Control[] withHosts = [new TextBox(), new SelectableTextBlock { Text = "text" }, new ScrollBar { IsVisible = true }, new Border()];
        StackPanel editor = new();
        editor.Children.AddRange(withThemes);
        editor.Children.AddRange(withHosts);
        editor.Children.Add(styled);

        ShownContent.WhileShown([HostEditors.Row(Path, editor)], _ =>
        {
            ContextMenu given = Assert.IsType<ContextMenu>(styled.ContextMenu);
            given.Open(styled);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal([(null, null), (null, null)], ScrollButtonsIn(given));
            given.Close();
            Dispatcher.UIThread.RunJobs();

            (string?, string?)[] covered = [("[TipScrollMenuUp]", Path + "#scroll-up"), ("[TipScrollMenuDown]", Path + "#scroll-down")];
            foreach (Control control in withThemes)
            {
                MenuFlyout menu = Assert.IsType<MenuFlyout>(control.ContextFlyout);
                AssertShows(control, menu, (null, null), (null, null));
                AssertShows(control, new MenuFlyout { Items = { new MenuItem { Header = "The host's" } } }, covered);
            }

            foreach (Control control in withHosts)
            {
                MenuFlyout menu = new() { Items = { new MenuItem { Header = "The host's" } } };
                control.ContextFlyout = menu;
                AssertShows(control, menu, covered);

                // It stays on its control while it is closed, and is counted once however often a person opens it.
                control.ContextFlyout = null;
                control.ContextMenu = new ContextMenu { Items = { new MenuItem { Header = "The host's" } } };
                for (int time = 0; time < 2; time++)
                {
                    control.ContextMenu.Open(control);
                    Dispatcher.UIThread.RunJobs();
                    Assert.Equal(covered, ScrollButtonsIn(control.ContextMenu));
                    control.ContextMenu.Close();
                    Dispatcher.UIThread.RunJobs();
                }

                control.ContextMenu = null;
                Dispatcher.UIThread.RunJobs();
            }
        });

        static void AssertShows(Control control, MenuFlyout menu, params (string?, string?)[] expected)
        {
            menu.ShowAt(control);
            Dispatcher.UIThread.RunJobs();
            MenuItem item = menu.Items.OfType<MenuItem>().First();
            Assert.Equal(expected, ScrollButtonsIn(Assert.IsAssignableFrom<Control>(item.FindAncestorOfType<MenuFlyoutPresenter>())));
            menu.Hide();
            Dispatcher.UIThread.RunJobs();
        }

        // Each by the words and the id it was given, the one at the top first.
        static (string? Tip, string? Id)[] ScrollButtonsIn(Control menu) =>
        [
            .. ThemeParts.ControlsIn(menu).OfType<RepeatButton>().Where(part => part.TemplatedParent is ScrollViewer)
                         .OrderByDescending(part => DockPanel.GetDock(part) == Dock.Top)
                         .Select(part => (ToolTip.GetTip(part) as string, AutomationProperties.GetAutomationId(part))),
        ];
    }, CancellationToken.None);

    /// <summary>A header whose words change concerns the part of its own item, and no part of another's, one inside it included.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_header_s_words_concern_its_own_item_s_part_alone(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        TreeViewItem node = new() { Header = "Outer", IsExpanded = true, Items = { new TreeViewItem { Header = "Inner" } } };
        TreeView tree = new() { Items = { node, new TreeViewItem { Header = "Beside" } } };
        TableViewColumn column = new() { Header = "First", Binding = new Binding("."), Width = new GridLength(100) };
        TableView table = new()
        {
            Height = 120, ItemsSource = new[] { "a" },
            Columns = [column, new TableViewColumn { Header = "Second", Binding = new Binding("."), Width = new GridLength(100) }],
        };
        Control row = HostEditors.Row(Path, new StackPanel { Children = { tree, table } });

        ShownContent.WhileShown([row], _ =>
        {
            AssertConcerns(Path + "#expand:Outer", () => node.Header = "Renamed");
            Assert.Contains(Path + "#expand:Renamed", IdsIn(tree));

            AssertConcerns(Path + "#resize:First", () => column.Header = "Renamed");
            Assert.Contains(Path + "#resize:Renamed", IdsIn(table));
        });

        void AssertConcerns(string part, Action change)
        {
            Heard heard = WhatIsHeard(row, change);
            Assert.Equal([part], heard.Words);
            Assert.Equal([part], heard.Any);
        }
    }, CancellationToken.None);

    /// <summary>
    /// The header of a group a grid kept while it was scrolled away, and loads again for the group it had, gives its expander
    /// everything again, though its words have not changed.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_group_s_header_a_grid_loads_again_is_concerned_alone(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        DataGridCollectionView items = new(Enumerable.Range(0, 60).Select(number => $"{number}").ToArray())
        {
            GroupDescriptions = { new DataGridPathGroupDescription(nameof(string.Length)) },
        };
        DataGrid grid = new()
        {
            Height = 200, AutoGenerateColumns = false, ItemsSource = items, Columns = { new DataGridTextColumn { Header = "Number", Binding = new Binding(".") } },
        };
        Control row = HostEditors.Row(Path, grid);

        ShownContent.WhileShown([row], _ =>
        {
            DataGridCollectionViewGroup second = Assert.IsAssignableFrom<DataGridCollectionViewGroup>(items.Groups[1]);
            grid.ScrollIntoView(second, null);
            Dispatcher.UIThread.RunJobs();
            DataGridRowGroupHeader header = Assert.Single(HeadersShown(), header => header.DataContext == second);

            grid.ScrollIntoView(items[59], null);
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(HeadersShown());

            Heard heard = WhatIsHeard(row, () => grid.ScrollIntoView(second, null));
            Assert.Same(second, header.DataContext);
            Assert.Contains(header, HeadersShown());
            Assert.Contains(Path + "#expand:2", heard.Words);
            Assert.All(heard.Any, id => Assert.StartsWith(Path + "#expand:", id, StringComparison.Ordinal));
        });

        DataGridRowGroupHeader[] HeadersShown() =>
            [.. grid.GetVisualDescendants().OfType<DataGridRowGroupHeader>().Where(header => header.IsEffectivelyVisible)];
    }, CancellationToken.None);

    /// <summary>
    /// A grid that scrolls loads the rows it kept with other items, and the parts in them are numbered by their rows' new places,
    /// whether the cells keep them, so that nothing joins the property's row, or build them anew.
    /// </summary>
    [Theory]
    [MemberData(nameof(GridsOfBoxes))]
    public Task A_row_a_grid_loads_again_is_numbered_by_its_new_place(HostTheme theme, bool keepsItsBox) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        string[] items = [.. Enumerable.Range(0, 60).Select(number => $"{number}")];
        DataGrid grid = WithABoxInEachRow(items, keepsItsBox);

        ShownContent.WhileShown([HostEditors.Row(Path, grid)], _ =>
        {
            AssertNumberedInOrder(shown: "0");
            DataGridRow[] before = [.. grid.GetVisualDescendants().OfType<DataGridRow>()];

            grid.ScrollIntoView(items[59], null);
            Dispatcher.UIThread.RunJobs();
            AssertNumberedInOrder(shown: "59");
            Assert.NotEmpty(before.Intersect(grid.GetVisualDescendants().OfType<DataGridRow>().Where(row => row.IsVisible)));

            grid.ScrollIntoView(items[30], null);
            Dispatcher.UIThread.RunJobs();
            AssertNumberedInOrder(shown: "30");
        });

        // The grid's own bar is the first.
        void AssertNumberedInOrder(string shown)
        {
            TextBox[] boxes = HostEditors.Boxes(grid);
            Assert.Contains(shown, boxes.Select(box => box.Text));
            int first = int.Parse(boxes[0].Text!, CultureInfo.InvariantCulture);
            Assert.Equal(Enumerable.Range(0, boxes.Length).Select(at => $"{first + at} #vscroll{at + 2}"), HostEditors.Bars(grid));
            Assert.All(boxes.SelectMany(ThemeParts.ControlsIn), part => Assert.StartsWith("[", ShownContent.PeerName(part)));
        }
    }, CancellationToken.None);

    /// <summary>
    /// As an item goes, its grid hides the row it showed it in and keeps it, so that nothing leaves the property's row: the parts
    /// after it are numbered without it, and take nothing else.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task What_comes_after_a_row_a_grid_drops_is_numbered_without_it(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        ObservableCollection<string> items = ["a", "b", "c"];
        DataGrid grid = WithABoxInEachRow(items);
        Control row = HostEditors.Row(Path, grid);

        ShownContent.WhileShown([row], _ =>
        {
            Assert.Equal(["a #vscroll2", "b #vscroll3", "c #vscroll4"], HostEditors.Bars(grid));

            Assert.Empty(WhatIsHeard(row, () => items.RemoveAt(0)).Words);
            Assert.Equal(["b #vscroll2", "c #vscroll3"], HostEditors.Bars(grid));
            Assert.Equal(3, grid.GetVisualDescendants().OfType<DataGridRow>().Count());
        });
    }, CancellationToken.None);

    /// <summary>
    /// A row the grid kept so joins nothing either as the grid shows another item in it: its parts take the number of its new
    /// place, and those after it count it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_row_a_grid_kept_is_numbered_in_its_place_as_it_shows_another_item(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        ObservableCollection<string> items = ["a", "b", "c"];
        DataGrid grid = WithABoxInEachRow(items);

        ShownContent.WhileShown([HostEditors.Row(Path, grid)], _ =>
        {
            items.RemoveAt(0);
            Dispatcher.UIThread.RunJobs();

            items.Insert(1, "d");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["b #vscroll2", "d #vscroll3", "c #vscroll4"], HostEditors.Bars(grid));
            Assert.Equal(3, grid.GetVisualDescendants().OfType<DataGridRow>().Count());
        });
    }, CancellationToken.None);

    /// <summary>The same as a closed group goes, which no row goes with: the groups after it whose key is the same count without it.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task What_comes_after_a_group_a_grid_drops_is_numbered_without_it(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        ObservableCollection<InGroups> source = [new("one", "x"), new("two", "x"), new("three", "x")];
        DataGridCollectionView items = new(source)
        {
            GroupDescriptions = { new DataGridPathGroupDescription(nameof(InGroups.Outer)), new DataGridPathGroupDescription(nameof(InGroups.Inner)) },
        };
        DataGrid grid = new()
        {
            Height = 500, AutoGenerateColumns = false, ItemsSource = items,
            Columns = { new DataGridTextColumn { Header = "Outer", Binding = new Binding(nameof(InGroups.Outer)) } },
        };

        ShownContent.WhileShown([HostEditors.Row(Path, grid)], _ =>
        {
            DataGridCollectionViewGroup first = Assert.IsAssignableFrom<DataGridCollectionViewGroup>(items.Groups[0]);
            grid.CollapseRowGroup(Assert.IsAssignableFrom<DataGridCollectionViewGroup>(first.Items[0]), false);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["#expand:one", "#expand:x", "#expand:two", "#expand2:x", "#expand:three", "#expand3:x"], Expanders());

            source.RemoveAt(0);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["#expand:two", "#expand:x", "#expand:three", "#expand2:x"], Expanders());
        });

        string[] Expanders() =>
        [
            .. grid.GetVisualDescendants().OfType<DataGridRowGroupHeader>().Where(header => header.IsEffectivelyVisible).OrderBy(header => header.Bounds.Y)
                   .Select(header => Assert.Single(header.GetVisualDescendants().OfType<ToggleButton>()))
                   .Select(expander => HostEditors.After(AutomationProperties.GetAutomationId(expander))),
        ];
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // The row's data
    // -----------------------------------------------------------------------

    /// <summary>
    /// Data for another property gives each part in the row an id from that property's path, and data that is no property's, or
    /// none, takes the ids away and leaves the words.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Data_for_another_property_gives_each_part_an_id_from_its_path(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        NumericUpDown editor = new();
        Control row = HostEditors.Marked(HostEditors.Property(Path), editor);

        ShownContent.WhileShown([row], _ =>
        {
            ThemeParts.Part[] given = ThemeParts.InOrder(ThemeParts.In(row));
            Assert.Equal(theme == HostTheme.Semi ? 7 : 5, given.Length);

            Heard heard = WhatIsHeard(row, () => row.DataContext = HostEditors.Property("settings.other"));
            Assert.Equal(given.Select(part => part.Id), heard.Any);
            Assert.Equal(given.Select(part => part with { Id = part.Id!.Replace(Path, "settings.other", StringComparison.Ordinal) }), ThemeParts.InOrder(ThemeParts.In(row)));

            row.DataContext = "no property";
            Dispatcher.UIThread.RunJobs();
            AssertWordsAlone();

            row.DataContext = HostEditors.Property("");
            Dispatcher.UIThread.RunJobs();
            AssertWordsAlone();

            row.DataContext = HostEditors.Property(Path);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(given, ThemeParts.InOrder(ThemeParts.In(row)));

            void AssertWordsAlone() =>
                Assert.Equal(ThemeParts.InOrder(given.Select(part => part with { Id = null })), ThemeParts.InOrder(ThemeParts.In(row)));
        });
    }, CancellationToken.None);

    /// <summary>
    /// In a list that virtualizes its items and is scrolled until each container shows another property, each row's parts take
    /// their ids from the property it shows, whether the row is the package's, which the list builds for each, or the container
    /// itself, marked one by the host, which stays the row as its box is built anew.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_row_a_list_gives_another_property_takes_its_path(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        HostProperty[] properties = [.. Enumerable.Range(0, 100).Select(number => new HostProperty($"settings.{number}", () => new TextBox()))];
        ListBox packages = new()
        {
            Height = 200, ItemsSource = properties, ItemTemplate = new FuncDataTemplate<HostProperty>((_, _) => new PropertyEditorWrapper()),
        };
        ListBox hosts = new() { Height = 200, ItemsSource = properties, ItemTemplate = new FuncDataTemplate<HostProperty>((_, _) => new TextBox()) };
        hosts.ContainerPrepared += (_, e) => PropertyEditorWrapper.SetIsRow(e.Container, true);

        ShownContent.WhileShown([packages, hosts], _ =>
        {
            foreach (ListBox list in (ListBox[])[packages, hosts])
            {
                AssertEachFollowsItsProperty(list, shown: 0);
                Control[] before = [.. list.GetRealizedContainers()];

                list.ScrollIntoView(99);
                Dispatcher.UIThread.RunJobs();
                AssertEachFollowsItsProperty(list, shown: 99);
                Assert.NotEmpty(before.Intersect(list.GetRealizedContainers()));
            }
        });

        static void AssertEachFollowsItsProperty(ListBox list, int shown)
        {
            TextBox[] boxes = HostEditors.Boxes(list);
            Assert.Contains($"settings.{shown}", boxes.Select(PathOf));
            Assert.All(boxes, box => Assert.Equal($" {PathOf(box)}#vscroll", HostEditors.BarOf(box)));
        }

        static string PathOf(TextBox box) => Assert.IsType<HostProperty>(box.DataContext).Path;
    }, CancellationToken.None);

    /// <summary>A row with no window, where nothing is laid out, is given what it takes once it is in one, and what changed meanwhile.</summary>
    [Fact]
    public Task A_row_in_no_window_is_given_what_it_takes_once_it_is_in_one() => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Semi);
        TextBox box = new() { Text = "a" };
        Control row = HostEditors.Marked(HostEditors.Property(Path), box);
        Dispatcher.UIThread.RunJobs();

        ShownContent.WhileShown([row], _ =>
        {
            Assert.Equal("a #vscroll", HostEditors.BarOf(box));

            Panel above = Assert.IsAssignableFrom<Panel>(row.Parent);
            above.Children.Remove(row);
            row.DataContext = HostEditors.Property("settings.other");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("a #vscroll", HostEditors.BarOf(box));

            above.Children.Add(row);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("a settings.other#vscroll", HostEditors.BarOf(box));
        });
    }, CancellationToken.None);

    /// <summary>What comes to a row in no window gives the others no more than their new numbers once the row is in one again.</summary>
    [Fact]
    public Task What_comes_to_a_row_in_no_window_gives_the_others_their_numbers_alone() => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Semi);
        StackPanel editor = new() { Children = { new TextBox { Text = "a" }, new TextBox { Text = "b" } } };
        Control row = HostEditors.Marked(HostEditors.Property(Path), editor);

        ShownContent.WhileShown([row], _ =>
        {
            Panel above = Assert.IsAssignableFrom<Panel>(row.Parent);
            Heard heard = WhatIsHeard(row, () =>
            {
                above.Children.Remove(row);
                editor.Children.Insert(0, new TextBox { Text = "added" });
                Dispatcher.UIThread.RunJobs();
                above.Children.Add(row);
            });
            Assert.Equal(["added #vscroll", "a #vscroll2", "b #vscroll3"], HostEditors.Bars(row));
            Assert.NotEmpty(heard.Any);
            Assert.Empty(heard.Words);
        });
    }, CancellationToken.None);

    /// <summary>
    /// So is a button with Fluent's theme that the host puts in a box as the row leaves its window. One that
    /// <paramref name="comesFirst"/> would be given its number without a pass, but out of a window nothing finds Fluent's theme, by
    /// which it is told for Fluent's. One that comes after is in the row only once the row is in a window again.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task A_button_put_in_a_box_as_its_row_leaves_the_window_is_given_what_it_takes_once_it_is_in_one(bool comesFirst) => Session.Dispatch(() =>
    {
        Application application = HostEditors.Start(HostTheme.Fluent);
        Assert.True(application.TryFindResource("FluentTextBoxButton", out object? theme));
        Button button = new() { Theme = Assert.IsType<ControlTheme>(theme) };
        TextBox box = new() { Text = "a" };
        Control row = HostEditors.Marked(HostEditors.Property(Path), box);

        ShownContent.WhileShown([row], _ =>
        {
            Panel above = Assert.IsAssignableFrom<Panel>(row.Parent);
            Action[] both = [() => box.InnerRightContent = button, () => above.Children.Remove(row)];
            foreach (Action one in comesFirst ? both : both.Reverse())
            {
                one();
            }

            Assert.Equal(comesFirst, button.GetVisualAncestors().Contains(row));
            Dispatcher.UIThread.RunJobs();
            AssertHasNothingOfTheRow(button);

            above.Children.Add(row);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal((Path + "#clear", "[TipClearText]"), (AutomationProperties.GetAutomationId(button), ToolTip.GetTip(button)));
        });
    }, CancellationToken.None);

    /// <summary>
    /// Nothing the helper keeps outlives what a host is done with: a flyout it made for one opening and a control it took out,
    /// while the row they were in goes on showing, a flyout that closed as its row left the window, a control it took out of a row in
    /// no window, before the row had one or after, and a row whose window it closed; nor does what is kept for a control marked a row
    /// outlive the mark.
    /// </summary>
    /// <remarks>
    /// Each is made and let go in a method of its own, since a local of the test's would hold it. The control the test holds shows
    /// that the reading can find one alive.
    /// </remarks>
    [Fact]
    public Task What_a_host_is_done_with_is_held_by_nothing() => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Semi);
        Button opens = new() { Content = "Open" };
        StackPanel editor = new() { Children = { opens } };
        StackPanel waiting = new();
        Control inNoWindow = HostEditors.Marked(HostEditors.Property(Path), waiting);
        StackPanel closed = new();
        Control inNoWindowNow = HostEditors.Marked(HostEditors.Property(Path), closed);
        Button opensInWhatLeaves = new() { Content = "Open" };
        Control leaves = HostEditors.Marked(HostEditors.Property(Path), opensInWhatLeaves);
        Control noRowNow = HostEditors.Marked(HostEditors.Property(Path), new TextBox());

        ShownContent.WhileShown([HostEditors.Row(Path, editor), leaves, noRowNow], _ =>
        {
            List<Control> held = [];
            WeakReference kept = TakenOutOf(editor, held.Add);

            // The last of those in the first row has no part, so that nothing but its flyout's closing asks for a pass there.
            (string What, WeakReference One)[] left =
            [
                ("a flyout's content", OpenedAndClosedOn(opens, hasParts: true)),
                ("a control taken out", TakenOutOf(editor, static _ => { })),
                ("the content of a flyout with no part", OpenedAndClosedOn(opens, hasParts: false)),
                ("the content of a flyout that closed as its row left the window", OpenAsItsRowLeaves(leaves, opensInWhatLeaves)),
                ("a control taken out of a row in no window", RenamedAndTakenOutOf(waiting)),
                ("a box taken out of a row whose window closed", TakenOutOnceClosed(closed, inNoWindowNow)),
                ("a row whose window closed", ShownAndClosed()),
                ("what was kept for a control marked a row", MarkedARowNoMore(noRowNow)),
            ];

            for (int round = 0; round < 3; round++)
            {
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                Dispatcher.UIThread.RunJobs();
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }

            Assert.True(kept.IsAlive, "The control the test holds is read as collected, so the reading tells nothing.");
            Assert.Equal([], left.Where(one => one.One.IsAlive).Select(one => one.What));
            GC.KeepAlive(held);
            GC.KeepAlive((Control[])[inNoWindow, inNoWindowNow, leaves, noRowNow]);
        });
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // A calendar's days
    // -----------------------------------------------------------------------

    /// <summary>
    /// A calendar's day buttons, whose peers read a bare number, are named by their dates in the current culture's long form,
    /// alone and in what a date picker drops down, and by their new dates as the calendar shows another month, with no tooltip
    /// and no id, and are named no more once the row is one no more.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_calendar_s_days_are_named_by_their_dates(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        CultureInfo culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        try
        {
            Calendar alone = new() { DisplayDate = new DateTime(2026, 12, 15) };
            CalendarDatePicker picker = new() { DisplayDate = new DateTime(2026, 12, 15) };
            Control row = HostEditors.Marked(HostEditors.Property(Path), new StackPanel { Children = { alone, picker } });
            ShownContent.WhileShown([row], _ =>
            {
                AssertShowsDecemberAndThenJanuary(alone);

                picker.IsDropDownOpen = true;
                Dispatcher.UIThread.RunJobs();
                AssertShowsDecemberAndThenJanuary(Assert.Single(ThemeParts.Under(picker).OfType<Calendar>()));

                row.DataContext = HostEditors.Property("settings.other");
                Dispatcher.UIThread.RunJobs();
                AssertDaysAreNamed(alone, new DateTime(2027, 1, 15), "Freitag, 15. Januar 2027");

                PropertyEditorWrapper.SetIsRow(row, false);
                Dispatcher.UIThread.RunJobs();
                Assert.DoesNotContain(alone.GetVisualDescendants().OfType<CalendarDayButton>(), day => day.IsSet(AutomationProperties.NameProperty));
            });
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        static void AssertShowsDecemberAndThenJanuary(Calendar calendar)
        {
            AssertDaysAreNamed(calendar, new DateTime(2026, 12, 15), "Dienstag, 15. Dezember 2026");
            calendar.DisplayDate = new DateTime(2027, 1, 15);
            Dispatcher.UIThread.RunJobs();
            AssertDaysAreNamed(calendar, new DateTime(2027, 1, 15), "Freitag, 15. Januar 2027");
        }
    }, CancellationToken.None);

    /// <summary>
    /// As its row is given another property, a calendar's days are named in the culture there is then: at once while the calendar is
    /// shown, and as it is shown again where another tab was shown meanwhile.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_calendar_s_days_are_named_in_the_culture_of_then_as_their_row_is_given_another_property(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        CultureInfo culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        try
        {
            DateTime shown = new(2027, 1, 15);
            Calendar calendar = new() { DisplayDate = shown };
            TabControl tabs = new() { Items = { new TabItem { Header = "First", Content = calendar }, new TabItem { Header = "Second", Content = "Another" } } };
            Control row = HostEditors.Marked(HostEditors.Property(Path), tabs);
            ShownContent.WhileShown([row], _ =>
            {
                AssertDaysAreNamed(calendar, shown, "Freitag, 15. Januar 2027");

                GiveAnother("settings.other", "fr-FR");
                AssertDaysAreNamed(calendar, shown, "vendredi 15 janvier 2027");

                Show(tab: 1);
                GiveAnother(Path, "es-ES");
                Show(tab: 0);
                AssertDaysAreNamed(calendar, shown, "viernes, 15 de enero de 2027");
            });

            void GiveAnother(string path, string inCulture)
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(inCulture);
                row.DataContext = HostEditors.Property(path);
                Dispatcher.UIThread.RunJobs();
            }

            void Show(int tab)
            {
                tabs.SelectedIndex = tab;
                Dispatcher.UIThread.RunJobs();
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // What starts the helper
    // -----------------------------------------------------------------------

    /// <summary>The first wrapper built starts it, and marks itself a row.</summary>
    [Fact]
    public Task The_first_wrapper_built_starts_the_helper() =>
        AssertStarts(() => Assert.True(PropertyEditorWrapper.GetIsRow(new PropertyEditorWrapper())));

    /// <summary>The first control a host marks a row starts it.</summary>
    [Fact]
    public Task The_first_control_marked_a_row_starts_the_helper() =>
        AssertStarts(() => PropertyEditorWrapper.SetIsRow(new Border(), true));

    /// <summary>The file the six names were in starts it, as a host that includes it alone has it.</summary>
    [Fact]
    public Task The_names_file_built_starts_the_helper() =>
        AssertStarts(() => Application.Current!.Styles.Add(Palette.Include(NamesUri)));

    /// <summary>
    /// That <paramref name="first"/> starts the helper, which nothing has before it, and that the others that start it do no more
    /// after it: a part is given its name once.
    /// </summary>
    private static Task AssertStarts(Action first) => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Semi);
        EditorParts.ResetForTests();
        Assert.Equal([], NamesGivenToASpinnerOutsideAnyRow());

        first();
        Assert.Equal(["[LabelSpinnerIncrease]"], NamesGivenToASpinnerOutsideAnyRow());

        _ = new PropertyEditorWrapper();
        PropertyEditorWrapper.SetIsRow(new Border(), true);
        Application.Current!.Styles.Add(Palette.Include(NamesUri));
        Assert.Equal(["[LabelSpinnerIncrease]"], NamesGivenToASpinnerOutsideAnyRow());
    }, CancellationToken.None);

    /// <summary>Each name the button that raises a numeric box's value is given as the box is shown, in their order.</summary>
    private static object?[] NamesGivenToASpinnerOutsideAnyRow()
    {
        List<object?> names = [];
        using IDisposable heard = AutomationProperties.NameProperty.Changed.AddClassHandler<RepeatButton>((button, e) =>
        {
            if (button.Name == "PART_IncreaseButton")
            {
                names.Add(e.NewValue);
            }
        });
        ShownContent.WhileShown([new NumericUpDown()], _ => { });
        return [.. names];
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>
    /// A grid of one column that shows each of <paramref name="items"/> in a box, which its cell keeps as the grid shows another
    /// item in its row, or which is built anew for each.
    /// </summary>
    private static DataGrid WithABoxInEachRow(IEnumerable<string> items, bool keepsIt = true) => new()
    {
        Height = 250, AutoGenerateColumns = false, ItemsSource = items,
        Columns = { keepsIt ? new BoxColumn { Header = "Value" } : new DataGridTemplateColumn { Header = "Value", CellTemplate = new FuncDataTemplate<string>((_, _) => Box()) } },
    };

    private static TextBox Box() => new() { [!TextBox.TextProperty] = new Binding(".") };

    /// <summary>
    /// What a flyout made for one opening on <paramref name="opens"/> showed, once it is closed: a box whose parts were given what
    /// they take or, in a flyout whose template is the host's, a border, with no part in either.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference OpenedAndClosedOn(Control opens, bool hasParts)
    {
        Control inside = hasParts ? new TextBox { Text = "inside" } : new Border { Width = 10, Height = 10 };
        Flyout flyout = new() { Content = inside };
        if (!hasParts)
        {
            flyout.FlyoutPresenterTheme = new ControlTheme(typeof(FlyoutPresenter))
            {
                Setters =
                {
                    new Setter(
                        TemplatedControl.TemplateProperty,
                        new FuncControlTemplate<FlyoutPresenter>(static (presenter, _) => new ContentPresenter { Content = presenter.Content })),
                },
            };
        }

        flyout.ShowAt(opens);
        Dispatcher.UIThread.RunJobs();
        Control presenter = Assert.IsAssignableFrom<Control>(inside.FindAncestorOfType<FlyoutPresenter>());
        Assert.Equal(hasParts, ThemeParts.ControlsIn(presenter).Length > 0);

        flyout.Hide();
        Dispatcher.UIThread.RunJobs();
        return new WeakReference(inside);
    }

    /// <summary>
    /// What a flyout made for one opening on <paramref name="opens"/> showed, once <paramref name="row"/>, which holds that control,
    /// has left its window, which closes the flyout, and waits for another.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference OpenAsItsRowLeaves(Control row, Control opens)
    {
        TextBox inside = new();
        Flyout flyout = new() { Content = inside };
        flyout.ShowAt(opens);
        Dispatcher.UIThread.RunJobs();
        Assert.NotEmpty(IdsIn(inside));

        Assert.IsAssignableFrom<Panel>(row.Parent).Children.Remove(row);
        Dispatcher.UIThread.RunJobs();
        Assert.False(flyout.IsOpen);
        return new WeakReference(inside);
    }

    /// <summary>What the helper kept for <paramref name="row"/> while the host had it marked one.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference MarkedARowNoMore(Control row)
    {
        WeakReference kept = new(Assert.IsType<EditorRow>(row.GetValue(EditorParts.RowProperty)));
        PropertyEditorWrapper.SetIsRow(row, false);
        Dispatcher.UIThread.RunJobs();
        return kept;
    }

    /// <summary>
    /// A control put in <paramref name="editor"/>, its parts given what they take and a flyout opened on it, taken out again and
    /// handed to <paramref name="keep"/>.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference TakenOutOf(Panel editor, Action<Control> keep)
    {
        NumericUpDown control = new();
        editor.Children.Add(control);
        Dispatcher.UIThread.RunJobs();
        Assert.NotEmpty(IdsIn(control));
        _ = OpenedAndClosedOn(control, hasParts: true);

        editor.Children.Remove(control);
        Dispatcher.UIThread.RunJobs();
        keep(control);
        return new WeakReference(control);
    }

    /// <summary>
    /// An item put in <paramref name="editor"/>, whose row is in no window and so waits with what concerns it, given another header
    /// there and taken out again.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference RenamedAndTakenOutOf(Panel editor)
    {
        TreeViewItem item = new() { Header = "before" };
        editor.Children.Add(item);
        item.Header = "after";
        Dispatcher.UIThread.RunJobs();

        editor.Children.Remove(item);
        return new WeakReference(item);
    }

    /// <summary>
    /// A text box in <paramref name="editor"/>, its parts given what they take while <paramref name="row"/>, which holds the editor,
    /// was shown, taken out once the row's window is closed and its next pass waits for another.
    /// </summary>
    /// <remarks>
    /// ⚠ The row, which the test holds, leaves the closed window first, or it would hold the window. A border in a window's
    /// template keeps the visuals of the controls that were inside it as the window closed, and through them the controls
    /// (Avalonia 12.1.3 and 12.2.2, <c>Border</c>'s <c>_borderVisual</c>, which nothing clears), so the box would be held too.
    /// </remarks>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference TakenOutOnceClosed(Panel editor, Control row)
    {
        TextBox box = new();
        editor.Children.Add(box);
        ShownContent.WhileShown([row], _ => Assert.NotEmpty(IdsIn(box)));

        Assert.IsAssignableFrom<Panel>(row.Parent).Children.Remove(row);
        editor.Children.Remove(box);
        return new WeakReference(box);
    }

    /// <summary>A row shown in a window of its own, its parts given what they take, once the window is closed.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ShownAndClosed()
    {
        Control row = HostEditors.Marked(HostEditors.Property(Path), new CalendarDatePicker());
        ShownContent.WhileShown([row], _ => Assert.NotEmpty(IdsIn(row)));
        return new WeakReference(row);
    }

    /// <summary>The ids of the parts in <paramref name="shown"/>, in order.</summary>
    private static string[] IdsIn(Control shown) =>
        [.. ThemeParts.ControlsIn(shown).Select(AutomationProperties.GetAutomationId).OfType<string>().Order(StringComparer.Ordinal)];

    /// <summary>
    /// Asserts that each day <paramref name="calendar"/> shows, six weeks with the last of the month before and the first of the next
    /// among them, is named by its date in the culture of now, the one of <paramref name="shown"/> with <paramref name="name"/>.
    /// </summary>
    private static void AssertDaysAreNamed(Calendar calendar, DateTime shown, string name)
    {
        CalendarDayButton[] days = [.. calendar.GetVisualDescendants().OfType<CalendarDayButton>()];
        Assert.Equal(42, days.Length);
        Assert.Equal(name, ShownContent.PeerName(Assert.Single(days, day => Equals(day.DataContext, shown))));
        Assert.All(
            days,
            day => Assert.Equal(
                new ThemeParts.Part(null, Assert.IsType<DateTime>(day.DataContext).ToString("D", CultureInfo.CurrentCulture), null), ThemeParts.Read(day)));
    }

    private static void AssertHasNothingOfTheRow(Control left) =>
        Assert.Equal((null, null), (AutomationProperties.GetAutomationId(left), ToolTip.GetTip(left)));

    /// <summary>
    /// What the parts in <paramref name="shown"/> hear of their words and their ids while <paramref name="change"/> is made and
    /// all that follows from it has run.
    /// </summary>
    private static Heard WhatIsHeard(Control shown, Action change)
    {
        Dictionary<Control, string> parts = ThemeParts.ControlsIn(shown).ToDictionary(part => part, part => $"{AutomationProperties.GetAutomationId(part)}");
        Assert.NotEmpty(parts);
        HashSet<Control> words = [];
        HashSet<Control> any = [];
        foreach (Control part in parts.Keys)
        {
            part.PropertyChanged += OnPropertyChanged;
        }

        change();
        Dispatcher.UIThread.RunJobs();
        foreach (Control part in parts.Keys)
        {
            part.PropertyChanged -= OnPropertyChanged;
        }

        HashSet<Control> stayed = [.. ThemeParts.ControlsIn(shown)];
        return new Heard(Ids(words.Where(stayed.Contains)), Ids(any.Where(stayed.Contains)), Ids(parts.Keys.Except(stayed)));

        string[] Ids(IEnumerable<Control> heard) => [.. heard.Select(part => parts[part]).Order(StringComparer.Ordinal)];

        void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            bool word = e.Property == AutomationProperties.NameProperty || e.Property == ToolTip.TipProperty;
            if (word || e.Property == AutomationProperties.AutomationIdProperty)
            {
                any.Add((Control)sender!);
                if (word)
                {
                    words.Add((Control)sender!);
                }
            }
        }
    }

    /// <summary>
    /// The parts, by the ids they had, that stayed and heard a word of theirs change, those that stayed and heard a word or the
    /// id change, and those that left.
    /// </summary>
    private sealed record Heard(string[] Words, string[] Any, string[] Left);

    /// <summary>A list's panel that counts how often it is asked for the place of one of its items.</summary>
    private sealed class CountingPanel : VirtualizingStackPanel
    {
        internal int Asked { get; set; }

        protected override int IndexFromContainer(Control container)
        {
            Asked++;
            return base.IndexFromContainer(container);
        }
    }

    /// <summary>
    /// A column of the host's own, whose cells keep what they show as their row shows another item, as those of every column do
    /// but a template's.
    /// </summary>
    private sealed class BoxColumn : DataGridBoundColumn
    {
        protected override Control GenerateElement(DataGridCell cell, object dataItem) => Box();

        protected override Control GenerateEditingElementDirect(DataGridCell cell, object dataItem) => Box();

        protected override object PrepareCellForEdit(Control editingElement, RoutedEventArgs editingEventArgs) => string.Empty;
    }

    /// <summary>An item a grid puts in a group inside a group.</summary>
    private sealed record InGroups(string Outer, string Inner);
}
