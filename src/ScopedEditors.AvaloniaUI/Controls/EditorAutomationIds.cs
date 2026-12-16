using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

/// <summary>
/// The automation ids the package's controls give, by which a harness finds each control whatever words it shows
/// (<c>plans/00010</c>, decision 9).
/// </summary>
/// <remarks>
/// A control's own id is a constant, which a host's replaces, as a property row's path does. A part inside it takes that
/// id and then its role: <c>LinkifiedText#env:EDITOR_HOME</c>, or <c>settings.name#description#env:EDITOR_HOME</c> on a
/// row. A part that a theme's template writes in a control or a row of the package's takes the id of the nearest control
/// above it that has one, as <c>settings.mode#text#vscroll#up</c>, through <c>Themes/EditorControls.axaml</c>; in an
/// editor a host's template shows in a row, <see cref="Themes.EditorRowPass"/> gives it the same, after the row's path
/// where no control above it has an id. What the package adds to a host's grid takes the grid's id in the same way, or a
/// constant where it has none.
/// <para>
/// A horizontal scroll bar's roles are those of a view that runs from left to right. One that runs from right to left
/// mirrors the bar, so its <see cref="Left"/> button is at the right end, and scrolls there.
/// </para>
/// <para>
/// What the markup reads is public in a class that is not: Avalonia's XAML compiler finds no other field.
/// </para>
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

    /// <summary>The role of the text inside a control, or of the box a person types in inside another control.</summary>
    public const string Text = "#text";

    /// <summary>The role of a link, which its address follows.</summary>
    internal const string Link = "#link";

    /// <summary>The role of an environment variable's link, which its name follows.</summary>
    internal const string EnvVar = "#env";

    /// <summary>The role of the button that takes an item out of a list, which the item follows.</summary>
    internal const string Remove = "#remove";

    // The roles of the parts a theme's template writes, as plans/00010's table gives them.

    /// <summary>The role of the button that empties a box.</summary>
    public const string Clear = "#clear";

    /// <summary>The role of the button that shows or hides what a box holds.</summary>
    public const string Reveal = "#reveal";

    /// <summary>The role of the button that raises a value.</summary>
    public const string Increase = "#increase";

    /// <summary>The role of the button that lowers a value.</summary>
    public const string Decrease = "#decrease";

    /// <summary>The role of an auto-complete box's list; <c>#suggestions</c> is that of the button beside the box.</summary>
    public const string SuggestionList = "#suggestion-list";

    /// <summary>The role of an expander's header.</summary>
    public const string Header = "#header";

    /// <summary>The role of a horizontal scroll bar.</summary>
    public const string HorizontalScroll = "#hscroll";

    /// <summary>The role of a vertical scroll bar.</summary>
    public const string VerticalScroll = "#vscroll";

    /// <summary>The role of the button at a horizontal scroll bar's left end.</summary>
    public const string Left = "#left";

    /// <summary>The role of a horizontal scroll bar's track to the left of its thumb.</summary>
    public const string PageLeft = "#page-left";

    /// <summary>The role of a horizontal scroll bar's track to the right of its thumb.</summary>
    public const string PageRight = "#page-right";

    /// <summary>The role of the button at a horizontal scroll bar's right end.</summary>
    public const string Right = "#right";

    /// <summary>The role of the button at a vertical scroll bar's top.</summary>
    public const string Up = "#up";

    /// <summary>The role of a vertical scroll bar's track above its thumb.</summary>
    public const string PageUp = "#page-up";

    /// <summary>The role of a vertical scroll bar's track below its thumb.</summary>
    public const string PageDown = "#page-down";

    /// <summary>The role of the button at a vertical scroll bar's foot.</summary>
    public const string Down = "#down";

    /// <summary>The role of a scroll bar's thumb.</summary>
    public const string Thumb = "#thumb";

    /// <summary>The role of the button at the top of a menu taller than its window.</summary>
    public const string ScrollUp = "#scroll-up";

    /// <summary>The role of the button at the foot of a menu taller than its window.</summary>
    public const string ScrollDown = "#scroll-down";

    // The roles only a host's editor has a part for, which Themes/EditorRowPass.cs gives.

    /// <summary>The role of the button that shows the period, the page or the item before.</summary>
    internal const string Previous = "#previous";

    /// <summary>The role of the button that shows the period, the page or the item after.</summary>
    internal const string Next = "#next";

    /// <summary>The role of the button that opens a date or a time picker.</summary>
    internal const string Open = "#open";

    /// <summary>The role of the button over a date picker's months that selects the one before.</summary>
    internal const string MonthUp = "#month-up";

    /// <summary>The role of the button under a date picker's months that selects the one after.</summary>
    internal const string MonthDown = "#month-down";

    /// <summary>The role of the button over a date picker's days that selects the one before.</summary>
    internal const string DayUp = "#day-up";

    /// <summary>The role of the button under a date picker's days that selects the one after.</summary>
    internal const string DayDown = "#day-down";

    /// <summary>The role of the button over a date picker's years that selects the one before.</summary>
    internal const string YearUp = "#year-up";

    /// <summary>The role of the button under a date picker's years that selects the one after.</summary>
    internal const string YearDown = "#year-down";

    /// <summary>The role of the button over a time picker's hours that selects the one before.</summary>
    internal const string HourUp = "#hour-up";

    /// <summary>The role of the button under a time picker's hours that selects the one after.</summary>
    internal const string HourDown = "#hour-down";

    /// <summary>The role of the button over a time picker's minutes that selects the one before.</summary>
    internal const string MinuteUp = "#minute-up";

    /// <summary>The role of the button under a time picker's minutes that selects the one after.</summary>
    internal const string MinuteDown = "#minute-down";

    /// <summary>The role of the button over a time picker's seconds that selects the one before.</summary>
    internal const string SecondUp = "#second-up";

    /// <summary>The role of the button under a time picker's seconds that selects the one after.</summary>
    internal const string SecondDown = "#second-down";

    /// <summary>The role of the button over a time picker's two halves of the day that selects the one before.</summary>
    internal const string PeriodUp = "#period-up";

    /// <summary>The role of the button under a time picker's two halves of the day that selects the one after.</summary>
    internal const string PeriodDown = "#period-down";

    /// <summary>The role of the button that takes the date or the time a picker shows.</summary>
    internal const string Accept = "#accept";

    /// <summary>The role of the button that closes a picker and leaves its date or time as it was.</summary>
    internal const string Dismiss = "#dismiss";

    /// <summary>The role of a split button's first button, which acts as the control does.</summary>
    internal const string Primary = "#primary";

    /// <summary>The role of the button that shows what a control has no room for: a split button's second, a command bar's.</summary>
    internal const string More = "#more";

    /// <summary>The role of a pager's list of pages.</summary>
    internal const string Pages = "#pages";

    /// <summary>The role of a carousel's list of its items.</summary>
    internal const string Items = "#items";

    /// <summary>The role of the button that expands or collapses an item, which the text the item's header shows follows.</summary>
    internal const string Expand = "#expand";

    /// <summary>The role of the grip that resizes a column, which the text the column's header shows follows.</summary>
    internal const string Resize = "#resize";

    /// <summary>The role of a drawer page's toggle in its compact pane.</summary>
    internal const string DrawerCompact = "#drawer-compact";

    /// <summary>The role of a drawer page's toggle in its top bar.</summary>
    internal const string DrawerTop = "#drawer-top";

    /// <summary>The role of a drawer page's toggle in its bottom bar.</summary>
    internal const string DrawerBottom = "#drawer-bottom";

    /// <summary>The role of a navigation page's back button.</summary>
    internal const string Back = "#back";

    /// <summary>
    /// A part's id, from the id of the control it is in and, as the parameter, its role. A control with no id gives its
    /// parts none, since the role alone would repeat in every such control.
    /// </summary>
    public static readonly IValueConverter Part =
        new FuncValueConverter<string?, string?, string?>(static (id, role) => string.IsNullOrEmpty(id) ? null : id + role);

    /// <summary>
    /// What the ids of a control's parts begin with, where the control has no id of its own to give them: the menu
    /// <see cref="Behaviors.CopyValue"/> builds has its grid's.
    /// </summary>
    public static readonly AttachedProperty<string?> PrefixProperty =
        AvaloniaProperty.RegisterAttached<Control, string?>("Prefix", typeof(EditorAutomationIds));

    /// <summary>What the ids of <paramref name="control"/>'s parts begin with, or null.</summary>
    public static string? GetPrefix(Control control) => control.GetValue(PrefixProperty);

    /// <summary>Gives <paramref name="control"/> what the ids of its parts begin with.</summary>
    public static void SetPrefix(Control control, string? value) => control.SetValue(PrefixProperty, value);

    /// <summary>
    /// The role of the item a container shows, which a part in the container takes into its id: <c>#remove:a</c> for the
    /// button that takes the item out, or <c>#remove2:a</c> in the container of the second item equal to it.
    /// </summary>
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
    internal static string Numbered(string role, int place, string value) => $"{Numbered(role, place)}:{value}";

    /// <summary>
    /// <paramref name="role"/> for the <paramref name="place"/>th part that has it under one id: the first takes it as it is,
    /// <c>#clear</c>, and each after it its place too, from 2, <c>#clear2</c>.
    /// </summary>
    internal static string Numbered(string role, int place) =>
        place == 1 ? role : string.Create(CultureInfo.InvariantCulture, $"{role}{place}");

    /// <summary>
    /// Numbers the roles of a control that builds its parts in order, each as <see cref="Numbered(string, int, string)"/> has it.
    /// </summary>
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
