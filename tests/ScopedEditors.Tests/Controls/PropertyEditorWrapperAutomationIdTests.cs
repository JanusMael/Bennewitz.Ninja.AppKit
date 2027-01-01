using System.Reflection;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// The automation ids <c>PropertyEditorWrapper.axaml</c> declares resolve, on a rendered row, to the
/// property's schema path and the control's role: the strings a test or an agent searches by. The parts a theme
/// writes in the row add their own roles to the id of the control they are in.
/// </summary>
/// <remarks>
/// <para>
/// ⚠ <b>The markup rule cannot see this.</b> <c>AxamlAutomationIdCoverageTests</c>, XamlQuality's
/// <c>BNXQ1007</c>, shows that each control declares an id, bound or not. A binding that resolves to
/// nothing, or to the same string on every row, passes it. So a row is built for real and its ids
/// are read back.
/// </para>
/// <para>
/// ⭐ The array case exercises an id that is not a plain binding: an item's remove button takes
/// the row's path from the array's view-model, one <c>ItemsControl</c> up, and its role, which holds
/// the item and its place among the items equal to it, from the item's container, through a
/// <c>MultiBinding</c>. A description's links are another: the row binds the description's id once
/// the description has built its links, and each link's id follows it.
/// </para>
/// <para>
/// The rows are under Semi, whose text boxes hold a clear and a reveal button. <c>ThemePartTests</c> holds each part's id
/// beside its name and its tooltip, under Fluent too.
/// </para>
/// </remarks>
public sealed class PropertyEditorWrapperAutomationIdTests
{
    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    [Fact]
    public Task A_value_input_takes_the_path_and_the_description_the_link_and_the_reset_button_add_their_roles()
    {
        return Session.Dispatch(() =>
        {
            StringPropertyEditorViewModel vm = new(new FakeEditorSchema("settings.name"), FakeEditorScope.User);

            string[] ids = IdsOnARow(vm);

            MessageAssert.Equal(
                InOrder(
                [
                    "settings.name", .. PartsOf("settings.name"), "settings.name#description", "settings.name#header-action", "settings.name#reset",
                ]),
                ids,
                $"A string row declared these automation ids: {string.Join(", ", ids)}. Its text box "
                + "should take the property's path, each part of the box the path and its role, its description "
                + "the path and #description, the link beside its name the path and #header-action, and its reset "
                + "button the path and #reset.");
        }, CancellationToken.None);
    }

