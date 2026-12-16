using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// In the editor of a list, each item's remove button takes out its own item, where the list holds others equal to it too,
/// and has an id of its own, numbered from the second of the items equal to it, as the list changes; and the box for a new
/// item has a name (<c>plans/00010</c>, decision 9).
/// </summary>
public sealed class StringArrayEditorTests : IDisposable
{
    private const string Path = "settings.tags";

    public StringArrayEditorTests()
    {
        WrapperStrings.ResetForTesting();
    }

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    /// <summary>Each way to press a button, under each theme.</summary>
    public static TheoryData<HostTheme, Pressing> Presses =>
        new MatrixTheoryData<HostTheme, Pressing>([HostTheme.Semi, HostTheme.Fluent], Enum.GetValues<Pressing>());

    public void Dispose()
    {
        WrapperStrings.ResetForTesting();
    }

    /// <summary>
    /// In a list of a, b and a, the second a's button leaves a and b, where taking out the first item equal to it would
    /// leave b and a; the first's leaves b and a, and the a that is left takes the first's id.
    /// </summary>
    [Theory]
    [InlineData("#remove2:a", new[] { "a", "b" }, new[] { "#remove:a", "#remove:b" })]
    [InlineData("#remove:a", new[] { "b", "a" }, new[] { "#remove:b", "#remove:a" })]
    [InlineData("#remove:b", new[] { "a", "a" }, new[] { "#remove:a", "#remove2:a" })]
    public Task A_remove_button_takes_out_its_own_item_and_the_others_are_numbered_again(string pressed, string[] left, string[] ids) =>
        Session.Dispatch(() =>
        {
            StringArrayPropertyEditorViewModel list = ListOf("a", "b", "a");
            PropertyEditorWrapper row = new() { DataContext = list };

            ShownContent.WhileShown([row], _ =>
            {
                Assert.Equal(["#remove:a", "#remove:b", "#remove2:a"], IdsOf(row));

                Button button = Assert.Single(RemoveButtonsOf(row), button => AutomationProperties.GetAutomationId(button) == Path + pressed);
                Assert.IsAssignableFrom<IInvokeProvider>(ControlAutomationPeer.CreatePeerForElement(button)).Invoke();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(left, list.Items);
                Assert.Equal(ids, IdsOf(row));
            });
        }, CancellationToken.None);

    /// <summary>The mouse, the keys and UI Automation each press a remove button.</summary>
    [Theory]
    [MemberData(nameof(Presses))]
    public Task A_remove_button_is_pressed_by_the_mouse_by_the_keys_and_by_UI_Automation(HostTheme theme, Pressing pressing) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        StringArrayPropertyEditorViewModel list = ListOf("a", "b", "a");
        PropertyEditorWrapper row = new() { DataContext = list };

