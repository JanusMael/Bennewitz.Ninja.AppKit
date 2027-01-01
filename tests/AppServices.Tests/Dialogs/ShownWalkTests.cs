using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Bennewitz.Ninja.AppServices.AvaloniaUI.Dialogs;
using Bennewitz.Ninja.AppServices.AvaloniaUI.Localization;

namespace AppServices.Tests.Dialogs;

/// <summary>
/// Every interactive control in every window, control and template content the Avalonia package builds, shown under Semi
/// and under Fluent, the parts the theme writes included, has a name with no symbol, an automation id unique in its
/// window and, but for a scroll bar and its parts, a tooltip, and says no word but the host's (<c>plans/00012</c>).
/// </summary>
/// <remarks>
/// Each test asserts which controls it met, by their ids, before it asserts that nothing is wrong with them, so a walk
/// that stopped reaching something fails.
/// </remarks>
public sealed class ShownWalkTests : IDisposable
{
    /// <summary>Every row of the three tables, under each theme.</summary>
    public static TheoryData<HostTheme, string> Rows
    {
        get
        {
            TheoryData<HostTheme, string> rows = [];
            foreach (HostTheme theme in Enum.GetValues<HostTheme>())
            {
                foreach (string row in CommonControls.WalkedRows.Concat(CommonTemplates.All.Select(entry => entry.Type.Name)))
                {
                    rows.Add(theme, row);
                }
            }

            return rows;
        }
    }

    public ShownWalkTests() => DialogStrings.ResetForTesting();

    public void Dispose() => DialogStrings.ResetForTesting();

    [Theory]
    [MemberData(nameof(Rows))]
    public Task Each_interactive_control_has_the_id_its_row_gives_it_no_two_the_same_and_a_part_that_of_its_role(HostTheme theme, string row) =>
        ShownWalker.Under(theme, () =>
        {
            (ShownWalk walk, string[] own, string[] parts) = WalkOf(row, theme);

            Assert.Equal(own.Order(StringComparer.Ordinal), IdsOf(walk, parts: false));
            Assert.Equal(parts.Order(StringComparer.Ordinal), IdsOf(walk, parts: true));
            Assert.Empty(walk.Interactive.Where(met => met.IsAPart && !Roles[RoleOf(met)].Is(met.Control)).Select(met => met.Where));
        });

    [Theory]
    [MemberData(nameof(Rows))]
    public Task Each_interactive_control_has_a_name_with_no_symbol_and_a_tooltip_but_for_a_scroll_bar_s_parts(HostTheme theme, string row) =>
        ShownWalker.Under(theme, () =>
        {
            (ShownWalk walk, string[] own, string[] parts) = WalkOf(row, theme);
            Assert.Equal(own.Length + parts.Length, walk.Interactive.Length);

            string[] wrong =
            [
                .. walk.Interactive.Where(met => string.IsNullOrWhiteSpace(met.Name)).Select(met => $"{met.Where} has no name"),
                .. walk.Interactive.Where(met => met.Control is not SelectableTextBlock && DialogAccessibilityTests.FirstSymbol(met.Name ?? "") is not null)
                       .Select(met => $"{met.Where}: its name, {met.Name}, holds a symbol"),
                .. walk.Interactive.Where(met => !met.IsOfAScrollBar && string.IsNullOrWhiteSpace(met.Tip)).Select(met => $"{met.Where} has no tooltip"),
                .. walk.Interactive.Where(met => met.IsOfAScrollBar && met.Tip is not null).Select(met => $"{met.Where} has a tooltip, which would cover what is scrolled"),
            ];
            Assert.True(wrong.Length == 0, $"{row} under {theme}:\n  " + string.Join("\n  ", wrong));
        });

    [Theory]
    [MemberData(nameof(Rows))]
    public Task Each_word_of_a_part_a_theme_writes_is_the_host_s_read_from_its_own_key(HostTheme theme, string row) =>
        ShownWalker.Under(theme, () =>
        {
            DialogStrings.Resolver = DialogStringsTests.Marker;
            (ShownWalk walk, _, string[] parts) = WalkOf(row, theme);
            Met[] met = [.. walk.Interactive.Where(control => control.IsAPart)];

            Assert.Equal(parts.Length, met.Length);
            foreach (Met part in met)
            {
                Assert.Equal((part.Id, $"‹{Roles[RoleOf(part)].Key}›"), (part.Id, part.Name));
                Assert.Equal((part.Id, part.IsOfAScrollBar ? null : part.Name), (part.Id, part.Tip));
            }
        });

