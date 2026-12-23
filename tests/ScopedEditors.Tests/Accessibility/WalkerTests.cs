using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Input;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Accessibility;

/// <summary>
/// The walker meets a control wherever the package may come to put one, and tells a control that lacks a name, a tooltip or an
/// id, and a glyph that is read or whose word is not, from one that is right.
/// </summary>
/// <remarks>
/// Most of these places hold nothing of the package's today, so a walker that had stopped reaching one would leave every walk
/// green, and the first control put there unread.
/// </remarks>
public sealed class WalkerTests
{
    /// <summary>Each place a control may be in, with a control that shows or holds one there, given no name, no tooltip and no id.</summary>
    private static readonly Dictionary<string, Func<Button, Control>> Places = new()
    {
        ["at the top"] = planted => planted,
        ["in a panel"] = planted => new StackPanel { Children = { planted } },
        ["in a line of text"] = planted => new TextBlock { Inlines = [new InlineUIContainer(planted)] },
        ["in a template's content"] = planted => new ContentControl { Content = "a value", ContentTemplate = new FuncDataTemplate<string>((_, _) => planted) },
        ["in a context menu"] = planted => new Border { ContextMenu = new ContextMenu { Items = { planted } } },
        ["in a context flyout"] = planted => new Border { ContextFlyout = new OwnFlyout { Content = planted } },
        ["in a button's flyout"] = planted => Right(new Button { Flyout = new OwnFlyout { Content = planted } }),
        ["in a split button's flyout"] = planted => new SplitButton { Flyout = new OwnFlyout { Content = planted } },
        ["in an attached flyout"] = planted => WithAFlyout(new Border(), new OwnFlyout { Content = planted }),
        ["in a popup"] = planted => new Popup { Child = planted },
        ["in a tooltip"] = planted => WithATooltip(new Border(), new StackPanel { Children = { planted } }),
    };

    /// <summary>A word of the package's that no host gave, as a sloppy change would write one.</summary>
    private const string English = "In English";

    /// <summary>Each place a word may be in, seen or read, with a control that has <see cref="English"/> there and nowhere else.</summary>
    private static readonly Dictionary<string, Func<Control>> PlacesOfAWord = new()
    {
        ["a name"] = static () => Word(new Border(), AccessibilityView.Content, English),
        ["a help text"] = static () => Help(Word(new Border(), AccessibilityView.Content), English),
        ["an item type"] = static () => With(Word(new Border(), AccessibilityView.Content), AutomationProperties.ItemTypeProperty, English),
        ["an item status"] = static () => With(Word(new Border(), AccessibilityView.Content), AutomationProperties.ItemStatusProperty, English),
        ["a tooltip"] = static () => WithATooltip(new Border(), English),
        ["a tooltip that is a control"] = static () => WithATooltip(new Border(), new Border { Child = Glyph(English) }),
        ["a text"] = static () => Glyph(English),
        ["a content"] = static () => new ContentControl { Content = English, Template = null },
        ["a placeholder"] = static () => new TextBox { PlaceholderText = English },
    };

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<string> EachPlace => new(Places.Keys);

    public static TheoryData<string> EachPlaceOfAWord => new(PlacesOfAWord.Keys);

    [Theory]
    [MemberData(nameof(EachPlace))]
    public Task A_control_of_the_package_s_is_met_wherever_it_is(string place) => Session.Dispatch(() =>
    {
        Walk walk = Walker.Read(HostTheme.Semi, _ => new Scene([Places[place](new Button { Name = "Planted" })], [], Parts: 0));

        Found planted = Assert.Single(walk.Answered, found => found.Where.Contains("'Planted'", StringComparison.Ordinal));
        Assert.Equal((Whose.Package, null, null), (planted.Whose, planted.Id, planted.Tip));
        Assert.True(string.IsNullOrEmpty(planted.Name), $"It is named '{planted.Name}'.");
    }, CancellationToken.None);

    [Theory]
    [MemberData(nameof(EachPlaceOfAWord))]
    public Task A_word_is_met_wherever_it_is(string place) => Session.Dispatch(() =>
    {
        Walk walk = Walker.Read(HostTheme.Semi, _ => new Scene([PlacesOfAWord[place]()], [], Parts: 0));

        Assert.Contains(walk.Says, said => said.Text == English);
    }, CancellationToken.None);

