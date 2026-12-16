using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Behaviors;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Themes;

/// <summary>
/// Each interactive part a theme's templates write in a property's row and in the JSON block, hidden or in a popup too, has
/// a name, an automation id built from its control's and a tooltip, in the host's words, but for a scroll bar and its parts
/// and a box that stands for its control, over which the control's own shows; a part of a host's own control keeps what its
/// theme gives it (<c>plans/00010</c>, decision 9).
/// </summary>
public sealed class ThemePartTests : IDisposable
{
    private const string Path = "settings.part";
    private const string Name = "part";
    private const string Description = "What it is for.";

    public ThemePartTests()
    {
        WrapperStrings.ResetForTesting();
    }

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    public static MatrixTheoryData<HostTheme, string> Editors => new([HostTheme.Semi, HostTheme.Fluent], EditorKinds.All);

    /// <summary>The editors that show a box inside another control, which has the focus and stands for it.</summary>
    public static MatrixTheoryData<HostTheme, string> EditorsWithAnInnerBox => new([HostTheme.Semi, HostTheme.Fluent], ["Number", "FreeFormEnum"]);

    /// <summary>Those with one a theme hides too, as it does the box of a combo box that takes its own values alone.</summary>
    public static MatrixTheoryData<HostTheme, string> EditorsThatHoldAnInnerBox =>
        new([HostTheme.Semi, HostTheme.Fluent], ["Number", "FreeFormEnum", "StrictEnum"]);

    /// <summary>The editors whose controls stay as a row takes another property, and which hold a part of a theme's.</summary>
    public static MatrixTheoryData<HostTheme, string> EditorsThatStay =>
        new([HostTheme.Semi, HostTheme.Fluent], ["String", "Path", "StrictEnum", "FreeFormEnum", "Number", "List"]);

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public void Dispose()
    {
        WrapperStrings.ResetForTesting();
    }

    // -----------------------------------------------------------------------
    // What each part has
    // -----------------------------------------------------------------------

    /// <summary>In a row of each kind of editor, an object's holding the row of a setting inside it.</summary>
    [Theory]
    [MemberData(nameof(Editors))]
    public Task Each_part_of_a_theme_s_in_a_row_has_its_name_its_tooltip_and_its_id(HostTheme theme, string kind) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        PropertyEditorWrapper row = Row(kind, Path);

