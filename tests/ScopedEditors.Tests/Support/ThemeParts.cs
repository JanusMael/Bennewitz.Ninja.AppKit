using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>
/// The interactive parts a theme's templates write in the package's rows and controls, as a test finds them in what it
/// shows, and as the table of roles in <c>plans/00010</c> has them.
/// </summary>
/// <remarks>
/// <para>
/// They are found by their types, never by what the package knows of, so a part a raise of Semi or of Avalonia adds fails
/// the tests until the package names it.
/// </para>
/// <para>
/// ⚠ A control's template is applied as the control is measured, and what is hidden is not measured: what a theme hides,
/// a scroll bar among them, has no parts of its own until it is shown, and neither has what a closed popup holds.
/// <see cref="ShowEach"/> shows them all first.
/// </para>
/// <para>
/// The ids and the keys of the words are written out here, as a host's tests write the ids, and never read from the
/// package's constants, so one whose value changes fails a test.
/// </para>
/// <para>
/// ⚠ Two parts that had each other's id and words would be a whole set still, and a test that compares the sets would pass.
/// So <see cref="Read"/> also holds each id to the part its role says it is, by what both themes' templates call that part.
/// </para>
/// </remarks>
internal static class ThemeParts
{
    /// <summary>What a part is found by and read as: its id, the name its peer gives, and its tooltip.</summary>
    internal sealed record Part(string? Id, string? Name, object? Tip);

    /// <summary>A control's own template under another name, so that it is applied again.</summary>
    internal sealed class Again(IControlTemplate template) : IControlTemplate
    {
        public TemplateResult<Control>? Build(TemplatedControl control) => template.Build(control);
    }

    /// <summary>
    /// Whether a control is the part of each role: mostly by its name in both themes' templates, by which its control's own
    /// code finds it and gives it what it does, a scroll bar's <c>PART_LineUpButton</c> among them, which is the one at the top
    /// and the one at the left. Fluent's two buttons of a text box are told by their themes, and what no template names by its
    /// place.
    /// </summary>
    private static readonly Dictionary<string, Func<Control, bool>> Roles = new(StringComparer.Ordinal)
    {
        ["#text"] = static part => part.Name is "PART_TextBox" or "PART_EditableTextBox",
        ["#clear"] = static part => part.Name is "PART_ClearButton" or "ClearButton" || IsFluents(part, "FluentTextBoxButton"),
        ["#reveal"] = static part => part.Name == "PART_RevealButton" || IsFluents(part, "FluentTextBoxToggleButton"),
        ["#increase"] = static part => part.Name == "PART_IncreaseButton",
        ["#decrease"] = static part => part.Name == "PART_DecreaseButton",
        ["#suggestion-list"] = static part => part.Name == "PART_SelectingItemsControl",
        ["#header"] = static part => part.Name is "ExpanderHeader" or "PART_HeaderButton",
        ["#scroll-up"] = static part => DockPanel.GetDock(part) == Dock.Top,
        ["#scroll-down"] = static part => DockPanel.GetDock(part) == Dock.Bottom,
        ["#hscroll"] = static part => part is ScrollBar { Orientation: Orientation.Horizontal },
        ["#left"] = static part => IsIn(part, Orientation.Horizontal, "PART_LineUpButton"),
        ["#page-left"] = static part => IsIn(part, Orientation.Horizontal, "PART_PageUpButton"),
        ["#page-right"] = static part => IsIn(part, Orientation.Horizontal, "PART_PageDownButton"),
        ["#right"] = static part => IsIn(part, Orientation.Horizontal, "PART_LineDownButton"),
        ["#vscroll"] = static part => part is ScrollBar { Orientation: Orientation.Vertical },
        ["#up"] = static part => IsIn(part, Orientation.Vertical, "PART_LineUpButton"),
        ["#page-up"] = static part => IsIn(part, Orientation.Vertical, "PART_PageUpButton"),
        ["#page-down"] = static part => IsIn(part, Orientation.Vertical, "PART_PageDownButton"),
        ["#down"] = static part => IsIn(part, Orientation.Vertical, "PART_LineDownButton"),
        ["#thumb"] = static part => part is Thumb,
        ["#previous"] = static part => part.Name == "PART_PreviousButton" || IsInACarousel(part, column: 0),
        ["#next"] = static part => part.Name == "PART_NextButton" || IsInACarousel(part, column: 2),
        ["#open"] = static part => part.Name is "PART_FlyoutButton" or "PART_Button",
        ["#month-up"] = static part => part.Name == "PART_MonthUpButton",
        ["#month-down"] = static part => part.Name == "PART_MonthDownButton",
        ["#day-up"] = static part => part.Name == "PART_DayUpButton",
        ["#day-down"] = static part => part.Name == "PART_DayDownButton",
        ["#year-up"] = static part => part.Name == "PART_YearUpButton",
        ["#year-down"] = static part => part.Name == "PART_YearDownButton",
        ["#hour-up"] = static part => part.Name == "PART_HourUpButton",
        ["#hour-down"] = static part => part.Name == "PART_HourDownButton",
        ["#minute-up"] = static part => part.Name == "PART_MinuteUpButton",
        ["#minute-down"] = static part => part.Name == "PART_MinuteDownButton",
        ["#second-up"] = static part => part.Name == "PART_SecondUpButton",
        ["#second-down"] = static part => part.Name == "PART_SecondDownButton",
        ["#period-up"] = static part => part.Name == "PART_PeriodUpButton",
        ["#period-down"] = static part => part.Name == "PART_PeriodDownButton",
        ["#accept"] = static part => part.Name == "PART_AcceptButton",
        ["#dismiss"] = static part => part.Name == "PART_DismissButton",
        ["#primary"] = static part => part.Name == "PART_PrimaryButton",
        ["#more"] = static part => part.Name is "PART_SecondaryButton" or "PART_OverflowButton",
        ["#pages"] = static part => part.Name == "PART_PipsPagerList",
        ["#items"] = static part => part.Name == "PART_ItemsPresenter2",
        ["#expand"] = static part => part.Name is "PART_ExpandCollapseChevron" or "PART_ExpanderButton",
        ["#resize"] = static part => part.Name == "PART_Resizer",
        ["#drawer-compact"] = static part => part.Name == "PART_CompactPaneToggle",
        ["#drawer-top"] = static part => part.Name == "PART_PaneButton",
        ["#drawer-bottom"] = static part => part.Name == "PART_BottomPaneButton",
        ["#back"] = static part => part.Name == "PART_BackButton",
    };

