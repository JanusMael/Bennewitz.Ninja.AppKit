using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Behaviors;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Behaviors;

/// <summary>
/// <c>CopyValue</c>: the menu item it adds to a host's grid, alone in a menu of its own or after the host's items; the
/// item's words, its tooltip and its id, which follows the grid's, and those of the buttons by which that menu scrolls
/// (<c>plans/00010</c>, decision 9); that the grid's own parts stay as they were; and that a press of the item copies the
/// cell that was right-clicked.
/// </summary>
/// <remarks>
/// The host's words are the process's, so each test starts with none and <see cref="Dispose"/> takes them away again. The
/// clipboard is the headless platform's, one for every window, which nothing outside the tests reads: a test that finds
/// nothing on it has emptied it first.
/// </remarks>
public sealed class CopyValueTests : IDisposable
{
    public CopyValueTests()
    {
        WrapperStrings.ResetForTesting();
    }

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    public static MatrixTheoryData<HostTheme, bool> ThemesAndWhetherByKeyboard =>
        new([HostTheme.Semi, HostTheme.Fluent], [false, true]);

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public void Dispose()
    {
        WrapperStrings.ResetForTesting();
    }

    // -----------------------------------------------------------------------
    // Where the item goes
    // -----------------------------------------------------------------------

    /// <summary>A grid with no menu gets one, which holds the item alone, once however often the grid is loaded.</summary>
    [Fact]
    public Task A_grid_with_no_menu_gets_one_that_holds_the_item_alone_however_often_it_is_loaded() => Session.Dispatch(() =>
    {
        DataGrid grid = GridOf();
        Assert.Null(grid.ContextMenu);

        Panel around = new() { Children = { grid } };
        ShownContent.WhileShown([around], _ =>
        {
            MenuItem item = Assert.IsType<MenuItem>(Assert.Single(ItemsOf(grid)));

            around.Children.Clear();
            CopyValue.SetIsEnabled(grid, false);
            CopyValue.SetIsEnabled(grid, true);
            Dispatcher.UIThread.RunJobs();
            around.Children.Add(grid);
            Dispatcher.UIThread.RunJobs();

            Assert.True(grid.IsLoaded);
            Assert.Same(item, Assert.Single(ItemsOf(grid)));
        });
    }, CancellationToken.None);

    /// <summary>
    /// A host's menu stays the host's: the same menu, its own items first and as they were, and then a separator and the
    /// item.
    /// </summary>
    [Fact]
    public Task A_host_s_menu_keeps_its_items_as_they_were_and_gains_the_item_after_a_separator() => Session.Dispatch(() =>
    {
        MenuItem open = new() { Header = "_Open" };
        ToolTip.SetTip(open, "Opens the setting");
        AutomationProperties.SetAutomationId(open, "open");
        MenuItem bare = new() { Header = "Reveal" };
        ContextMenu menu = new() { Items = { open, bare } };
        DataGrid grid = GridOf();
        grid.ContextMenu = menu;

        ShownContent.WhileShown([grid], _ =>
        {
            Assert.Same(menu, grid.ContextMenu);
            object?[] items = ItemsOf(grid);
            Assert.Equal(4, items.Length);
            Assert.Same(open, items[0]);
            Assert.Same(bare, items[1]);
            Assert.IsType<Separator>(items[2]);
            Assert.Same(ItemOf(grid), items[3]);

            Assert.Equal(("_Open", "Opens the setting", "open"), (open.Header, ToolTip.GetTip(open), AutomationProperties.GetAutomationId(open)));
            Assert.Equal(("Reveal", null, null), (bare.Header, ToolTip.GetTip(bare), AutomationProperties.GetAutomationId(bare)));
        });
    }, CancellationToken.None);

    /// <summary>
    /// The grid's own parts, its headers, its rows, its cells and whatever its theme writes in each, are left as they are in
    /// a grid that has no such item: the same parts, each with the same name, tooltip and id, or with none.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_grid_s_own_parts_are_those_of_a_grid_without_the_item(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.UseWithAGrid(Application.Current!, theme);
        DataGrid grid = GridOf();
        DataGrid plain = GridOf(copies: false);

