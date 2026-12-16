using System.Globalization;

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

    /// <summary>
    /// Numbers the roles one control repeats for one value, so each id stays unique in it: the first takes the role and
    /// the value, <c>#link:https://example.com</c>, and each after it its place too, from 2, <c>#link2:https://example.com</c>.
    /// </summary>
    internal sealed class Sequence
    {
        private readonly Dictionary<string, int> _given = new(StringComparer.Ordinal);

        /// <summary>The role of the next part that has <paramref name="role"/> for <paramref name="value"/>.</summary>
        internal string Next(string role, string value)
        {
            string first = $"{role}:{value}";
            int place = _given.GetValueOrDefault(first) + 1;
            _given[first] = place;
            return place == 1 ? first : string.Create(CultureInfo.InvariantCulture, $"{role}{place}:{value}");
        }
    }
}