    /// <summary>
    /// A tooltip is one where it is a text, or a control that holds one: a value of another type is shown by its type's name, and
    /// a control with no text by nothing a person can read.
    /// </summary>
    [Fact]
    public Task A_tooltip_counts_only_for_the_text_it_shows() => Session.Dispatch(() =>
    {
        (string Name, object Tip, string? Shown)[] rows =
        [
            ("Text", "What it does", "What it does"),
            ("Holds", new Border { Child = new TextBlock { Text = "What it does" } }, "What it does"),
            ("Empty", new Border(), ""),
            ("Value", new Version(1, 2), null),
        ];

        Walk walk = Walker.Read(HostTheme.Semi, _ => new Scene([.. rows.Select(row => WithATooltip(new Button { Name = row.Name }, row.Tip))], [], Parts: 0));

        Assert.All(rows, row => Assert.Equal(row.Shown, Assert.Single(walk.Answered, found => found.Where.Contains($"'{row.Name}'", StringComparison.Ordinal)).Tip));
    }, CancellationToken.None);

    /// <summary>A button that shows an icon alone has no name, though its peer gives its content's type for one; a word's is the word.</summary>
    [Fact]
    public Task A_name_that_is_only_its_content_s_type_is_none() => Session.Dispatch(() =>
    {
        Button icon = new() { Name = "Icon", Content = new PathIcon() };
        Button word = new() { Name = "Word", Content = "Save" };

        Walk walk = Walker.Read(HostTheme.Semi, _ => new Scene([icon, word], [], Parts: 0));

        Assert.Equal("Avalonia.Controls.PathIcon", ShownContent.PeerName(icon));
        Assert.Null(Assert.Single(walk.Answered, found => found.Where.Contains("'Icon'", StringComparison.Ordinal)).Name);
        Assert.Equal("Save", Assert.Single(walk.Answered, found => found.Where.Contains("'Word'", StringComparison.Ordinal)).Name);
    }, CancellationToken.None);

    /// <summary>
    /// What is given a hand for its cursor is pressed as a button is, whatever it holds: a text, or a border around a text or an
    /// icon, which has the hand from it. One in a button is none, and neither is a text that has a control's hand, as, under Semi, a
    /// menu's item's text and what an open combo box lists have.
    /// </summary>
    [Fact]
    public Task What_is_given_a_hand_for_its_cursor_is_met_as_a_control() => Session.Dispatch(() =>
    {
        Cursor hand = new(StandardCursorType.Hand);
        Walk walk = Walker.Read(HostTheme.Semi, _ => new Scene(
            [
                new TextBlock { Name = "Own", Cursor = hand },
                new Border { Name = "AroundAText", Cursor = hand, Child = new TextBlock { Name = "Borders" } },
                new Border { Name = "AroundAnIcon", Cursor = hand, Child = new PathIcon { Name = "Icons" } },
                new PathIcon { Name = "Icon", Cursor = hand },
                Right(new Button { Content = new Border { Cursor = hand, Child = new TextBlock { Name = "Buttons" } } }),
                new Border { ContextMenu = new ContextMenu { Items = { new MenuItem { Header = new TextBlock { Name = "Items" } } } } },
                new ComboBox { Items = { new TextBlock { Name = "Listed" } } },
            ],
            [],
            Parts: 0));

        // Each by its name, quoted in what a failure calls it; and what has the hand of the other three is met itself.
        Assert.Equal(
            ["AroundAText", "AroundAnIcon", "Icon", "Own"],
            walk.Answered.Where(found => found.Type is "TextBlock" or "Border" or "PathIcon").Select(found => found.Where.Split('\'')[1]).Order(StringComparer.Ordinal));
        Assert.Empty(((string[])["Button", "ComboBox", "MenuItem"]).Except(walk.Answered.Select(found => found.Type)));
    }, CancellationToken.None);

