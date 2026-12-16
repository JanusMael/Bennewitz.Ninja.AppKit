using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Themes;

/// <summary>
/// In an editor of a host's own, each interactive part a theme writes has an id of its own as controls, items, columns,
/// rows and edits come and go: from the nearest id above it or the row's path, numbered by the place of the control it is
/// in, and, inside a tree's item, a grid's group or a table's column, by the text its header shows (<c>plans/00010</c>,
/// decision 9).
/// </summary>
public sealed class HostEditorIdTests : IDisposable
{
    private const string Path = HostEditors.Path;

    public HostEditorIdTests()
    {
        WrapperStrings.ResetForTesting();
    }

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public void Dispose()
    {
        WrapperStrings.ResetForTesting();
    }

    // -----------------------------------------------------------------------
    // By the place of the control
    // -----------------------------------------------------------------------

    /// <summary>
    /// Each box with no id of its own, or a blank one, numbers its parts by its place among them, whatever comes, goes or moves
    /// before it, one the host hides among them; and one the host gives an id takes its parts' ids from it, and is counted no more.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_part_is_numbered_by_its_control_s_place_as_controls_come_go_and_move(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        TextBox a = new() { Text = "a" };
        TextBox b = new() { Text = "b" };
        TextBox added = new() { Text = "added" };
        StackPanel editor = new() { Children = { a, b } };

        ShownContent.WhileShown([HostEditors.Row(Path, editor)], _ =>
        {
            Assert.Equal(["a #vscroll", "b #vscroll2"], HostEditors.Bars(editor));

            editor.Children.Insert(0, added);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["added #vscroll", "a #vscroll2", "b #vscroll3"], HostEditors.Bars(editor));

            editor.Children.Move(2, 0);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["b #vscroll", "added #vscroll2", "a #vscroll3"], HostEditors.Bars(editor));

            b.IsVisible = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("b #vscroll", HostEditors.BarOf(b));
            Assert.Equal(["added #vscroll2", "a #vscroll3"], HostEditors.Bars(editor));