        ShownContent.WhileShown([row], window =>
        {
            DescriptionLinks.Press(window, RemoveButtonsOf(row)[2], pressing);
            Assert.Equal(["a", "b"], list.Items);
        });
    }, CancellationToken.None);

    /// <summary>In a list that is a setting of an object, inside that object's editor, each button takes out its own item too.</summary>
    [Fact]
    public Task In_a_list_inside_an_object_a_remove_button_takes_out_its_own_item() => Session.Dispatch(() =>
    {
        StringArrayPropertyEditorViewModel list = ListOf("a", "b", "a");
        PropertyEditorWrapper row = new()
        {
            DataContext = new ObjectPropertyEditorViewModel(new FakeEditorSchema("settings", EditorValueType.Object), FakeEditorScope.User, [list]),
        };

        ShownContent.WhileShown([row], window =>
        {
            DescriptionLinks.Press(window, RemoveButtonsOf(row)[2], Pressing.Click);
            Assert.Equal(["a", "b"], list.Items);
            Assert.Equal(["#remove:a", "#remove:b"], IdsOf(row));
        });
    }, CancellationToken.None);

    /// <summary>Each id stays its item's and is unique in the row through every change a list can make.</summary>
    [Fact]
    public Task Each_id_follows_its_item_through_every_change_of_the_list() => Session.Dispatch(() =>
    {
        StringArrayPropertyEditorViewModel list = ListOf("a");
        PropertyEditorWrapper row = new() { DataContext = list };

        ShownContent.WhileShown([row], _ =>
        {
            (string What, Action Change, string[] Ids)[] changes =
            [
                ("an item added", () => list.Items.Add("a"), ["#remove:a", "#remove2:a"]),
                ("an item put before them", () => list.Items.Insert(0, "b"), ["#remove:b", "#remove:a", "#remove2:a"]),
                ("an equal item put before them", () => list.Items.Insert(0, "a"), ["#remove:a", "#remove:b", "#remove2:a", "#remove3:a"]),
                ("an item replaced by an equal one", () => list.Items[1] = "a", ["#remove:a", "#remove2:a", "#remove3:a", "#remove4:a"]),
                ("the first replaced by another", () => list.Items[0] = "c", ["#remove:c", "#remove:a", "#remove2:a", "#remove3:a"]),
                ("the last moved to the front", () => list.Items.Move(3, 0), ["#remove:a", "#remove:c", "#remove2:a", "#remove3:a"]),
                ("the first moved to the end", () => list.Items.Move(0, 3), ["#remove:c", "#remove:a", "#remove2:a", "#remove3:a"]),
                ("an item in the middle taken out", () => list.Items.RemoveAt(2), ["#remove:c", "#remove:a", "#remove2:a"]),
                ("an item that differs in case alone added", () => list.Items.Add("A"), ["#remove:c", "#remove:a", "#remove2:a", "#remove:A"]),
                ("every item taken out", list.Items.Clear, []),
                ("a list loaded", () => list.LoadFromValue(Value("b", "b"), FakeEditorScope.User), ["#remove:b", "#remove2:b"]),
                ("another list given to the row", () => row.DataContext = ListOf("b", "c", "c"), ["#remove:b", "#remove:c", "#remove2:c"]),
            ];

            foreach ((string what, Action change, string[] ids) in changes)
            {
                change();
                Dispatcher.UIThread.RunJobs();

                string[] found = IdsOf(row);
                string items = string.Join(", ", ((StringArrayPropertyEditorViewModel)row.DataContext!).Items);
                Assert.True(
                    ids.SequenceEqual(found),
                    $"After {what}, the list [{items}] has the remove buttons [{string.Join(", ", found)}], "
                    + $"where each item's own are [{string.Join(", ", ids)}].");
            }
        });
    }, CancellationToken.None);

    /// <summary>
    /// What a screen reader finds in the row: the row itself, its reset button, its heading and its scope; the list, each
    /// item in it, and the item's remove button by the button's word with the item as its help text; the box by its name
    /// and not by its placeholder; and the add button. No glyph.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Its_parts_are_read_by_their_words_and_the_new_item_s_box_by_its_name(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        PropertyEditorWrapper row = new() { DataContext = ListOf("a", "b") };

        ShownContent.WhileShown([row], _ =>
        {
            TextBox box = Assert.Single(row.GetVisualDescendants().OfType<TextBox>());
            Assert.Equal("Add item…", box.PlaceholderText);
            Assert.Equal(
                [
                    "Custom ''",
                    "Button 'Reset' (Remove this setting at the current scope (inherit from lower scope))",
                    "Text 'tags'",
                    "Text 'USER'",
                    "List ''",
                    "Text 'a'",
                    "Button 'Remove' (a)",
                    "Text 'b'",
                    "Button 'Remove' (b)",
                    "Edit 'New item' (Type an item to add to the list)",
                    "Button 'Add' (Add the typed item to the list)",
                ],
                ShownContent.Read(row));
        });
    }, CancellationToken.None);

    /// <summary>The box's name is the host's word.</summary>
    [Fact]
    public Task The_new_item_s_box_takes_its_name_from_the_host() => Session.Dispatch(() =>
    {
        WrapperStrings.Resolver = key => $"‹{key}›";
        PropertyEditorWrapper row = new() { DataContext = ListOf() };

        ShownContent.WhileShown([row], _ =>
        {
            TextBox box = Assert.Single(row.GetVisualDescendants().OfType<TextBox>());
            Assert.Equal("‹NameNewItem›", ShownContent.PeerName(box));
            Assert.Equal("‹LabelAddItemPrompt›", box.PlaceholderText);
        });
    }, CancellationToken.None);

    private static StringArrayPropertyEditorViewModel ListOf(params string[] items)
    {
        StringArrayPropertyEditorViewModel list = new(new FakeEditorSchema(Path, EditorValueType.StringArray), FakeEditorScope.User);
        list.LoadFromValue(Value(items), FakeEditorScope.User);
        return list;
    }

    private static FakeEditorValue Value(params object?[] items) => new FakeEditorValue(Path).With(FakeEditorScope.User, items);

    private static Button[] RemoveButtonsOf(PropertyEditorWrapper row) =>
        [.. row.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("RemoveButton"))];

    /// <summary>The ids of the remove buttons, in the order the row shows them, each without the row's path.</summary>
    private static string[] IdsOf(PropertyEditorWrapper row) =>
    [
        .. RemoveButtonsOf(row).Select(button =>
        {
            string id = AutomationProperties.GetAutomationId(button) ?? "nothing";
            return id.StartsWith(Path, StringComparison.Ordinal) ? id[Path.Length..] : id;
        }),
    ];
}
