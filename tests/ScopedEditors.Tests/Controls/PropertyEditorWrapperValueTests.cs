using System.Reflection;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// A closed strict-enum combo box reads its value to UI Automation as the settings spell it (<c>plans/00010</c>,
/// step 2), not as the option's record prints itself.
/// </summary>
/// <remarks>
/// Closed, a combo box has realized none of its items, so Avalonia 12.1.3's <c>ComboBoxAutomationPeer</c> reads its
/// value from a peer it makes for the selection, which names an item that is no control by the item's
/// <c>ToString()</c>: <see cref="EnumOption"/>'s, which gives its value. The option shown here carries a
/// description, so a record's own <c>ToString()</c>, which prints every member, could not pass for the value.
/// </remarks>
public sealed class PropertyEditorWrapperValueTests
{
    private const string Path = "settings.speed";

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    [Fact]
    public Task A_closed_strict_enum_combo_box_reads_its_value()
    {
        return Session.Dispatch(() =>
        {
            FakeEditorSchema schema = new(Path, EditorValueType.Enum)
            {
                Title = "Speed",
                EnumValues = ["fast", "safe"],
                EnumValueDescriptions = new Dictionary<string, string> { ["safe"] = "Asks before each change." },
            };
            EnumPropertyEditorViewModel editor = new(schema, FakeEditorScope.User);
            editor.LoadFromValue(new FakeEditorValue(Path).With(FakeEditorScope.User, "safe"), FakeEditorScope.User);
            PropertyEditorWrapper wrapper = new() { DataContext = editor };
            Window window = new() { Width = 800, Height = 400, Content = wrapper };
            window.Show();

            try
            {
                ComboBox combo = Assert.Single(
                    wrapper.GetVisualDescendants().OfType<ComboBox>(),
                    c => string.Equals(AutomationProperties.GetAutomationId(c), Path, StringComparison.Ordinal));
                Assert.True(combo.IsEffectivelyVisible, "The strict enum's combo box is not the one shown, so this reads nothing a person meets.");
                Assert.False(combo.IsDropDownOpen);
                EnumOption selected = Assert.IsType<EnumOption>(combo.SelectedItem);
                Assert.Equal(("safe", "Asks before each change."), (selected.Value, selected.Description));

                IValueProvider value = Assert.IsAssignableFrom<IValueProvider>(ControlAutomationPeer.CreatePeerForElement(combo));

                Assert.Equal("safe", value.Value);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }
}