            AutomationProperties.SetAutomationId(added, "mine");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["added mine#vscroll", "a #vscroll2"], HostEditors.Bars(editor));

            editor.Children.Remove(b);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["added mine#vscroll", "a #vscroll"], HostEditors.Bars(editor));

            foreach (string? none in (string?[])["", null])
            {
                AutomationProperties.SetAutomationId(added, none);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(["added #vscroll", "a #vscroll2"], HostEditors.Bars(editor));
            }
        });
    }, CancellationToken.None);

    /// <summary>
    /// A control the host hides from the first keeps its place for its own parts, though it has none until it is shown, so
    /// showing it moves no other's, a numeric box and a calendar among them, whose parts another control inside each writes;
    /// a bar is the part of a view its template writes, which counts from then on.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_control_the_host_hides_from_the_first_keeps_its_place(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        NumericUpDown hidden = new() { IsVisible = false };
        NumericUpDown shown = new();
        Calendar monthHidden = new() { IsVisible = false };
        Calendar monthShown = new();
        TextBox boxHidden = new() { Text = "hidden", IsVisible = false };
        TextBox boxShown = new() { Text = "shown" };
        StackPanel editor = new() { Children = { hidden, shown, monthHidden, monthShown, boxHidden, boxShown } };
        Control row = HostEditors.Row(Path, editor);

        ShownContent.WhileShown([row], _ =>
        {
            Assert.Empty(ButtonsOf(hidden));
            Assert.Equal(["#decrease2", "#increase2"], ButtonsOf(shown));
            Assert.Empty(ButtonsOf(monthHidden));
            Assert.Equal(["#header2", "#next2", "#previous2"], ButtonsOf(monthShown));
            Assert.Equal("shown #vscroll", HostEditors.BarOf(boxShown));

            hidden.IsVisible = true;
            monthHidden.IsVisible = true;
            boxHidden.IsVisible = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["#decrease", "#increase"], ButtonsOf(hidden));
            Assert.Equal(["#decrease2", "#increase2"], ButtonsOf(shown));
            Assert.Equal(["#header", "#next", "#previous"], ButtonsOf(monthHidden));
            Assert.Equal(["#header2", "#next2", "#previous2"], ButtonsOf(monthShown));
            Assert.Equal(["hidden #vscroll", "shown #vscroll2"], [HostEditors.BarOf(boxHidden), HostEditors.BarOf(boxShown)]);
        });

        static string[] ButtonsOf(Control control) =>
        [
            .. control.GetVisualDescendants().OfType<Button>()
                      .Where(part => part.Name is "PART_IncreaseButton" or "PART_DecreaseButton"
                                                or "PART_PreviousButton" or "PART_HeaderButton" or "PART_NextButton")
                      .Select(part => HostEditors.After(AutomationProperties.GetAutomationId(part))).Order(StringComparer.Ordinal),
        ];
    }, CancellationToken.None);

    /// <summary>
    /// A part's id begins with that of the nearest control above it that has one, though a theme's template writes that control
    /// between the part and the one it is a part of: here the spinner a numeric box writes, which a host's style gives an id.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_part_takes_the_id_of_the_nearest_control_above_it_one_a_theme_writes_among_them(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = HostEditors.Start(theme);
        application.Styles.Add(new Style(selector => selector.OfType<NumericUpDown>().Template().OfType<ButtonSpinner>())
        {
            Setters = { new Setter(AutomationProperties.AutomationIdProperty, "spinner") },
        });
        NumericUpDown number = new();

        ShownContent.WhileShown([HostEditors.Row(Path, number)], _ =>
            Assert.Equal(
                ["spinner#decrease", "spinner#increase", "spinner#text"],
                number.GetVisualDescendants().OfType<Control>().Where(part => part.Name is "PART_TextBox" or "PART_IncreaseButton" or "PART_DecreaseButton")
                      .Select(AutomationProperties.GetAutomationId).Order(StringComparer.Ordinal)));
    }, CancellationToken.None);

    /// <summary>
    /// A part the host gives an id of its own, here through a class of its control's, has the package's again once the host takes
    /// its own away, though the host's was there before the package gave any.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_part_whose_id_the_host_takes_away_has_the_package_s(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = HostEditors.Start(theme);
        application.Styles.Add(new Style(selector => selector.OfType<TextBox>().Class("hosts").Template().OfType<ScrollViewer>().Template().OfType<ScrollBar>())
        {
            Setters = { new Setter(AutomationProperties.AutomationIdProperty, "mine") },
        });
        TextBox box = new() { Text = "a", Classes = { "hosts" } };

        ShownContent.WhileShown([HostEditors.Row(Path, box)], _ =>
        {
            for (int time = 0; time < 2; time++)
            {
                Assert.Equal("a mine", HostEditors.BarOf(box));

                box.Classes.Remove("hosts");
                Dispatcher.UIThread.RunJobs();
                Assert.Equal("a #vscroll", HostEditors.BarOf(box));

                box.Classes.Add("hosts");
                Dispatcher.UIThread.RunJobs();
            }
        });
    }, CancellationToken.None);

    /// <summary>
    /// So does the button Fluent puts in a box as the box takes the focus, of which the row's last pass could know only its box: here
    /// what presents it, which a host's style gives an id.
    /// </summary>
    [Fact]
    public Task A_button_Fluent_puts_in_a_box_takes_the_id_between_the_two() => Session.Dispatch(() =>
    {
        Application application = HostEditors.Start(HostTheme.Fluent);
        application.Styles.Add(new Style(selector => selector.OfType<TextBox>().Template().OfType<ContentPresenter>())
        {
            Setters = { new Setter(AutomationProperties.AutomationIdProperty, "inner") },
        });
        TextBox box = new() { Text = "a", Classes = { "clearButton" } };

        ShownContent.WhileShown([HostEditors.Row(Path, box)], _ =>
        {
            Assert.True(box.Focus());
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("inner#clear", AutomationProperties.GetAutomationId(Assert.IsType<Button>(box.InnerRightContent)));
        });
    }, CancellationToken.None);

    /// <summary>
    /// Where the box's own template has a clear button too, the one of a host's that adds to Fluent's, each of the two has a number
    /// of its own.
    /// </summary>
    [Fact]
    public Task A_button_Fluent_puts_in_a_box_that_has_a_clear_button_is_numbered_after_that_one() => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Fluent);
        TextBox box = new() { Text = "a", Classes = { "clearButton" } };

        ShownContent.WhileShown([HostEditors.Row(Path, box)], _ =>
        {
            box.Template = new AfterAClearButton(Assert.IsAssignableFrom<IControlTemplate>(box.Template));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["#clear"], Clears());

            Assert.True(box.Focus());
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["#clear", "#clear2"], Clears());
        });

        string[] Clears() => [.. box.GetVisualDescendants().OfType<Button>().Select(button => HostEditors.After(AutomationProperties.GetAutomationId(button)))];
    }, CancellationToken.None);

    /// <summary>A part belongs to the nearest row above it, and what another row in an editor holds takes none of its numbers.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_part_belongs_to_the_nearest_row_above_it(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        TextBox inner = new() { Text = "inner" };
        StackPanel editor = new()
        {
            Children =
            {
                new TextBox { Text = "before" }, HostEditors.Marked(HostEditors.Property("settings.inner"), inner), new TextBox { Text = "after" },
            },
        };

        ShownContent.WhileShown([HostEditors.Row(Path, editor)], _ =>
            Assert.Equal(["before #vscroll", "inner settings.inner#vscroll", "after #vscroll2"], HostEditors.Bars(editor)));
    }, CancellationToken.None);

    /// <summary>
    /// Every standard control at once, beside a row of each of the package's editors, with each part a theme hides, both bars
    /// of each view and what each popup holds: each part has an id, and no two the same.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_id_is_one_part_s_in_a_view_with_an_editor_of_every_standard_control(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        StackPanel editor = new();
        editor.Children.AddRange(StandardControls.All.Select(StandardControls.Build));
        Control[] rows = [HostEditors.Row(Path, editor), .. EditorKinds.All.Select(kind => Packages(kind, $"settings.{kind}"))];

        ShownContent.WhileShown(rows, _ =>
        {
            foreach (Control row in rows)
            {
                StandardControls.ShowEach(row);
            }

            Dispatcher.UIThread.RunJobs();
            int expected = StandardControls.All.Sum(kind => StandardControls.PartsOf(kind, Path, theme).Length)
                           + EditorKinds.All.Sum(kind => ThemeParts.OfAnEditor(kind, Path, "", theme).Length);
            string[] ids = [.. rows.SelectMany(ThemeParts.ControlsIn).Select(AutomationProperties.GetAutomationId).OfType<string>()];
            Assert.Equal(expected, ids.Length);
            Assert.DoesNotContain(ids.CountBy(id => id), count => count.Value > 1);
        });

        static Control Packages(string kind, string path) => new PropertyEditorWrapper { DataContext = EditorKinds.Editor(kind, path, "What it is for.") };
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // In a grid and a list
    // -----------------------------------------------------------------------

    /// <summary>
    /// A grid shaped like ClaudeForge's hooks view, whose rows' details hold two boxes for each of an item's entries and whose
    /// cells are edited through templates: each part shown has an id and no two the same, numbered by their boxes' places, as a
    /// row's details are opened, an item is added before it, an entry is added and an edit is begun in each column.
    /// </summary>
    /// <remarks>
    /// Details a grid closes it keeps shown with no height, where a screen reader still meets them, so their parts are numbered as
    /// the others are.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_id_is_one_part_s_in_a_grid_with_details_and_editing_templates(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        ObservableCollection<Hook> hooks = [new("Edit", "Accept", "Host"), new("Bash", "Agent")];
        DataGrid grid = new()
        {
            Height = 600,
            AutoGenerateColumns = false,
            ItemsSource = hooks,
            RowDetailsVisibilityMode = DataGridRowDetailsVisibilityMode.VisibleWhenSelected,
            RowDetailsTemplate = new FuncDataTemplate<Hook>((hook, _) => new ItemsControl
            {
                ItemsSource = hook.Entries,
                ItemTemplate = new FuncDataTemplate<string>((entry, _) => new StackPanel
                {
                    Children = { new TextBox { Text = entry }, new TextBox { Text = $"{entry}'s value" } },
                }),
            }),
            Columns =
            {
                new DataGridTemplateColumn
                {
                    Header = "Matcher",
                    CellTemplate = new FuncDataTemplate<Hook>((hook, _) => new TextBlock { Text = hook.Matcher }),
                    CellEditingTemplate = new FuncDataTemplate<Hook>((hook, _) => new TextBox { Text = hook.Matcher }),
                },
                new DataGridTemplateColumn
                {
                    Header = "Timeout",
                    CellTemplate = new FuncDataTemplate<Hook>((hook, _) => new TextBlock { Text = $"{hook.Timeout}" }),
                    CellEditingTemplate = new FuncDataTemplate<Hook>((hook, _) => new NumericUpDown { Value = hook.Timeout }),
                },
            },
        };
        Control row = HostEditors.Row(Path, grid);

        ShownContent.WhileShown([row], _ =>
        {
            AssertShown([], "#hscroll", "#vscroll");

            grid.SelectedItem = hooks[1];
            Dispatcher.UIThread.RunJobs();
            AssertShown(["Agent #vscroll2", "Agent's value #vscroll3"], "#hscroll", "#vscroll");

            grid.SelectedItem = hooks[0];
            Dispatcher.UIThread.RunJobs();
            AssertShown(
                ["Accept #vscroll2", "Accept's value #vscroll3", "Host #vscroll4", "Host's value #vscroll5", "Agent #vscroll6", "Agent's value #vscroll7"],
                "#hscroll", "#vscroll");

            hooks.Insert(0, new Hook("Read", "Cookie"));
            hooks[1].Entries.Insert(0, "First");
            Dispatcher.UIThread.RunJobs();
            AssertShown(
                [
                    "First #vscroll2", "First's value #vscroll3", "Accept #vscroll4", "Accept's value #vscroll5", "Host #vscroll6",
                    "Host's value #vscroll7", "Agent #vscroll8", "Agent's value #vscroll9",
                ],
                "#hscroll", "#vscroll");

            hooks[1].Entries.Clear();
            grid.CurrentColumn = grid.Columns[0];
            Assert.True(grid.BeginEdit());
            Dispatcher.UIThread.RunJobs();
            AssertShown(["Edit #vscroll2", "Agent #vscroll3", "Agent's value #vscroll4"], "#hscroll", "#vscroll");

            Assert.True(grid.CancelEdit());
            grid.CurrentColumn = grid.Columns[1];
            Assert.True(grid.BeginEdit());
            Dispatcher.UIThread.RunJobs();
            AssertShown(
                [$"{hooks[1].Timeout} #text#vscroll", "Agent #vscroll2", "Agent's value #vscroll3"],
                "#hscroll", "#vscroll", "#text", "#increase", "#decrease");
        });

        // The vertical bar of each box and each part beside the boxes', by their ids; and of all the parts, each box's other bar
        // and Semi's two buttons in it among them, that each has an id and no two the same. A row the grid keeps for later is
        // hidden, and nowhere.
        void AssertShown(string[] bars, params string[] beside)
        {
            Assert.Equal(bars, HostEditors.Bars(grid));
            string?[] ids =
            [
                .. ThemeParts.ControlsIn(row).Where(part => part.GetVisualAncestors().OfType<DataGridRow>().All(kept => kept.IsVisible))
                             .Select(AutomationProperties.GetAutomationId),
            ];
            Assert.All(beside, role => Assert.Contains(Path + role, ids));
            Assert.Equal(beside.Length + (bars.Length * (theme == HostTheme.Semi ? 4 : 2)), ids.Length);
            Assert.Equal(ids.Length, ids.OfType<string>().Distinct().Count());
        }
    }, CancellationToken.None);

    /// <summary>
    /// The boxes a list's items hold, each with an id the host binds to its item, keep their parts' ids as items before them are
    /// added and removed and as the list scrolls and gives a container another item.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_part_under_an_id_the_host_binds_to_its_item_keeps_its_id(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        ObservableCollection<string> items = [.. Enumerable.Range(0, 100).Select(number => $"item-{number}")];
        ListBox list = new()
        {
            Height = 200,
            ItemsSource = items,
            ItemTemplate = new FuncDataTemplate<string>(
                (_, _) => new TextBox { [!TextBox.TextProperty] = new Binding("."), [!AutomationProperties.AutomationIdProperty] = new Binding(".") }),
        };

        ShownContent.WhileShown([HostEditors.Row(Path, list)], _ =>
        {
            Assert.InRange(AssertEachKeepsItsOwn(list, "item-0"), 2, 50);

            items.Insert(0, "added");
            Dispatcher.UIThread.RunJobs();
            AssertEachKeepsItsOwn(list, "added", "item-0");

            items.RemoveAt(1);
            Dispatcher.UIThread.RunJobs();
            AssertEachKeepsItsOwn(list, "added", "item-1");

            Control[] before = [.. list.GetRealizedContainers()];
            list.ScrollIntoView(items.Count - 1);
            Dispatcher.UIThread.RunJobs();
            AssertEachKeepsItsOwn(list, "item-99");
            Assert.NotEmpty(before.Intersect(list.GetRealizedContainers()));
        });
    }, CancellationToken.None);

    /// <summary>
    /// So do the boxes in the details of a grid's rows, as ClaudeForge's hooks view has them, each with an id bound to its entry: as
    /// entries and items before them are added and removed, and as the grid scrolls and gives a row another item.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_part_under_an_id_the_host_binds_to_an_entry_in_a_row_s_details_keeps_its_id(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        ObservableCollection<Hook> hooks = [.. Enumerable.Range(0, 40).Select(number => new Hook($"hook-{number}", $"entry-{number}a", $"entry-{number}b"))];
        DataGrid grid = new()
        {
            Height = 400,
            AutoGenerateColumns = false,
            ItemsSource = hooks,
            RowDetailsVisibilityMode = DataGridRowDetailsVisibilityMode.Visible,
            RowDetailsTemplate = new FuncDataTemplate<Hook>((_, _) => new ItemsControl
            {
                [!ItemsControl.ItemsSourceProperty] = new Binding(nameof(Hook.Entries)),
                ItemTemplate = new FuncDataTemplate<string>(
                    (_, _) => new TextBox { [!TextBox.TextProperty] = new Binding("."), [!AutomationProperties.AutomationIdProperty] = new Binding(".") }),
            }),
            Columns = { new DataGridTextColumn { Header = "Matcher", Binding = new Binding(nameof(Hook.Matcher)) } },
        };

        ShownContent.WhileShown([HostEditors.Row(Path, grid)], _ =>
        {
            Assert.InRange(AssertEachKeepsItsOwn(grid, "entry-0a", "entry-0b", "entry-1a"), 4, 40);

            hooks.Insert(0, new Hook("added", "first", "second"));
            hooks[1].Entries.Insert(0, "before");
            Dispatcher.UIThread.RunJobs();
            AssertEachKeepsItsOwn(grid, "first", "second", "before", "entry-0a");

            hooks.RemoveAt(0);
            hooks[0].Entries.RemoveAt(1);
            Dispatcher.UIThread.RunJobs();
            AssertEachKeepsItsOwn(grid, "before", "entry-0b", "entry-1a");

            DataGridRow[] before = [.. grid.GetVisualDescendants().OfType<DataGridRow>()];
            grid.ScrollIntoView(hooks[^1], null);
            Dispatcher.UIThread.RunJobs();
            AssertEachKeepsItsOwn(grid, "entry-39a", "entry-39b");
            Assert.NotEmpty(before.Intersect(grid.GetVisualDescendants().OfType<DataGridRow>().Where(row => row.IsVisible)));
        });
    }, CancellationToken.None);

    /// <summary>The cells of a grid count in the order of its columns, wherever a person drags one.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_column_a_person_drags_moves_no_number(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        DataGrid grid = new() { Height = 200, AutoGenerateColumns = false, ItemsSource = new[] { "1", "2" }, Columns = { Boxed("left"), Boxed("right") } };

        ShownContent.WhileShown([HostEditors.Row(Path, grid)], _ =>
        {
            string[] expected = ["left 1 #vscroll2", "right 1 #vscroll3", "left 2 #vscroll4", "right 2 #vscroll5"];
            Assert.Equal(expected, HostEditors.Bars(grid));

            grid.Columns[1].DisplayIndex = 0;
            Dispatcher.UIThread.RunJobs();
            TextBox[] boxes = HostEditors.Boxes(grid);
            Assert.True(boxes[1].TranslatePoint(default, grid)!.Value.X < boxes[0].TranslatePoint(default, grid)!.Value.X);
            Assert.Equal(expected, HostEditors.Bars(grid));
        });

        static DataGridTemplateColumn Boxed(string column) =>
            new() { Header = column, CellTemplate = new FuncDataTemplate<string>((item, _) => new TextBox { Text = $"{column} {item}" }) };
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Inside an item, by its header
    // -----------------------------------------------------------------------

    /// <summary>
    /// A tree item's chevron takes its header's text, which the ids hold whatever items come and go before it; the second of two
    /// alike is numbered, and takes the first's once that is gone; and a run of white space, a line break in it, is one space.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_tree_item_s_chevron_takes_its_header(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        TreeViewItem models = Node("Models", Node("One"), Node("Two\r\n  words"));
        TreeViewItem agents = Node("Agents", Node("One"), Node("Three"));
        TreeView tree = new() { Items = { models, agents } };

        ShownContent.WhileShown([HostEditors.Row(Path, tree)], _ =>
        {
            Assert.Equal(["#expand:Models", "#expand:One", "#expand:Two words", "#expand:Agents", "#expand2:One", "#expand:Three"], Chevrons(tree));

            tree.Items.Insert(0, Node("First"));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(
                ["#expand:First", "#expand:Models", "#expand:One", "#expand:Two words", "#expand:Agents", "#expand2:One", "#expand:Three"],
                Chevrons(tree));

            tree.Items.Remove(models);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["#expand:First", "#expand:Agents", "#expand:One", "#expand:Three"], Chevrons(tree));

            agents.Header = "Renamed";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["#expand:First", "#expand:Renamed", "#expand:One", "#expand:Three"], Chevrons(tree));
        });
    }, CancellationToken.None);

    /// <summary>
    /// An item whose header shows no text is numbered by its place among those that show none, which one hidden from the first,
    /// whose text no template has shown yet, is not.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task An_item_whose_header_shows_no_text_is_numbered_by_its_place(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        TreeViewItem wordless = Node(new Border { Width = 10, Height = 10 });
        StackPanel showsNone = new()
        {
            Children =
            {
                new TextBlock { Text = "hidden", IsVisible = false }, new Border { IsVisible = false, Child = new TextBlock { Text = "in what is hidden" } },
                new TextBlock { Text = " " },
            },
        };
        TreeViewItem hidden = Node(new Border());
        hidden.IsVisible = false;
        TreeView tree = new() { Items = { hidden, wordless, Node("Named"), Node(showsNone) } };

        ShownContent.WhileShown([HostEditors.Row(Path, tree)], _ =>
        {
            Assert.Equal(["#expand:", "#expand:Named", "#expand2:"], Chevrons(tree));

            tree.Items.Remove(wordless);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["#expand:Named", "#expand:"], Chevrons(tree));
        });
    }, CancellationToken.None);

    /// <summary>
    /// In a tree bound to a host's data through a template, a chevron takes the first text its item's header presents, in a
    /// block of text or in runs, and its new text as the item is renamed, though it raises nothing else.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_templated_tree_item_s_chevron_takes_the_first_text_its_header_presents_and_follows_it(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        Named first = new("First", new Named("Inside"));
        Named second = new("Second");
        TreeView tree = new()
        {
            ItemsSource = new[] { first, second },
            ItemTemplate = new FuncTreeDataTemplate<Named>(
                (_, _) => new StackPanel
                {
                    Children =
                    {
                        new PathIcon(),
                        new TextBlock { Inlines = [new Run("The "), new Run { [!Run.TextProperty] = new Binding(nameof(Named.Name)) }] },
                        new TextBlock { Text = "beside it" },
                    },
                },
                static node => node.Inside),
        };

        ShownContent.WhileShown([HostEditors.Row(Path, tree)], _ =>
        {
            Assert.IsType<TreeViewItem>(tree.ContainerFromIndex(0)).IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["#expand:The First", "#expand:The Inside", "#expand:The Second"], Chevrons(tree));

            first.Name = "Renamed";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["#expand:The Renamed", "#expand:The Inside", "#expand:The Second"], Chevrons(tree));
        });
    }, CancellationToken.None);

    /// <summary>
    /// A header's words are followed wherever in its block of text they change: in a run inside a span, in what is added to one
    /// and taken from it, in spans and collections put in their place or in the place of none, in the block's own text, and in
    /// which block is the first to show any; and so are they as a block comes before the first and goes again.
    /// </summary>
    [Fact]
    public Task A_chevron_follows_its_header_s_words_wherever_in_its_text_they_change() => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Semi);
        Run run = new("one");
        Span span = new() { Inlines = { run } };
        TextBlock block = new() { Inlines = [span] };
        TextBlock beside = new() { Text = "beside it" };
        StackPanel header = new() { Children = { block, beside } };
        TreeView tree = new() { Items = { Node(header) } };

        ShownContent.WhileShown([HostEditors.Row(Path, tree)], _ =>
        {
            Assert.Equal(["#expand:one"], Chevrons(tree));

            AssertTakes("two", () => run.Text = "two");
            AssertTakes("two three", () => span.Inlines.Add(new Run(" three")));
            AssertTakes(" three", () => span.Inlines.Remove(run));
            run.Text = "gone";
            AssertTakes("four", () => span.Inlines = [run = new Run("four")]);
            AssertTakes("five", () => run.Text = "five");
            AssertTakes("six", () => block.Inlines = [run = new Run("six")]);
            AssertTakes("seven", () => run.Text = "seven");
            AssertTakes("beside it", () => block.Inlines = null);
            AssertTakes("eight", () => block.Inlines = [run = new Run("eight")]);
            AssertTakes("beside it", () => run.Text = " ");
            AssertTakes("nine", () => run.Text = "nine");
            AssertTakes("beside it", () => block.IsVisible = false);
            AssertTakes("ten", () => beside.Text = "ten");
            AssertTakes("nine", () => block.IsVisible = true);
            AssertTakes("eleven", () => header.Children.Insert(0, new TextBlock { Text = "eleven" }));
            AssertTakes("nine", () => header.Children.RemoveAt(0));
        });

        void AssertTakes(string words, Action change)
        {
            change();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal([$"#expand:{words}"], Chevrons(tree));
        }
    }, CancellationToken.None);

    /// <summary>
    /// A grid's group's expander, with the words a tree's chevron has, takes the group's key, blank as the first one's is here or
    /// not, and neither the property grouped by nor the count that the host has the header show on either side of it. It does as
    /// the grid scrolls and gives a header it kept another group.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_grid_s_group_s_expander_takes_its_key_as_its_header_is_used_again(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme).Styles.Add(new Style(selector => selector.OfType<DataGridRowGroupHeader>())
        {
            Setters = { new Setter(DataGridRowGroupHeader.IsPropertyNameVisibleProperty, true), new Setter(DataGridRowGroupHeader.IsItemCountVisibleProperty, true) },
        });
        DataGridCollectionView items = new(Enumerable.Range(0, 60).Select(number => new Grouped(number < 2 ? "" : $"Kind {number / 2}", $"Item {number}")).ToArray())
        {
            GroupDescriptions = { new DataGridPathGroupDescription(nameof(Grouped.Kind)) },
        };
        DataGrid grid = new()
        {
            Height = 300, AutoGenerateColumns = false, ItemsSource = items, Columns = { new DataGridTextColumn { Header = "Name", Binding = new Binding(nameof(Grouped.Name)) } },
        };

        ShownContent.WhileShown([HostEditors.Row(Path, grid)], _ =>
        {
            DataGridRowGroupHeader[] before = AssertEachTakesItsKey("");
            Assert.Equal(["Kind:", "(2 Items)"], before[0].GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsVisible && text.Text is { Length: > 0 }).Select(text => text.Text));
            grid.ScrollIntoView(items[59], null);
            Dispatcher.UIThread.RunJobs();
            Assert.NotEmpty(before.Intersect(AssertEachTakesItsKey("Kind 29")));

            // The first item's row comes to the top, its group's header above it.
            grid.ScrollIntoView(items[0], null);
            Dispatcher.UIThread.RunJobs();
            AssertEachTakesItsKey("Kind 1");
        });

        DataGridRowGroupHeader[] AssertEachTakesItsKey(string shown)
        {
            DataGridRowGroupHeader[] headers = [.. grid.GetVisualDescendants().OfType<DataGridRowGroupHeader>().Where(header => header.IsEffectivelyVisible)];
            Assert.Contains(shown, headers.Select(KeyOf));
            Assert.All(
                headers,
                header => Assert.Equal(
                    new ThemeParts.Part($"{Path}#expand:{KeyOf(header)}", "[LabelExpandCollapse]", "[TipExpandCollapse]"),
                    ThemeParts.Read(Assert.Single(header.GetVisualDescendants().OfType<ToggleButton>()))));
            return headers;
        }

        static string KeyOf(DataGridRowGroupHeader header) => $"{Assert.IsAssignableFrom<DataGridCollectionViewGroup>(header.DataContext).Key}";
    }, CancellationToken.None);

    /// <summary>
    /// A grid's group's expander takes its header's new text as that changes in place, which the grid raises nothing for: here what a
    /// theme of the host's shows of a key that is renamed.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_grid_s_group_s_expander_follows_its_header_s_text(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = HostEditors.Start(theme);
        Named key = new("First");
        DataGrid grid = new()
        {
            Height = 300, AutoGenerateColumns = false, Columns = { new DataGridTextColumn { Header = "Name", Binding = new Binding(".") } },
            ItemsSource = new DataGridCollectionView(new[] { "a", "b" }) { GroupDescriptions = { new Into(key) } },
            RowGroupTheme = new ControlTheme(typeof(DataGridRowGroupHeader))
            {
                Setters =
                {
                    new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<DataGridRowGroupHeader>(static (_, scope) => new StackPanel
                    {
                        Children =
                        {
                            new ToggleButton { Name = "PART_ExpanderButton" }.RegisterInNameScope(scope),
                            new TextBlock { [!TextBlock.TextProperty] = new Binding("Key.Name") },
                        },
                    })),
                },
            },
        };

        ShownContent.WhileShown([HostEditors.Row(Path, grid)], _ =>
        {
            ToggleButton expander = Assert.Single(grid.GetVisualDescendants().OfType<ToggleButton>(), part => part.Name == "PART_ExpanderButton");
            Assert.Equal(Path + "#expand:First", AutomationProperties.GetAutomationId(expander));

            key.Name = "Renamed";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Path + "#expand:Renamed", AutomationProperties.GetAutomationId(expander));
        });
    }, CancellationToken.None);

    /// <summary>
    /// A table's column's grip takes the column's header, as columns before it are added and removed and as the header changes,
    /// the second of two alike numbered.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_table_s_column_s_grip_takes_its_header(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        TableViewColumn size = Column("Size");
        TableView table = new() { Height = 120, ItemsSource = new[] { "a" }, Columns = [Column("Name"), size, Column("Name")] };

        ShownContent.WhileShown([HostEditors.Row(Path, table)], _ =>
        {
            Assert.Equal(["#resize:Name", "#resize:Size", "#resize2:Name"], Grips(table));

            table.Columns!.Insert(0, Column("Kind"));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["#resize:Kind", "#resize:Name", "#resize:Size", "#resize2:Name"], Grips(table));

            table.Columns.RemoveAt(1);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["#resize:Kind", "#resize:Size", "#resize:Name"], Grips(table));

            size.Header = "Size  on\ndisk";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["#resize:Kind", "#resize:Size on disk", "#resize:Name"], Grips(table));

            TextBlock text = new() { Text = "Weight" };
            size.Header = text;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["#resize:Kind", "#resize:Weight", "#resize:Name"], Grips(table));

            text.Text = "Mass";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["#resize:Kind", "#resize:Mass", "#resize:Name"], Grips(table));
        });

        static TableViewColumn Column(string header) => new() { Header = header, Binding = new Binding("."), Width = new GridLength(100) };
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>
    /// That each box <paramref name="view"/> shows, whose id the host binds to the text it shows, has that id in its parts', and that
    /// <paramref name="shown"/> are among the texts; and how many boxes it shows.
    /// </summary>
    private static int AssertEachKeepsItsOwn(Control view, params string[] shown)
    {
        TextBox[] boxes = HostEditors.Boxes(view);
        Assert.All(boxes, box => Assert.Equal($"{box.Text} {box.Text}#vscroll", HostEditors.BarOf(box)));
        Assert.All(shown, text => Assert.Contains(text, boxes.Select(box => box.Text)));
        return boxes.Length;
    }

    private static string[] Chevrons(TreeView tree) =>
    [
        .. tree.GetVisualDescendants().OfType<ToggleButton>().Where(part => part.Name == "PART_ExpandCollapseChevron")
               .Select(part => HostEditors.After(AutomationProperties.GetAutomationId(part))),
    ];

    private static string[] Grips(TableView table) =>
    [
        .. table.GetVisualDescendants().OfType<TableViewColumnHeader>().SelectMany(header => header.GetVisualDescendants().OfType<Thumb>())
                .Select(part => HostEditors.After(AutomationProperties.GetAutomationId(part))),
    ];

    private static TreeViewItem Node(object header, params TreeViewItem[] inside)
    {
        TreeViewItem item = new() { Header = header, IsExpanded = true };
        foreach (TreeViewItem child in inside)
        {
            item.Items.Add(child);
        }

        return item;
    }

    /// <summary>A text box's own template after a clear button of the host's, under the name a theme's own has.</summary>
    private sealed class AfterAClearButton(IControlTemplate template) : IControlTemplate
    {
        public TemplateResult<Control>? Build(TemplatedControl control)
        {
            (Control built, INameScope scope) = template.Build(control) ?? throw new InvalidOperationException("The template built nothing.");
            return new TemplateResult<Control>(new StackPanel { Children = { new Button { Name = "PART_ClearButton" }, built } }, scope);
        }
    }

    /// <summary>An item of a host's hooks grid: what it matches, how long it may take, and entries of its own.</summary>
    private sealed class Hook(string matcher, params string[] entries)
    {
        public string Matcher { get; } = matcher;

        public decimal? Timeout { get; } = 30;

        public ObservableCollection<string> Entries { get; } = [.. entries];
    }

    private sealed record Grouped(string Kind, string Name);

    /// <summary>Puts every item of a grid in the one group whose key is <paramref name="key"/>.</summary>
    private sealed class Into(object key) : DataGridGroupDescription
    {
        public override object GroupKeyFromItem(object item, int level, System.Globalization.CultureInfo culture) => key;
    }

    /// <summary>A node of a host's tree, or a key its grid is grouped by, which a person renames.</summary>
    private sealed class Named(string name, params Named[] inside) : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public string Name
        {
            get => name;
            set
            {
                name = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
            }
        }

        public Named[] Inside { get; } = inside;
    }
}