    /// <summary>
    /// A part a theme writes shows its control's tooltip, where it has none, only while it is read by its control's name: one that
    /// is not stands for nothing, and has lost its own.
    /// </summary>
    [Theory]
    [InlineData("Search", "What to search for")]
    [InlineData("Clear", null)]
    public Task A_part_with_no_tooltip_shows_its_control_s_only_where_it_stands_for_it(string name, string? shown) => Session.Dispatch(() =>
    {
        TextBox box = new() { Name = "Part" };
        AutomationProperties.SetName(box, name);
        ContentControl owner = new() { Template = new FuncControlTemplate((_, _) => box) };
        AutomationProperties.SetName(owner, "Search");
        ToolTip.SetTip(owner, "What to search for");

        Walk walk = Walker.Read(HostTheme.Semi, _ => new Scene([owner], [], Parts: 1));

        Assert.Equal(shown, Assert.Single(walk.Of(Whose.Theme), found => found.Where.Contains("'Part'", StringComparison.Ordinal)).Tip);
    }, CancellationToken.None);

    /// <summary>
    /// A glyph's word is read in its place, from what it is in or, as a danger's with an explanation, from a help text there; and
    /// none is where the glyph itself is in a view, where nothing it is in has a name, where what has it is in no view, or where
    /// the name is a symbol too.
    /// </summary>
    [Fact]
    public Task A_glyph_is_told_where_it_is_read_or_where_its_word_is_not() => Session.Dispatch(() =>
    {
        (string Glyph, Control In)[] right =
        [
            ("⊗", Word(new Border { Child = Glyph("⊗") }, AccessibilityView.Content)),
            ("⚠", Word(new Border { Child = new StackPanel { Children = { Glyph("⚠"), Help(new TextBlock { Text = "why" }, "Caution: why") } } }, AccessibilityView.Raw, "Caution")),
        ];
        (string Glyph, Control In, string Told)[] wrong =
        [
            ("●", Word(new Border { Child = new TextBlock { Text = "●" } }, AccessibilityView.Content), "a view holds it"),
            ("○", new Border { Child = Glyph("○") }, "nothing it is in has a name"),
            ("→", Word(new Border { Child = Glyph("→") }, AccessibilityView.Raw), "on nothing the content view holds"),
            ("★", Word(new Border { Child = Glyph("★") }, AccessibilityView.Content, "★"), "holds a symbol itself"),
        ];

        Walk walk = Walker.Read(HostTheme.Semi, _ => new Scene([.. right.Select(row => row.In), .. wrong.Select(row => row.In)], [], Parts: 0));

        Assert.Equal(right.Select(row => row.Glyph).Order(), walk.Glyphs.Where(glyph => glyph.Wrong is null).Select(glyph => glyph.Text).Order());
        Assert.All(wrong, row => Assert.Contains(row.Told, Assert.Single(walk.Glyphs, glyph => glyph.Text == row.Glyph).Wrong));
        Assert.Equal(right.Length + wrong.Length, walk.Glyphs.Length);
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private static TextBlock Glyph(string glyph)
    {
        TextBlock text = new() { Text = glyph };
        AutomationProperties.SetAccessibilityView(text, AccessibilityView.Raw);
        return text;
    }

    private static Control Word(Control control, AccessibilityView view, string word = "The word")
    {
        AutomationProperties.SetName(control, word);
        AutomationProperties.SetAccessibilityView(control, view);
        return control;
    }

    private static Control Help(Control control, string help) => With(control, AutomationProperties.HelpTextProperty, help);

    private static Control With(Control control, AvaloniaProperty<string?> property, string value)
    {
        control.SetValue(property, value);
        return control;
    }

    /// <summary><paramref name="button"/>, so that what is planted is alone in lacking anything.</summary>
    private static Button Right(Button button)
    {
        AutomationProperties.SetName(button, "Right");
        return button;
    }

    private static Control WithAFlyout(Control control, FlyoutBase flyout)
    {
        FlyoutBase.SetAttachedFlyout(control, flyout);
        return control;
    }

    private static Control WithATooltip(Control control, object tip)
    {
        ToolTip.SetTip(control, tip);
        return control;
    }

    /// <summary>A flyout of a class of these tests', as the package would have to declare one.</summary>
    private sealed class OwnFlyout : Flyout;
}