    /// <summary>
    /// Each link of a row's description takes the description's id and its own role, a variable the description names twice
    /// numbered from the second: where the window has a contract for variables, whose arrival builds the links again, and
    /// where it has none, so that an address's link stands from before the row bound the description's id.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task A_description_s_links_take_the_description_s_id_and_their_own_roles(bool variables) => Session.Dispatch(() =>
    {
        FakeEditorSchema schema = new("settings.name") { Description = "Read from A_B and A_B, see https://example.com/docs" };
        StringPropertyEditorViewModel vm = new(schema, FakeEditorScope.User);

        string[] ofTheVariables = variables ? ["settings.name#description#env2:A_B", "settings.name#description#env:A_B"] : [];
        Assert.Equal(
            InOrder(
            [
                "settings.name",
                .. PartsOf("settings.name"),
                "settings.name#description",
                .. ofTheVariables,
                "settings.name#description#link:https://example.com/docs",
                "settings.name#header-action",
                "settings.name#reset",
            ]),
            IdsOnARow(vm, variables ? new FakeEnvVarLinks() : null));
    }, CancellationToken.None);

    [Fact]
    public Task An_array_item_s_remove_button_takes_the_path_and_the_item_an_equal_item_s_numbered()
    {
        return Session.Dispatch(() =>
        {
            StringArrayPropertyEditorViewModel vm =
                new(new FakeEditorSchema("settings.tags", EditorValueType.StringArray), FakeEditorScope.User);
            vm.LoadFromValue(
                new FakeEditorValue("settings.tags").With(FakeEditorScope.User, new object?[] { "a", "b", "a" }),
                FakeEditorScope.User);

            string[] ids = IdsOnARow(vm);

            MessageAssert.Equal(
                InOrder(
                [
                    "settings.tags#add",
                    "settings.tags#description",
                    "settings.tags#header-action",
                    "settings.tags#new-item",
                    .. PartsOf("settings.tags#new-item"),
                    "settings.tags#remove2:a",
                    "settings.tags#remove:a",
                    "settings.tags#remove:b",
                    "settings.tags#reset",
                ]),
                ids,
                $"An array row with the items a, b and a declared these automation ids: {string.Join(", ", ids)}. "
                + "Each remove button should take the path, #remove: and its item, the second a's #remove2: "
                + "and its item; a blank or repeated one means the MultiBinding no longer reaches the array's "
                + "view-model, or the role the wrapper gives the item's container.");
        }, CancellationToken.None);
    }

    /// <summary>
    /// An enumeration's row holds a combo box and an auto-complete box and shows one of them. The combo box takes the path and
    /// the other the path and <c>#free-form</c>, so no id of the row's, or of a part in either, is there twice. Here both are
    /// shown.
    /// </summary>
    [Theory]
    [InlineData("StrictEnum")]
    [InlineData("FreeFormEnum")]
    public Task An_enumeration_s_two_inputs_and_the_parts_in_each_have_ids_of_their_own(string kind) => Session.Dispatch(() =>
    {
        string[] ids = IdsOnARow(EditorKinds.Editor(kind, "settings.mode"), bothInputs: true);

        Assert.Equal(
            InOrder(
            [
                "settings.mode",
                "settings.mode#text",
                .. BarsOf("settings.mode#text"),
                "settings.mode#clear",
                .. BarsOf("settings.mode"),
                "settings.mode#free-form",
                "settings.mode#free-form#text",
                .. PartsOf("settings.mode#free-form#text"),
                "settings.mode#free-form#suggestion-list",
                .. BarsOf("settings.mode#free-form#suggestion-list"),
                "settings.mode#suggestions",
                "settings.mode#description",
                "settings.mode#header-action",
                "settings.mode#reset",
            ]),
            ids);
        Assert.Equal(ids.Distinct(), ids);
    }, CancellationToken.None);

    /// <summary>The ids of the parts of the text box whose own is <paramref name="box"/>.</summary>
    private static string[] PartsOf(string box) => [.. ThemeParts.OfATextBox(box, HostTheme.Semi).Select(part => part.Id!)];

    /// <summary>The ids of the bars, and their parts, of the view that scrolls in the control whose id is <paramref name="scrolled"/>.</summary>
    private static string[] BarsOf(string scrolled) => [.. ThemeParts.OfAScrollingView(scrolled).Select(part => part.Id!)];

    private static string[] InOrder(string[] ids) => [.. ids.Order(StringComparer.Ordinal)];

    /// <summary>
    /// Renders one row for <paramref name="vm"/>, in a window that has the contract <paramref name="variables"/>, shows
    /// each part a theme hides in it, and returns every non-blank automation id on it, a popup's included, in ordinal
    /// order. A control the row hides still counts: its id is declared whether or not it is shown. The parts of an
    /// enumeration's other input are there only once <paramref name="bothInputs"/> shows it.
    /// </summary>
    private static string[] IdsOnARow(PropertyEditorViewModel vm, IEnvVarLinks? variables = null, bool bothInputs = false)
    {
        PropertyEditorWrapper row = new() { DataContext = vm };
        Window window = new() { Width = 800, Height = 400, Content = row };
        LinkifiedTextBlock.SetEnvVarLinks(window, variables);
        window.Show();

        try
        {
            if (bothInputs)
            {
                ContentControl editor = Assert.Single(row.GetVisualDescendants().OfType<ContentControl>(), c => c.Classes.Contains("PropertyInput"));
                foreach (Control hidden in editor.GetVisualDescendants().OfType<Control>())
                {
                    hidden.IsVisible = true;
                }

                Dispatcher.UIThread.RunJobs();
            }

            ThemeParts.ShowEach(row);
            return
            [
                .. ThemeParts.Under(row)
                    .Select(c => AutomationProperties.GetAutomationId(c))
                    .Where(id => !string.IsNullOrWhiteSpace(id))
                    .Select(id => id!)
                    .Order(StringComparer.Ordinal),
            ];
        }
        finally
        {
            window.Close();
        }
    }
}
