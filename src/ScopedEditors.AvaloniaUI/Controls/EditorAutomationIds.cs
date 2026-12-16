using System.Globalization;
using Avalonia;
using Avalonia.Controls;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

/// <summary>
/// The automation ids the package's controls give, by which a harness finds each control whatever words it shows
/// (<c>plans/00010</c>, decision 9).
/// </summary>
/// <remarks>
/// A control's own id is a constant, which a host's replaces, as a property row's path does. A part inside it takes that
/// id and then its role: <c>LinkifiedText#env:EDITOR_HOME</c>, or <c>settings.name#description#env:EDITOR_HOME</c> on a
/// row. What the package adds to a host's grid takes the grid's id in the same way, or a constant where it has none.
/// </remarks>
internal static class EditorAutomationIds
{
    /// <summary>A <see cref="LinkifiedTextBlock"/>'s own.</summary>
    internal const string LinkifiedText = "LinkifiedText";

    /// <summary>A <see cref="JsonHighlightBlock"/>'s own.</summary>
    internal const string JsonHighlight = "JsonHighlight";

    /// <summary>What stands for the id of a grid that has none, in the id of what <see cref="Behaviors.CopyValue"/> adds.</summary>
    internal const string CopyValue = "CopyValue";

    /// <summary>The role of the menu item by which <see cref="Behaviors.CopyValue"/> copies a cell's value.</summary>
    internal const string CopyValueItem = "#copy-value";

    /// <summary>The role of the text inside a control.</summary>
    internal const string Text = "#text";

    /// <summary>The role of a link, which its address follows.</summary>
    internal const string Link = "#link";

    /// <summary>The role of an environment variable's link, which its name follows.</summary>
    internal const string EnvVar = "#env";

    /// <summary>The role of the button that takes an item out of a list, which the item follows.</summary>
    internal const string Remove = "#remove";

    /// <summary>
    /// The role of the item a container shows, which a part in the container takes into its id: <c>#remove:a</c> for the
    /// button that takes the item out, or <c>#remove2:a</c> in the container of the second item equal to it.
    /// </summary>
    /// <remarks>
    /// Public in a class that is not: Avalonia's XAML compiler finds no other field, and the markup binds to it.
    /// </remarks>
    public static readonly AttachedProperty<string?> RoleProperty =
        AvaloniaProperty.RegisterAttached<Control, string?>("Role", typeof(EditorAutomationIds));

    /// <summary>The role of the item <paramref name="container"/> shows, or null.</summary>
    public static string? GetRole(Control container) => container.GetValue(RoleProperty);

    /// <summary>Gives <paramref name="container"/> the role of the item it shows.</summary>
    public static void SetRole(Control container, string? value) => container.SetValue(RoleProperty, value);

    /// <summary>
    /// The role of a part that has <paramref name="role"/> for <paramref name="value"/>, the <paramref name="place"/>th of
    /// its control that has it for that value, so that each id stays unique in the control: the first takes the role and
    /// the value, <c>#link:https://example.com</c>, and each after it its place too, from 2,
    /// <c>#link2:https://example.com</c>.
    /// </summary>
    internal static string Numbered(string role, int place, string value) =>
        place == 1 ? $"{role}:{value}" : string.Create(CultureInfo.InvariantCulture, $"{role}{place}:{value}");

    /// <summary>Numbers the roles of a control that builds its parts in order, each as <see cref="Numbered"/> has it.</summary>
    internal sealed class Sequence
    {
        private readonly Dictionary<(string Role, string Value), int> _given = [];

        /// <summary>The role of the next part that has <paramref name="role"/> for <paramref name="value"/>.</summary>
        internal string Next(string role, string value)
        {
            int place = _given.GetValueOrDefault((role, value)) + 1;
            _given[(role, value)] = place;
            return Numbered(role, place, value);
        }
    }
}