    // -----------------------------------------------------------------------
    // Finding them
    // -----------------------------------------------------------------------

    /// <summary>
    /// Shows each part a theme hides in <paramref name="shown"/>, both bars of each view that scrolls, and what each popup
    /// holds. What the package's own markup hides, as the one of an enumeration's two inputs its row leaves out, stays
    /// hidden.
    /// </summary>
    /// <remarks>
    /// The popups are opened one after the other: an auto-complete box closes its list as the focus leaves it, which a
    /// combo box's list takes. What a popup held stays as it was shown once it has closed.
    /// </remarks>
    internal static void ShowEach(Control shown)
    {
        ShowPartsOf(shown);
        foreach (Control input in Under(shown).Where(control => control is ComboBox or AutoCompleteBox && control.IsEffectivelyVisible).ToArray())
        {
            if (input is ComboBox combo)
            {
                combo.IsDropDownOpen = true;
            }
            else
            {
                ((AutoCompleteBox)input).IsDropDownOpen = true;
            }

            Dispatcher.UIThread.RunJobs();
            Assert.Contains(Under(input).OfType<Popup>(), popup => popup.IsOpen);
            ShowPartsOf(input);
        }
    }

    /// <summary>Shows each part a theme hides in <paramref name="shown"/> and both bars of each view that scrolls, and opens nothing.</summary>
    internal static void ShowPartsOf(Control shown)
    {
        // What is shown may hold parts of its own, as a list its bars, and a bar its buttons: once more until nothing is
        // added.
        int before;
        int now = 0;
        do
        {
            before = now;
            foreach (Control control in Under(shown).ToArray())
            {
                Show(control);
            }

            Dispatcher.UIThread.RunJobs();
            now = Under(shown).Count();
        }
        while (now != before);
    }

    /// <summary>The interactive parts of a theme's in <paramref name="shown"/>, in no order a test may rely on.</summary>
    internal static Part[] In(Control shown) => [.. ControlsIn(shown).Select(Read)];