    /// <summary>
    /// Each word anywhere in the window, a tooltip that is a control and a theme's part among them, is the host's or
    /// its caller's: the walk of the unshown window reads neither (<c>plans/00012</c>, requirement b).
    /// </summary>
    [Theory]
    [MemberData(nameof(Rows))]
    public Task No_word_in_a_shown_window_is_one_a_host_cannot_replace(HostTheme theme, string row) =>
        ShownWalker.Under(theme, () =>
        {
            DialogStrings.Resolver = DialogStringsTests.Marker;
            (ShownWalk walk, string[] own, string[] parts) = WalkOf(row, theme);
            Assert.Equal(own.Length + parts.Length, walk.Interactive.Length);
            (string Where, string Text)[] said = [.. walk.All.SelectMany(DialogStringsTests.StringsOf)];

            Assert.NotEmpty(said);
            string[] english = [.. said.Where(word => DialogStringsTests.Unmarked(word.Text).Length > 0).Select(word => $"{word.Where}: \"{word.Text}\"")];
            Assert.True(english.Length == 0, $"{row} under {theme} shows words no host can replace:\n  " + string.Join("\n  ", english));
        });

    /// <summary>
    /// A context menu a theme gives a text is the theme's, whose words and ids the package leaves alone (<c>plans/00012</c>,
    /// requirement c): each text has one, and none of its items is met.
    /// </summary>
    [Theory]
    [MemberData(nameof(Rows))]
    public Task A_context_menu_a_theme_gives_is_counted_and_passed_over(HostTheme theme, string row) =>
        ShownWalker.Under(theme, () =>
        {
            (ShownWalk walk, string[] own, string[] parts) = WalkOf(row, theme);
            Assert.Equal(own.Length + parts.Length, walk.Interactive.Length);
            IEnumerable<Met> texts = walk.Interactive.Where(met => met.Control is SelectableTextBlock or TextBox);

            Assert.Empty(texts.Where(met => !walk.WithAThemesMenu.Contains(met.Control)).Select(met => met.Where));
            Assert.DoesNotContain(walk.All, control => control is MenuItem);
        });

    /// <summary>
    /// The handles that select text by touch are Avalonia's, with no name and no id (<c>docs/appservices.md</c>). They come
    /// with the focus, which the input alone gives its box as it opens, and none is shown there, so a person with a mouse or
    /// a keyboard meets none.
    /// </summary>
    [Theory]
    [MemberData(nameof(Rows))]
    public Task The_handles_of_a_focused_box_are_counted_and_passed_over_and_none_is_shown(HostTheme theme, string row) =>
        ShownWalker.Under(theme, () =>
        {
            (ShownWalk walk, _, _) = WalkOf(row, theme);

            Assert.Equal(row == nameof(InputDialog) ? 3 : 0, walk.Handles.Length);
            Assert.DoesNotContain(walk.Handles, handle => handle.IsEffectivelyVisible);
        });

    // -----------------------------------------------------------------------
    // The walk itself
    // -----------------------------------------------------------------------