        ShownContent.WhileShown([grid, plain], _ =>
        {
            Assert.Null(plain.ContextMenu);
            Assert.Single(ItemsOf(grid));
            Assert.All(
                (Type[])[typeof(DataGridColumnHeader), typeof(DataGridRow), typeof(DataGridCell), typeof(ScrollBar)],
                kind => Assert.Contains(grid.GetVisualDescendants(), part => kind.IsInstanceOfType(part)));
            Assert.Equal(PartsOf(plain), PartsOf(grid));
        });

        static string[] PartsOf(DataGrid grid) =>
        [
            .. grid.GetVisualDescendants()
                   .OfType<Control>()
                   .Select(part => $"{part.GetType().Name} {part.Name} named '{AutomationProperties.GetName(part)}', "
                                   + $"tipped '{ToolTip.GetTip(part)}', id '{AutomationProperties.GetAutomationId(part)}'"),
        ];
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Its words, its tooltip and its id
    // -----------------------------------------------------------------------

    /// <summary>
    /// The item is read by the words it shows, once, in a menu that holds nothing else to read but its theme's empty text
    /// for a gesture; and its tooltip, which opens as it is pointed at, says what a press of it does.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_item_is_read_by_the_words_it_shows_and_its_tooltip_says_what_a_press_does(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.UseWithAGrid(Application.Current!, theme);
        OpenTooltips.WithoutDelay(Application.Current!);
        DataGrid grid = GridOf();