    /// <summary>The same parts, each as the control it is.</summary>
    internal static Control[] ControlsIn(Control shown) =>
        [.. Under(shown).Where(control => control.TemplatedParent is not null && IsInteractive(control))];

    /// <summary>What <paramref name="part"/> is found by and read as, its id held to the part its role says it is.</summary>
    internal static Part Read(Control part)
    {
        string? id = AutomationProperties.GetAutomationId(part);
        if (id?.LastIndexOf('#') is >= 0 and int at)
        {
            // A place and what an item's header shows may follow the role: "#vscroll2", "#expand:Models".
            string role = new([.. id[at..].TakeWhile(static letter => letter is '#' or '-' || char.IsAsciiLetterLower(letter))]);
            Assert.True(Roles.TryGetValue(role, out Func<Control, bool>? isIt), $"No part has the role {role}, which the id {id} ends with.");
            Assert.True(isIt(part), $"The id {id} is on a {part.GetType().Name} its theme calls '{part.Name}'.");
        }

        return new Part(id, ShownContent.PeerName(part), ToolTip.GetTip(part));
    }

    /// <summary>The parts by their ids, then by their names, since the two themes write them in orders of their own.</summary>
    internal static Part[] InOrder(IEnumerable<Part> parts) =>
        [.. parts.OrderBy(part => part.Id, StringComparer.Ordinal).ThenBy(part => part.Name, StringComparer.Ordinal).ThenBy(part => $"{part.Tip}", StringComparer.Ordinal)];

    /// <summary>Each control in <paramref name="shown"/>, itself included, what each popup in it holds too.</summary>
    internal static IEnumerable<Control> Under(Control shown)
    {
        return From(shown).OfType<Control>().Distinct();

        static IEnumerable<Visual> From(Visual visual)
        {
            IEnumerable<Visual> held = visual is Popup { Child: { } child }
                ? visual.GetVisualChildren().Append(child)
                : visual.GetVisualChildren();
            return held.SelectMany(From).Prepend(visual);
        }
    }

    /// <summary>
    /// Whether <paramref name="control"/> is of a type a person acts on: those AppServices' walker counts, a button of any
    /// kind among them, and a scroll bar and its thumb.
    /// </summary>
    internal static bool IsInteractive(Control control) =>
        control is Button or TextBox or ComboBox or ListBox or MenuItem or Slider or NumericUpDown or AutoCompleteBox
            or DatePicker or TimePicker or CalendarDatePicker or SelectableTextBlock or ScrollBar or Thumb;

    /// <summary>
    /// The text box Fluent put <paramref name="part"/> in, where it is the clear or the reveal button a style of Fluent's makes: it
    /// has no templated parent, and its control theme tells it from a host's. Null for anything else.
    /// </summary>
    internal static TextBox? BoxFluentPutIn(Control part) =>
        part.TemplatedParent is null && part.FindAncestorOfType<TextBox>() is { } box && box.InnerRightContent == part
        && (IsFluents(part, "FluentTextBoxButton") || IsFluents(part, "FluentTextBoxToggleButton"))
            ? box
            : null;

    /// <summary>Whether <paramref name="part"/> is what a scroll bar of <paramref name="orientation"/> calls <paramref name="name"/>.</summary>
    private static bool IsIn(Control part, Orientation orientation, string name) =>
        part.Name == name && part.TemplatedParent is ScrollBar bar && bar.Orientation == orientation;

    /// <summary>Whether <paramref name="part"/> holds the control theme Fluent declares under <paramref name="key"/>.</summary>
    private static bool IsFluents(Control part, string key) =>
        part.Theme is { } theme && Application.Current!.TryFindResource(key, part.ActualThemeVariant, out object? fluents) && ReferenceEquals(theme, fluents);

    /// <summary>Whether <paramref name="part"/> is the button in that <paramref name="column"/> of Semi's opt-in carousel, which names neither.</summary>
    private static bool IsInACarousel(Control part, int column) =>
        part is Button { TemplatedParent: Carousel } && Grid.GetColumn(part) == column;