        ShownContent.WhileShown([row], _ =>
        {
            ThemeParts.ShowEach(row);
            Assert.Equal(InOrder(ThemeParts.OfAnEditor(kind, Path, Name, theme)), InOrder(ThemeParts.In(row)));
        });
    }, CancellationToken.None);

    /// <summary>
    /// In the JSON block, whose own id is a constant, or the host's where the host gives it one. In a block whose id the
    /// host takes away no part has one, since a role alone would be the same in each such block.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_part_of_a_theme_s_in_the_JSON_block_has_its_name_and_its_id(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        JsonHighlightBlock block = new() { Json = "{ \"a\": 1 }", Height = 100 };

        ShownContent.WhileShown([block], _ =>
        {
            ThemeParts.ShowEach(block);
            Assert.Equal(InOrder(ThemeParts.OfAScrollingView("JsonHighlight")), InOrder(ThemeParts.In(block)));

            AutomationProperties.SetAutomationId(block, "backup");
            Assert.Equal(InOrder(ThemeParts.OfAScrollingView("backup")), InOrder(ThemeParts.In(block)));

            AutomationProperties.SetAutomationId(block, null);
            Assert.All(ThemeParts.In(block), part => Assert.Null(part.Id));
        });
    }, CancellationToken.None);

    /// <summary>
    /// A part takes the words there are as it is shown, as the rest of its row does: the host's, once the host has set
    /// them, though the theme's files were loaded before.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_part_takes_the_words_there_are_as_it_is_shown(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        StackPanel rows = new() { Children = { Row("Number", "settings.before") } };

        ShownContent.WhileShown([rows], _ =>
        {
            ThemeParts.ShowEach(rows);
            ThemeParts.Part[] before = ThemeParts.In(rows);
            Assert.Contains(new ThemeParts.Part("settings.before#increase", "Increase value", "Increase the value"), before);
            Assert.Contains(new ThemeParts.Part("settings.before#text#vscroll#up", "Line up", null), before);

            WrapperStrings.Resolver = ThemeParts.InBrackets;
            PropertyEditorWrapper after = Row("Number", Path);
            rows.Children.Add(after);
            Dispatcher.UIThread.RunJobs();
            ThemeParts.ShowEach(after);
            Assert.Equal(InOrder(ThemeParts.OfAnEditor("Number", Path, Name, theme)), InOrder(ThemeParts.In(after)));
        });
    }, CancellationToken.None);

    /// <summary>
    /// A row given another property keeps its editor's controls, whose parts take that property's path into their ids, and
    /// an inner box its name.
    /// </summary>
    [Theory]
    [MemberData(nameof(EditorsThatStay))]
    public Task A_part_follows_its_row_to_another_property(HostTheme theme, string kind) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        PropertyEditorWrapper row = Row(kind, Path);

        ShownContent.WhileShown([row], _ =>
        {
            ThemeParts.ShowEach(row);
            Control[] parts = ThemeParts.ControlsIn(row);

            row.DataContext = EditorKinds.Editor(kind, "settings.other", "Something else.");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(parts, ThemeParts.ControlsIn(row));
            Assert.Equal(InOrder(ThemeParts.OfAnEditor(kind, "settings.other", "other", theme)), InOrder(ThemeParts.In(row)));
        });
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // The tooltip a person sees
    // -----------------------------------------------------------------------

    /// <summary>
    /// Pointed at, the box inside a numeric box or an auto-complete box shows the control's own tooltip, the property's
    /// description, so it opens as the control's does, and it shows on a locked row too, where the box is disabled.
    /// </summary>
    [Theory]
    [MemberData(nameof(EditorsWithAnInnerBox))]
    public Task The_box_inside_an_input_shows_the_description_on_an_editable_row_and_on_a_locked_one(HostTheme theme, string kind) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            OpenTooltips.WithoutDelay(application);
            PropertyEditorWrapper editable = Row(kind, "settings.editable");
            PropertyEditorWrapper locked = new() { DataContext = EditorKinds.Editor(kind, "settings.locked", Description, locked: true) };

            ShownContent.WhileShown([editable, locked], window =>
            {
                Assert.Equal((true, false), (InnerBoxOf(editable).IsEffectivelyEnabled, InnerBoxOf(locked).IsEffectivelyEnabled));
                string control = kind == "Number" ? nameof(NumericUpDown) : nameof(AutoCompleteBox);
                foreach (PropertyEditorWrapper row in (PropertyEditorWrapper[])[editable, locked])
                {
                    Assert.Equal([$"{control}: {Description}"], OpenTooltips.At(window, DescriptionLinks.CentreOf(window, InnerBoxOf(row))));
                }
            });
        }, CancellationToken.None);

    /// <summary>
    /// The box is read with its control's help text, the property's description, as the row is given another property too. Of
    /// a property with none it is read with its placeholder, as it was before, and not with its own name again, which is what
    /// the control's tooltip says there.
    /// </summary>
    [Theory]
    [MemberData(nameof(EditorsThatHoldAnInnerBox))]
    public Task The_box_inside_an_input_is_read_with_its_control_s_help_text(HostTheme theme, string kind) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        PropertyEditorWrapper row = Row(kind, Path);

        ShownContent.WhileShown([row], _ =>
        {
            Control box = Assert.Single(ThemeParts.ControlsIn(row), part => AutomationProperties.GetAutomationId(part) == Path + "#text");
            Assert.Equal(Description, HelpOf(box));

            foreach ((string? description, string read) in ((string?, string)[])[("Something else.", "Something else."), (null, "(not set)")])
            {
                row.DataContext = EditorKinds.Editor(kind, "settings.other", description);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(read, HelpOf(box));
            }
        });

        static string? HelpOf(Control part) => ControlAutomationPeer.CreatePeerForElement(part).GetHelpText();
    }, CancellationToken.None);

    /// <summary>A scroll bar, which has no tooltip, shows that of the control it scrolls.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_scroll_bar_shows_the_tooltip_of_the_control_it_scrolls(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        OpenTooltips.WithoutDelay(application);
        JsonHighlightBlock block = new() { Json = string.Join('\n', Enumerable.Repeat("1,", 100)), Height = 200 };
        ToolTip.SetTip(block, "The backup's contents");

        ShownContent.WhileShown([block], window =>
        {
            ScrollBar bar = Assert.Single(ThemeParts.ControlsIn(block).OfType<ScrollBar>(), bar => bar.IsEffectivelyVisible);
            Assert.Equal(["JsonHighlightBlock: The backup's contents"], OpenTooltips.At(window, DescriptionLinks.CentreOf(window, bar)));
        });
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // What stays the host's
    // -----------------------------------------------------------------------

    /// <summary>
    /// Beside a row, a host's own controls of the same kinds keep their theme's parts: none has an id or a tooltip, nor
    /// any of the package's words.
    /// </summary>
    /// <remarks>
    /// The words are brackets round a key, so that one is told from a theme's own, which are the same in English. The two
    /// buttons of a numeric box are named wherever they are, by <c>Themes/AccessibilityNames.axaml</c>, whose words were
    /// read as it was loaded, before the host's were set.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_parts_of_a_host_s_own_controls_keep_what_their_theme_gives_them(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        string[] values = ["fast", "safe"];
        Control[] hosts =
        [
            new TextBox(),
            new NumericUpDown(),
            new ComboBox { IsEditable = true, ItemsSource = values },
            new AutoCompleteBox { ItemsSource = values, MinimumPrefixLength = 0, FilterMode = AutoCompleteFilterMode.None },
            new Expander { Header = "Advanced", Content = "The host's." },
            new ScrollViewer { Height = 60, Content = new Border { Width = 2000, Height = 2000 } },
        ];
        foreach (Control control in hosts)
        {
            AutomationProperties.SetAutomationId(control, "host");
            ToolTip.SetTip(control, "The host's own");
        }

        StackPanel below = new();
        ShownContent.WhileShown([Row("Number", Path), below], _ =>
        {
            WrapperStrings.Resolver = ThemeParts.InBrackets;
            below.Children.AddRange(hosts);
            Dispatcher.UIThread.RunJobs();

            foreach (Control control in hosts)
            {
                ThemeParts.ShowEach(control);
                ThemeParts.Part[] parts = ThemeParts.In(control);
                Assert.NotEmpty(parts);
                Assert.DoesNotContain(parts, part => part.Id is not null || part.Tip is not null || part.Name?.StartsWith('[') == true);
            }
        });
    }, CancellationToken.None);

    /// <summary>
    /// What a host's style gives a part, added after the include, replaces what the package gives it, and the parts of
    /// that part take the host's id.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_host_s_style_for_a_part_replaces_what_the_package_gives_it(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        application.Styles.AddRange(
        [
            Giving(
                selector => NumberInput(selector).Template().OfType<ButtonSpinner>().Template().OfType<RepeatButton>().Name("PART_IncreaseButton"),
                "more"),
            Giving(
                selector => NumberInput(selector).Template().OfType<TextBox>().Template().OfType<ScrollViewer>().Template().OfType<ScrollBar>().Class(":vertical"),
                "up-and-down"),
        ]);
        PropertyEditorWrapper row = Row("Number", Path);

        ShownContent.WhileShown([row], _ =>
        {
            ThemeParts.ShowEach(row);
            const string bar = Path + "#text#vscroll";
            ThemeParts.Part[] expected =
            [
                .. ThemeParts.OfAnEditor("Number", Path, Name, theme).Select(part => part.Id switch
                {
                    Path + "#increase" => new ThemeParts.Part("more", "The host's more", "The host's tooltip for more"),
                    bar => new ThemeParts.Part("up-and-down", "The host's up-and-down", "The host's tooltip for up-and-down"),
                    { } id when id.StartsWith(bar, StringComparison.Ordinal) => part with { Id = "up-and-down" + id[bar.Length..] },
                    var _ => part,
                }),
            ];
            Assert.Equal(InOrder(expected), InOrder(ThemeParts.In(row)));
        });

        static Selector NumberInput(Selector? selector) => selector.Class("PropertyEditor").Descendant().OfType<NumericUpDown>().Class("NumberInput");

        static Style Giving(Func<Selector?, Selector> part, string id) => new(part)
        {
            Setters =
            {
                new Setter(AutomationProperties.NameProperty, $"The host's {id}"),
                new Setter(ToolTip.TipProperty, $"The host's tooltip for {id}"),
                new Setter(AutomationProperties.AutomationIdProperty, id),
            },
        };
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // One id for each
    // -----------------------------------------------------------------------

    /// <summary>
    /// In a view of a row of each kind of editor, an enumeration's in both of its own, a JSON block and the menu of a grid
    /// that had none, with each part a theme hides, both bars of each view that scrolls and what each popup holds, no two
    /// controls have one id, and each control a person acts on has one.
    /// </summary>
    /// <remarks>
    /// Left out is the one of an enumeration's two inputs its row hides, which has the other's id and, as it is never
    /// measured, no parts. The menu is the package's and the grid is the host's, whose own parts are passed over, as are a
    /// theme's context menus, which are its own.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_id_is_one_control_s_in_a_view_of_several_rows(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.UseWithAGrid(Application.Current!, theme);
        DataGrid grid = new()
        {
            Height = 100,
            AutoGenerateColumns = false,
            ItemsSource = new[] { "a" },
            Columns = { new DataGridTextColumn { Header = "Name", Binding = new Binding(".") } },
        };
        CopyValue.SetIsEnabled(grid, true);
        Control[] views = [.. EditorKinds.All.Select(kind => Row(kind, $"settings.{kind}")), new JsonHighlightBlock { Json = "{ }", Height = 100 }];

        ShownContent.WhileShown([grid, .. views], _ =>
        {
            ContextMenu menu = Assert.IsType<ContextMenu>(grid.ContextMenu);
            menu.Open(grid);
            Dispatcher.UIThread.RunJobs();
            foreach (Control view in views.Append(menu))
            {
                ThemeParts.ShowEach(view);
            }

            Control[] shown =
            [
                .. views.Append(menu)
                        .SelectMany(ThemeParts.Under)
                        .Where(control => control.TemplatedParent is not null || control.IsEffectivelyVisible),
            ];
            int expected = EditorKinds.All.Sum(kind => ThemeParts.OfAnEditor(kind, Path, Name, theme).Length)
                           + ThemeParts.OfAScrollingView(Path).Length
                           + 2;
            Assert.Equal(expected, shown.Count(control => control.TemplatedParent is not null && ThemeParts.IsInteractive(control)));

            Assert.DoesNotContain(shown.Select(AutomationProperties.GetAutomationId).OfType<string>().CountBy(id => id), count => count.Value > 1);
            Assert.Empty(
                shown.Where(control => ThemeParts.IsInteractive(control) && string.IsNullOrEmpty(AutomationProperties.GetAutomationId(control)))
                     .Select(control => $"{control.GetType().Name} '{ShownContent.PeerName(control)}'"));
        });
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private static PropertyEditorWrapper Row(string kind, string path) => new() { DataContext = EditorKinds.Editor(kind, path, Description) };

    /// <summary>The parts by their ids, since the two themes write them in orders of their own.</summary>
    private static ThemeParts.Part[] InOrder(IEnumerable<ThemeParts.Part> parts) => [.. parts.OrderBy(part => part.Id, StringComparer.Ordinal)];

    private static TextBox InnerBoxOf(PropertyEditorWrapper row) =>
        Assert.Single(row.GetVisualDescendants().OfType<TextBox>(), box => box.Name == "PART_TextBox" && box.IsEffectivelyVisible);
}