        ShownContent.WhileShown([grid], window =>
        {
            RightClick(window, CellThatShows(grid, "font"));

            MenuItem item = ItemOf(grid);
            Assert.Equal(["Copy value"], WordsShownBy(item));
            Assert.Equal(
                ["MenuItem 'Copy value' (Copy this cell's value to the clipboard)"],
                ShownContent.Read(grid.ContextMenu!));
            Assert.Equal(
                ["MenuItem: Copy this cell's value to the clipboard"],
                OpenTooltips.At(window, DescriptionLinks.CentreOf(window, item)));
        });
    }, CancellationToken.None);

    /// <summary>
    /// The item's words and its tooltip are the host's, and an underscore in the words marks their access key, as in any
    /// menu item's header: it is neither shown nor read.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_item_s_words_and_its_tooltip_are_the_host_s_and_an_access_key_s_mark_in_them_is_neither_shown_nor_read(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.UseWithAGrid(Application.Current!, theme);
            WrapperStrings.Resolver = key => key switch
            {
                nameof(WrapperStrings.LabelCopyValue) => "Wert _kopieren",
                nameof(WrapperStrings.TipCopyValue) => "Den Wert dieser Zelle in die Zwischenablage kopieren",
                var _ => key,
            };
            DataGrid grid = GridOf();

            ShownContent.WhileShown([grid], window =>
            {
                RightClick(window, CellThatShows(grid, "font"));

                MenuItem item = ItemOf(grid);
                Assert.Equal("Wert _kopieren", item.Header);
                Assert.Equal(["Wert kopieren"], WordsShownBy(item));
                Assert.Equal(
                    ["MenuItem 'Wert kopieren' (Den Wert dieser Zelle in die Zwischenablage kopieren)"],
                    ShownContent.Read(grid.ContextMenu!));
            });
        }, CancellationToken.None);

    /// <summary>
    /// The item's id is its grid's and then its role, so that two grids in one window give it two ids, and it follows the
    /// grid's; where the grid has none, or an empty one, a constant stands for it.
    /// </summary>
    [Fact]
    public Task The_item_s_id_is_its_grid_s_and_its_role_and_follows_the_grid_s() => Session.Dispatch(() =>
    {
        DataGrid backups = GridOf("backups");
        DataGrid settings = GridOf("settings");
        DataGrid bare = GridOf();

        ShownContent.WhileShown([backups, settings, bare], _ =>
        {
            Assert.Equal(
                ["backups#copy-value", "settings#copy-value", "CopyValue#copy-value"],
                new[] { backups, settings, bare }.Select(IdOfItem));

            AutomationProperties.SetAutomationId(bare, "recent");
            Assert.Equal("recent#copy-value", IdOfItem(bare));
            AutomationProperties.SetAutomationId(bare, "");
            Assert.Equal("CopyValue#copy-value", IdOfItem(bare));
            AutomationProperties.SetAutomationId(backups, null);
            Assert.Equal("CopyValue#copy-value", IdOfItem(backups));
        });
    }, CancellationToken.None);

    /// <summary>
    /// A tooltip and an id a host gives the item win, whether it sets them on the item or gives them by a style, which
    /// reaches the item as its menu first opens, and stay when the grid's id changes.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task A_tooltip_and_an_id_a_host_gives_the_item_win_and_stay(bool byStyle) => Session.Dispatch(() =>
    {
        if (byStyle)
        {
            Application.Current!.Styles.Add(new Style(selector => selector.OfType<MenuItem>())
            {
                Setters = { new Setter(ToolTip.TipProperty, "Copies it"), new Setter(AutomationProperties.AutomationIdProperty, "copy") },
            });
        }

        DataGrid grid = GridOf("settings");
        ShownContent.WhileShown([grid], window =>
        {
            if (!byStyle)
            {
                ToolTip.SetTip(ItemOf(grid), "Copies it");
                AutomationProperties.SetAutomationId(ItemOf(grid), "copy");
            }

            RightClick(window, CellThatShows(grid, "font"));
            Assert.Equal(("Copies it", "copy"), (ToolTip.GetTip(ItemOf(grid)), IdOfItem(grid)));
            AutomationProperties.SetAutomationId(grid, "backups");
            Assert.Equal("copy", IdOfItem(grid));
        });
    }, CancellationToken.None);

    /// <summary>
    /// The two buttons a theme puts in the menu built for a grid that has none, shown once the menu is taller than its
    /// window, have their words, the host's, and their ids, the grid's and their roles, which follow the grid's.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_scroll_buttons_of_the_menu_built_for_a_grid_have_their_words_and_their_ids(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.UseWithAGrid(Application.Current!, theme);
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        DataGrid backups = GridOf("backups");
        DataGrid bare = GridOf();

        ShownContent.WhileShown([backups, bare], _ =>
        {
            Assert.Equal(Expected("backups"), ScrollButtonsOf(backups));
            Assert.Equal(Expected("CopyValue"), ScrollButtonsOf(bare));

            AutomationProperties.SetAutomationId(backups, "recent");
            Assert.Equal(Expected("recent"), ScrollButtonsOf(backups));
        });

        static ThemeParts.Part[] Expected(string prefix) =>
        [
            new(prefix + "#scroll-up", "[TipScrollMenuUp]", "[TipScrollMenuUp]"),
            new(prefix + "#scroll-down", "[TipScrollMenuDown]", "[TipScrollMenuDown]"),
        ];
    }, CancellationToken.None);

    /// <summary>
    /// A host's menu keeps the buttons its theme gives it, and the grid its own parts, its scroll bars among them: none has
    /// an id or a tooltip, nor any of the package's words.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_parts_of_a_host_s_menu_and_of_its_grid_keep_what_their_theme_gives_them(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.UseWithAGrid(Application.Current!, theme);
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        DataGrid grid = GridOf("backups");
        grid.ContextMenu = new ContextMenu { Items = { new MenuItem { Header = "Open" } } };

        ShownContent.WhileShown([grid], _ =>
        {
            ThemeParts.Part[] buttons = ScrollButtonsOf(grid);
            Assert.Equal(2, buttons.Length);
            ThemeParts.ShowEach(grid);
            ThemeParts.Part[] parts = ThemeParts.In(grid);
            Assert.NotEmpty(parts);
            Assert.DoesNotContain(buttons.Concat(parts), part => part.Id is not null || part.Tip is not null || part.Name?.StartsWith('[') == true);
        });
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // What a press copies
    // -----------------------------------------------------------------------

    /// <summary>A press of the item, by the mouse or by Enter, copies the text of the cell that was right-clicked.</summary>
    [Theory]
    [MemberData(nameof(ThemesAndWhetherByKeyboard))]
    public Task A_press_of_the_item_copies_the_text_of_the_cell_right_clicked(HostTheme theme, bool byKeyboard) => Session.Dispatch(() =>
    {
        Palette.UseWithAGrid(Application.Current!, theme);
        DataGrid grid = GridOf();

        ShownContent.WhileShown([grid], window =>
        {
            foreach (string value in (string[])["12", "font", "Consolas"])
            {
                RightClick(window, CellThatShows(grid, value));
                Assert.True(grid.ContextMenu!.IsOpen, $"No menu opened over \"{value}\".");
                if (byKeyboard)
                {
                    DescriptionLinks.PressKey(window, PhysicalKey.ArrowDown);
                    DescriptionLinks.PressKey(window, PhysicalKey.Enter);
                }
                else
                {
                    Press(window, ItemOf(grid), MouseButton.Left);
                }

                Assert.False(grid.ContextMenu.IsOpen, $"The menu over \"{value}\" stayed open, so its item was not pressed.");
                Assert.Equal(value, TextOnTheClipboardOf(window));
            }
        });
    }, CancellationToken.None);

    /// <summary>
    /// A right click beside the cells, on a column's header, leaves nothing to copy: a press of the item then copies no
    /// cell right-clicked before.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_press_of_the_item_after_a_right_click_beside_the_cells_copies_nothing(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.UseWithAGrid(Application.Current!, theme);
        DataGrid grid = GridOf();

        ShownContent.WhileShown([grid], window =>
        {
            RightClick(window, CellThatShows(grid, "font"));
            Press(window, ItemOf(grid), MouseButton.Left);
            Assert.Equal("font", TextOnTheClipboardOf(window));
            Empty(window);

            DataGridColumnHeader header = Assert.Single(
                grid.GetVisualDescendants().OfType<DataGridColumnHeader>(),
                header => header.IsEffectivelyVisible && Equals(header.Content, "Value"));
            Press(window, header, MouseButton.Right);
            Assert.True(grid.ContextMenu!.IsOpen, "No menu opened over the header.");
            Press(window, ItemOf(grid), MouseButton.Left);
            Assert.False(grid.ContextMenu.IsOpen, "The menu over the header stayed open, so its item was not pressed.");
            Assert.Null(TextOnTheClipboardOf(window));
        });
    }, CancellationToken.None);

    /// <summary>
    /// Each grid's item copies that grid's cell: in the menu of a grid that was not right-clicked, opened by the keyboard,
    /// it copies nothing, though a cell of the grid beside it was.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_press_of_the_item_copies_no_cell_of_another_grid(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.UseWithAGrid(Application.Current!, theme);
        DataGrid clicked = GridOf();
        DataGrid beside = GridOf();

        ShownContent.WhileShown([clicked, beside], window =>
        {
            Empty(window);
            RightClick(window, CellThatShows(clicked, "font"));
            DescriptionLinks.PressKey(window, PhysicalKey.Escape);
            Assert.False(clicked.ContextMenu!.IsOpen, "Escape left the first grid's menu open.");

            Assert.True(beside.Focus(NavigationMethod.Tab), "The second grid took no focus, so no key would reach it.");
            DescriptionLinks.PressKey(window, PhysicalKey.ContextMenu);
            Assert.True(beside.ContextMenu!.IsOpen, "The menu key opened no menu over the second grid.");
            DescriptionLinks.PressKey(window, PhysicalKey.ArrowDown);
            DescriptionLinks.PressKey(window, PhysicalKey.Enter);
            Assert.False(beside.ContextMenu.IsOpen, "The second grid's menu stayed open, so its item was not pressed.");
            Assert.Null(TextOnTheClipboardOf(window));
        });
    }, CancellationToken.None);

    /// <summary>Of a cell that shows more than one text, as a template column's may, a press of the item copies the first.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_press_of_the_item_copies_the_first_text_of_a_cell_that_shows_two(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.UseWithAGrid(Application.Current!, theme);
        DataGrid grid = GridOf();
        grid.Columns.Add(new DataGridTemplateColumn
        {
            Header = "Both",
            CellTemplate = new FuncDataTemplate<Setting>((setting, _) => new StackPanel
            {
                Children = { new TextBlock { Text = $"{setting?.Name} first" }, new TextBlock { Text = $"{setting?.Name} second" } },
            }),
        });

        ShownContent.WhileShown([grid], window =>
        {
            RightClick(window, CellThatShows(grid, "font second"));
            Press(window, ItemOf(grid), MouseButton.Left);
            Assert.Equal("font first", TextOnTheClipboardOf(window));
        });
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private sealed record Setting(string Name, string Value);

    /// <summary>A grid of two settings, of the id <paramref name="id"/>, with the item unless it <paramref name="copies"/> nothing.</summary>
    private static DataGrid GridOf(string? id = null, bool copies = true)
    {
        DataGrid grid = new()
        {
            Width = 400,
            Height = 150,
            AutoGenerateColumns = false,
            IsReadOnly = true,
            ItemsSource = new Setting[] { new("font", "Consolas"), new("size", "12") },
            Columns =
            {
                new DataGridTextColumn { Header = "Name", Binding = new Binding(nameof(Setting.Name)) },
                new DataGridTextColumn { Header = "Value", Binding = new Binding(nameof(Setting.Value)) },
            },
        };
        AutomationProperties.SetAutomationId(grid, id);
        CopyValue.SetIsEnabled(grid, copies);
        return grid;
    }

    private static object?[] ItemsOf(DataGrid grid) => [.. Assert.IsType<ContextMenu>(grid.ContextMenu).Items];

    /// <summary>The two buttons of <paramref name="grid"/>'s menu, opened, from the top to the foot.</summary>
    private static ThemeParts.Part[] ScrollButtonsOf(DataGrid grid)
    {
        ContextMenu menu = Assert.IsType<ContextMenu>(grid.ContextMenu);
        menu.Open(grid);
        Dispatcher.UIThread.RunJobs();
        ThemeParts.ShowEach(menu);
        return [.. menu.GetVisualDescendants().OfType<RepeatButton>().OrderBy(button => button.Bounds.Y).Select(ThemeParts.Read)];
    }

    /// <summary>The item the behaviour added to <paramref name="grid"/>'s menu: its last.</summary>
    private static MenuItem ItemOf(DataGrid grid) => Assert.IsType<MenuItem>(ItemsOf(grid)[^1]);

    private static string? IdOfItem(DataGrid grid) => AutomationProperties.GetAutomationId(ItemOf(grid));

    /// <summary>The words <paramref name="item"/> shows, its gesture's text block, which holds none, left out.</summary>
    private static string[] WordsShownBy(MenuItem item) =>
        [.. item.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(DrawnBy).Where(words => !string.IsNullOrWhiteSpace(words))];

    /// <summary>What <paramref name="text"/> draws, which an access text draws without its key's mark.</summary>
    private static string DrawnBy(TextBlock text) =>
        string.Concat(text.TextLayout.TextLines.SelectMany(line => line.TextRuns).Select(run => run.Text.ToString()));

    private static DataGridCell CellThatShows(DataGrid grid, string value) =>
        Assert.Single(
            grid.GetVisualDescendants().OfType<DataGridCell>(),
            cell => cell.IsEffectivelyVisible && cell.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == value));

    private static void RightClick(Window window, DataGridCell cell) => Press(window, cell, MouseButton.Right);

    private static void Press(Window window, Control control, MouseButton button)
    {
        Point centre = DescriptionLinks.CentreOf(window, control);
        window.MouseMove(centre, RawInputModifiers.None);
        window.MouseDown(centre, button, RawInputModifiers.None);
        window.MouseUp(centre, button, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Takes what is on the clipboard off it.</summary>
    private static void Empty(Window window)
    {
        Assert.True(window.Clipboard!.ClearAsync().IsCompletedSuccessfully, "The headless clipboard did not empty at once.");
        Assert.Null(TextOnTheClipboardOf(window));
    }

    private static string? TextOnTheClipboardOf(Window window)
    {
        Task<string?> read = window.Clipboard!.TryGetTextAsync();
        Assert.True(read.IsCompletedSuccessfully, "The headless clipboard did not answer at once.");
        return read.Result;
    }
}
