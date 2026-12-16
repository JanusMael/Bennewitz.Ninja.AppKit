using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Behaviors;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Behaviors;

/// <summary>
/// <c>CopyValue</c>: the menu item it adds to a host's grid, alone in a menu of its own or after the host's items; the
/// item's words, its tooltip and its id, which follows the grid's (<c>plans/00010</c>, decision 9); and that a press of it
/// copies the cell that was right-clicked.
/// </summary>
/// <remarks>
/// The host's words are the process's, so each test starts with none and <see cref="Dispose"/> takes them away again. The
/// clipboard is the headless window's own, which nothing outside the test reads.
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

    // -----------------------------------------------------------------------
    // Its words, its tooltip and its id
    // -----------------------------------------------------------------------

    /// <summary>The item is read by the words it shows, and its tooltip says what a press of it does.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_item_is_read_by_the_words_it_shows_and_its_tooltip_says_what_a_press_does(HostTheme theme) => Session.Dispatch(() =>
    {
        Use(theme);
        DataGrid grid = GridOf();

        ShownContent.WhileShown([grid], window =>
        {
            RightClick(window, CellThatShows(grid, "font"));

            MenuItem item = ItemOf(grid);
            Assert.Equal(["Copy value"], WordsShownBy(item));
            Assert.Equal("Copy this cell's value to the clipboard", ToolTip.GetTip(item));
            Assert.Equal(
                "MenuItem 'Copy value' (Copy this cell's value to the clipboard)",
                ShownContent.Describe(ControlAutomationPeer.CreatePeerForElement(item)));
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
            Use(theme);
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
                Assert.Equal(["Wert kopieren"], WordsShownBy(item));
                Assert.Equal("Wert kopieren", ShownContent.PeerName(item));
                Assert.Equal("Den Wert dieser Zelle in die Zwischenablage kopieren", ToolTip.GetTip(item));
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

        static string? IdOfItem(DataGrid grid) => AutomationProperties.GetAutomationId(ItemOf(grid));
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // What a press copies
    // -----------------------------------------------------------------------

    /// <summary>A press of the item, by the mouse or by Enter, copies the text of the cell that was right-clicked.</summary>
    [Theory]
    [MemberData(nameof(ThemesAndWhetherByKeyboard))]
    public Task A_press_of_the_item_copies_the_text_of_the_cell_right_clicked(HostTheme theme, bool byKeyboard) => Session.Dispatch(() =>
    {
        Use(theme);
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

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private sealed record Setting(string Name, string Value);

    /// <summary>
    /// Puts <paramref name="theme"/> in the application's styles, with the grid's own beside Fluent's, which a host on
    /// Fluent includes itself and the bundle brings under Semi.
    /// </summary>
    private static void Use(HostTheme theme)
    {
        Palette.Use(Application.Current!, theme);
        if (theme == HostTheme.Fluent)
        {
            Application.Current!.Styles.Add(Palette.Include("avares://Avalonia.Controls.DataGrid/Themes/Fluent.xaml"));
        }
    }

    private static DataGrid GridOf(string? id = null)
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
        CopyValue.SetIsEnabled(grid, true);
        return grid;
    }

    private static object?[] ItemsOf(DataGrid grid) => [.. Assert.IsType<ContextMenu>(grid.ContextMenu).Items];

    /// <summary>The item the behaviour added to <paramref name="grid"/>'s menu: its last.</summary>
    private static MenuItem ItemOf(DataGrid grid) => Assert.IsType<MenuItem>(ItemsOf(grid)[^1]);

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

    private static string? TextOnTheClipboardOf(Window window)
    {
        Task<string?> read = window.Clipboard!.TryGetTextAsync();
        Assert.True(read.IsCompletedSuccessfully, "The headless clipboard did not answer at once.");
        return read.Result;
    }
}