    private static void Show(Control control)
    {
        if (control.TemplatedParent is not null)
        {
            control.IsVisible = true;
        }

        if (control is ScrollViewer or TextBox or ComboBox or ListBox)
        {
            ScrollViewer.SetHorizontalScrollBarVisibility(control, ScrollBarVisibility.Visible);
            ScrollViewer.SetVerticalScrollBarVisibility(control, ScrollBarVisibility.Visible);
        }
    }

    // -----------------------------------------------------------------------
    // What the plan's table gives them, in the words of a host whose resolver puts each key in brackets
    // -----------------------------------------------------------------------

    /// <summary>A host's words that tell which key each came from: the key in brackets.</summary>
    internal static string InBrackets(string key) => $"[{key}]";

    /// <summary>
    /// The parts of a text box whose id is <paramref name="box"/>: its two bars and their parts and, under Semi, whose
    /// template alone holds them, its clear and its reveal button.
    /// </summary>
    internal static Part[] OfATextBox(string box, HostTheme theme) =>
    [
        .. OfAScrollingView(box),
        .. theme == HostTheme.Semi
            ? (Part[])[new(box + "#clear", "[TipClearText]", "[TipClearText]"), new(box + "#reveal", "[TipRevealText]", "[TipRevealText]")]
            : [],
    ];

    /// <summary>
    /// The two bars of a view that scrolls, each with its buttons and its thumb, in the control whose id is
    /// <paramref name="scrolled"/>: none has a tooltip.
    /// </summary>
    internal static Part[] OfAScrollingView(string scrolled) =>
    [
        new(scrolled + "#hscroll", "[NameScrollHorizontal]", null),
        new(scrolled + "#hscroll#left", "[NameScrollColumnLeft]", null),
        new(scrolled + "#hscroll#page-left", "[NameScrollPageLeft]", null),
        new(scrolled + "#hscroll#thumb", "[NameScrollPosition]", null),
        new(scrolled + "#hscroll#page-right", "[NameScrollPageRight]", null),
        new(scrolled + "#hscroll#right", "[NameScrollColumnRight]", null),
        new(scrolled + "#vscroll", "[NameScrollVertical]", null),
        new(scrolled + "#vscroll#up", "[NameScrollLineUp]", null),
        new(scrolled + "#vscroll#page-up", "[NameScrollPageUp]", null),
        new(scrolled + "#vscroll#thumb", "[NameScrollPosition]", null),
        new(scrolled + "#vscroll#page-down", "[NameScrollPageDown]", null),
        new(scrolled + "#vscroll#down", "[NameScrollLineDown]", null),
    ];

    /// <summary>
    /// The parts of the editor of <paramref name="kind"/> in the row of the property at <paramref name="path"/>, whose
    /// name is <paramref name="name"/>. A box that stands for its control has no tooltip, so that the control's shows over it.
    /// </summary>
    internal static Part[] OfAnEditor(string kind, string path, string name, HostTheme theme) => kind switch
    {
        // Neither theme's check box holds another control a person acts on.
        "Boolean" => [],
        "String" or "Path" => OfATextBox(path, theme),
        "StrictEnum" =>
        [
            // The box of an editable combo box, hidden in one that is not. Semi gives it no buttons.
            new(path + "#text", name, null),
            .. OfAScrollingView(path + "#text"),
            .. theme == HostTheme.Semi ? (Part[])[new(path + "#clear", "[TipClearSelection]", "[TipClearSelection]")] : [],
            .. OfAScrollingView(path),
        ],
        "FreeFormEnum" =>
        [
            new(path + "#free-form#text", name, null),
            .. OfATextBox(path + "#free-form#text", theme),
            new(path + "#free-form#suggestion-list", "[TipSuggestionList]", "[TipSuggestionList]"),
            .. OfAScrollingView(path + "#free-form#suggestion-list"),
        ],
        "Number" =>
        [
            new(path + "#text", name, null),
            .. OfATextBox(path + "#text", theme),
            new(path + "#increase", "[LabelSpinnerIncrease]", "[TipIncrease]"),
            new(path + "#decrease", "[LabelSpinnerDecrease]", "[TipDecrease]"),
        ],
        "List" => OfATextBox(path + "#new-item", theme),
        "Object" =>
        [
            new(path + "#header", "[LabelObjectSettings]", "[TipObjectSettings]"),
            .. OfAnEditor("String", path + ".inside", "inside", theme),
        ],
        var _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "No such editor here."),
    };
}
