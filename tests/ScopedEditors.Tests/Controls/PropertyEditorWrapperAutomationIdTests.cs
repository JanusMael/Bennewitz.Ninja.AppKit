using System.Reflection;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// The automation ids <c>PropertyEditorWrapper.axaml</c> declares resolve, on a rendered row, to the
/// property's schema path and the control's role: the strings a test or an agent searches by.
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
/// </remarks>
public sealed class PropertyEditorWrapperAutomationIdTests
{
    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    [Fact]
    public Task A_value_input_takes_the_path_and_the_description_and_the_reset_button_add_their_roles()
    {
        return Session.Dispatch(() =>
        {
            StringPropertyEditorViewModel vm = new(new FakeEditorSchema("settings.name"), FakeEditorScope.User);

            string[] ids = IdsOnARow(vm);

            MessageAssert.Equal(
                ["settings.name", "settings.name#description", "settings.name#reset"],
                ids,
                $"A string row declared these automation ids: {string.Join(", ", ids)}. Its text box "
                + "should take the property's path, its description the path and #description, and its "
                + "reset button the path and #reset.");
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
            [
                "settings.name",
                "settings.name#description",
                .. ofTheVariables,
                "settings.name#description#link:https://example.com/docs",
                "settings.name#reset",
            ],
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
                [
                    "settings.tags#add",
                    "settings.tags#description",
                    "settings.tags#new-item",
                    "settings.tags#remove2:a",
                    "settings.tags#remove:a",
                    "settings.tags#remove:b",
                    "settings.tags#reset",
                ],
                ids,
                $"An array row with the items a, b and a declared these automation ids: {string.Join(", ", ids)}. "
                + "Each remove button should take the path, #remove: and its item, the second a's #remove2: "
                + "and its item; a blank or repeated one means the MultiBinding no longer reaches the array's "
                + "view-model, or the role the wrapper gives the item's container.");
        }, CancellationToken.None);
    }

    /// <summary>
    /// Renders one row for <paramref name="vm"/>, in a window that has the contract <paramref name="variables"/>, and
    /// returns every non-blank automation id on it, in ordinal order. A hidden control still counts: its id is declared
    /// whether or not it is shown.
    /// </summary>
    private static string[] IdsOnARow(PropertyEditorViewModel vm, IEnvVarLinks? variables = null)
    {
        PropertyEditorWrapper row = new() { DataContext = vm };
        Window window = new() { Width = 800, Height = 400, Content = row };
        LinkifiedTextBlock.SetEnvVarLinks(window, variables);
        window.Show();

        try
        {
            return
            [
                .. row.GetVisualDescendants()
                    .OfType<Control>()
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
