using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Styling;
using Bennewitz.Ninja.AppServices.AvaloniaUI.Localization;

namespace Bennewitz.Ninja.AppServices.AvaloniaUI.Dialogs;

/// <summary>
/// Names the parts the host's theme writes in a dialog's scroll viewers and text boxes: the scroll bars, their
/// buttons and their thumbs, and Semi's clear and reveal buttons (<c>plans/00012</c>, decisions 1 to 5).
/// </summary>
/// <remarks>
/// <para>
/// Semi and Fluent name a scroll bar's buttons and its thumb in English, whatever the host's language, leave the
/// bar with no name, and give none of them an automation id. Each part takes its name from
/// <see cref="DialogStrings"/>, read as the window is built, and its id from the control it is in and its role,
/// <c>DialogScroll#vscroll#up</c>, unique in the window by construction.
/// </para>
/// <para>
/// The control holds the styles itself, so they reach nothing outside it, and the host's other windows keep what
/// their theme gives them. Each selector starts by matching the control's id, so a scroll viewer's styles leave
/// alone the bars of a text box inside it, and a control given another id later keeps none of its parts' names.
/// ⚠ A value a control template sets gives way only to a style whose
/// selector has an activator: the match of the id is one, and a bar's <c>:horizontal</c> or <c>:vertical</c> is
/// another, where a type and a name are none.
/// </para>
/// <para>
/// A scroll bar and its parts take no tooltip, which would open over what is read while it is scrolled. A context
/// menu a theme gives a part stays the theme's.
/// </para>
/// </remarks>
internal static class DialogParts
{
    /// <summary>Gives <paramref name="viewer"/> its id, and its scroll bars and their parts their names and ids.</summary>
    internal static ScrollViewer Named(ScrollViewer viewer)
    {
        AutomationProperties.SetAutomationId(viewer, DialogAutomationIds.Scroll);
        NameBars(viewer, DialogAutomationIds.Scroll, selector => Holder(selector.OfType<ScrollViewer>(), DialogAutomationIds.Scroll));
        return viewer;
    }

    /// <summary>
    /// Gives the parts of <paramref name="box"/>, which has the id <paramref name="id"/>, their names and ids: its
    /// scroll bars and their parts, and its clear and reveal buttons, which take a tooltip too.
    /// </summary>
    internal static void Name(TextBox box, string id)
    {
        AutomationProperties.SetAutomationId(box, id);
        NameBars(box, id, selector => Box(selector).Template().OfType<ScrollViewer>());

        // Semi writes both in every text box and shows each for a style class the package never sets, so they are
        // named for a host whose style shows one (decision 4). Its reveal button is a toggle switch in some versions.
        string clear = DialogStrings.TipClearText, reveal = DialogStrings.TipRevealText;
        box.Styles.Add(Part(selector => Box(selector).Template().OfType<Button>().Name("PART_ClearButton"), clear, id + DialogAutomationIds.Clear, clear));
        box.Styles.Add(Part(selector => Box(selector).Template().Is<ToggleButton>().Name("PART_RevealButton"), reveal, id + DialogAutomationIds.Reveal, reveal));

        Selector Box(Selector? selector) => Holder(selector.OfType<TextBox>(), id);
    }

    /// <summary>
    /// Adds to <paramref name="holder"/> the styles of the two scroll bars of the scroll viewer
    /// <paramref name="viewer"/> selects, their ids beginning with <paramref name="id"/>.
    /// </summary>
    private static void NameBars(Control holder, string id, Func<Selector?, Selector> viewer)
    {
        NameBar(":horizontal", id + DialogAutomationIds.HorizontalBar, DialogStrings.NameScrollHorizontal,
        [
            ("PART_LineUpButton", DialogAutomationIds.Left, DialogStrings.NameScrollColumnLeft),
            ("PART_PageUpButton", DialogAutomationIds.PageLeft, DialogStrings.NameScrollPageLeft),
            ("PART_PageDownButton", DialogAutomationIds.PageRight, DialogStrings.NameScrollPageRight),
            ("PART_LineDownButton", DialogAutomationIds.Right, DialogStrings.NameScrollColumnRight),
        ]);
        NameBar(":vertical", id + DialogAutomationIds.VerticalBar, DialogStrings.NameScrollVertical,
        [
            ("PART_LineUpButton", DialogAutomationIds.Up, DialogStrings.NameScrollLineUp),
            ("PART_PageUpButton", DialogAutomationIds.PageUp, DialogStrings.NameScrollPageUp),
            ("PART_PageDownButton", DialogAutomationIds.PageDown, DialogStrings.NameScrollPageDown),
            ("PART_LineDownButton", DialogAutomationIds.Down, DialogStrings.NameScrollLineDown),
        ]);

        void NameBar(string orientation, string barId, string name, (string Part, string Role, string Name)[] buttons)
        {
            holder.Styles.Add(Part(Bar, name, barId));
            foreach ((string part, string role, string buttonName) in buttons)
            {
                holder.Styles.Add(Part(selector => Bar(selector).Template().OfType<RepeatButton>().Name(part), buttonName, barId + role));
            }

            // By its type: Semi names its thumb and Fluent does not.
            holder.Styles.Add(Part(selector => Bar(selector).Template().OfType<Thumb>(), DialogStrings.NameScrollPosition, barId + DialogAutomationIds.Thumb));

            Selector Bar(Selector? selector) => viewer(selector).Template().OfType<ScrollBar>().Class(orientation);
        }
    }

    /// <summary>The control whose id is <paramref name="id"/>, a match that is an activator.</summary>
    private static Selector Holder(Selector type, string id) => type.PropertyEquals(AutomationProperties.AutomationIdProperty, id);

    private static Style Part(Func<Selector?, Selector> selector, string name, string id, string? tip = null)
    {
        Style style = new(selector);
        style.Setters.Add(new Setter(AutomationProperties.NameProperty, name));
        style.Setters.Add(new Setter(AutomationProperties.AutomationIdProperty, id));
        if (tip is not null)
        {
            style.Setters.Add(new Setter(ToolTip.TipProperty, tip));
        }

        return style;
    }
}