    /// <summary>
    /// The walk meets a control in each place one may be (<c>plans/00012</c>, requirement b): each here is built with no
    /// name, tooltip or id, and is met all the same. What a control's template writes, in a popup too, is a theme's part.
    /// </summary>
    [Theory]
    [InlineData(HostTheme.Semi)]
    [InlineData(HostTheme.Fluent)]
    public Task It_meets_a_control_in_a_context_menu_a_flyout_a_tooltip_a_popup_and_a_template_s_content(HostTheme theme) =>
        ShownWalker.Under(theme, () =>
        {
            Dictionary<string, Control> planted = new()
            {
                ["in a context menu"] = new MenuItem(),
                ["in a context flyout"] = new Button(),
                ["in a button's flyout"] = new Button(),
                ["in an attached flyout"] = new Button(),
                ["in a tooltip"] = new Button(),
                ["in a popup"] = new Button(),
                ["in a template's content"] = new Button(),
            };
            Button part = new();
            Border attached = new();
            FlyoutBase.SetAttachedFlyout(attached, new Flyout { Content = planted["in an attached flyout"] });
            Border tipped = new();
            ToolTip.SetTip(tipped, new StackPanel { Children = { planted["in a tooltip"] } });
            Window window = new()
            {
                Content = new StackPanel
                {
                    Children =
                    {
                        new Border { ContextMenu = new ContextMenu { Items = { planted["in a context menu"] } } },
                        new Border { ContextFlyout = new Flyout { Content = planted["in a context flyout"] } },
                        new Button { Flyout = new Flyout { Content = planted["in a button's flyout"] } },
                        attached,
                        tipped,
                        new Popup { Child = planted["in a popup"] },
                        new ContentControl { Content = 1, ContentTemplate = new FuncDataTemplate<int>((_, _) => planted["in a template's content"]) },
                        new ContentControl { Template = new FuncControlTemplate((_, _) => new Panel { Children = { new Popup { Child = part } } }) },
                    },
                },
            };

            ShownWalk walk = ShownWalker.Walk(window);

            Assert.Empty(planted.Where(plant => !walk.Interactive.Any(met => met.Control == plant.Value && !met.IsAPart)).Select(plant => plant.Key));
            Assert.Contains(walk.Interactive, met => met.Control == part && met.IsAPart);
        });

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>
    /// Each role that ends a part's id: the key its words are read from, and whether a control is that part. A button is told
    /// by its name in both themes' templates, by which its control's own code finds it and gives it what it does: a bar's
    /// <c>PART_LineUpButton</c> is the one at its top or at its left.
    /// </summary>
    private static readonly Dictionary<string, (string Key, Func<Control, bool> Is)> Roles = new(StringComparer.Ordinal)
    {
        ["#hscroll"] = ("NameScrollHorizontal", part => part is ScrollBar { Orientation: Orientation.Horizontal }),
        ["#left"] = ("NameScrollColumnLeft", part => IsIn(part, Orientation.Horizontal, "PART_LineUpButton")),
        ["#page-left"] = ("NameScrollPageLeft", part => IsIn(part, Orientation.Horizontal, "PART_PageUpButton")),
        ["#page-right"] = ("NameScrollPageRight", part => IsIn(part, Orientation.Horizontal, "PART_PageDownButton")),
        ["#right"] = ("NameScrollColumnRight", part => IsIn(part, Orientation.Horizontal, "PART_LineDownButton")),
        ["#vscroll"] = ("NameScrollVertical", part => part is ScrollBar { Orientation: Orientation.Vertical }),
        ["#up"] = ("NameScrollLineUp", part => IsIn(part, Orientation.Vertical, "PART_LineUpButton")),
        ["#page-up"] = ("NameScrollPageUp", part => IsIn(part, Orientation.Vertical, "PART_PageUpButton")),
        ["#page-down"] = ("NameScrollPageDown", part => IsIn(part, Orientation.Vertical, "PART_PageDownButton")),
        ["#down"] = ("NameScrollLineDown", part => IsIn(part, Orientation.Vertical, "PART_LineDownButton")),
        ["#thumb"] = ("NameScrollPosition", part => part is Thumb),
        ["#clear"] = ("TipClearText", part => part.Name == "PART_ClearButton"),
        ["#reveal"] = ("TipRevealText", part => part.Name == "PART_RevealButton"),
    };

    /// <summary>Whether <paramref name="part"/> is what a scroll bar of <paramref name="orientation"/> calls <paramref name="name"/>.</summary>
    private static bool IsIn(Control part, Orientation orientation, string name) =>
        part.Name == name && part.TemplatedParent is ScrollBar bar && bar.Orientation == orientation;

    /// <summary>The role that ends the id of <paramref name="part"/>.</summary>
    private static string RoleOf(Met part) => part.Id![part.Id!.LastIndexOf('#')..];

    /// <summary>The ids of the package's own controls the walk met, or of a theme's parts, a missing one as "none".</summary>
    private static IEnumerable<string> IdsOf(ShownWalk walk, bool parts) =>
        walk.Interactive.Where(met => met.IsAPart == parts).Select(met => met.Id ?? $"none: {met.Where}").Order(StringComparer.Ordinal);

    /// <summary>
    /// Walks the row called <paramref name="row"/>, with the ids its table gives its own controls and those of the parts
    /// <paramref name="theme"/> writes in it. A template's row is its content for each sample value, in one window.
    /// </summary>
    private static (ShownWalk Walk, string[] Own, string[] Parts) WalkOf(string row, HostTheme theme)
    {
        if (CommonTemplates.All.SingleOrDefault(entry => entry.Type.Name == row) is { } template)
        {
            StackPanel samples = new();
            foreach (object sample in template.Samples)
            {
                samples.Children.Add(new ContentControl { Content = sample, ContentTemplate = template.Build() });
            }

            return (ShownWalker.Walk(new Window { Title = string.Empty, Content = samples }), [], []);
        }

        (Window window, string[] ids) = CommonControls.Walked(row);
        return (ShownWalker.Walk(window), ids, DialogWindows.PartsOf(row, theme));
    }
}
