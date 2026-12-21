using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;
using Ids = Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls.EditorAutomationIds;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

/// <summary>
/// An interactive part a theme writes in a control of Avalonia's: how it is found, and the role and the words the package
/// gives it.
/// </summary>
/// <param name="role">The role its automation id ends with, a constant of <see cref="Ids"/>.</param>
/// <param name="type">
/// A type Semi's part and Fluent's share: a calendar's arrows are <see cref="RepeatButton"/>s in the one and
/// <see cref="Button"/>s in the other.
/// </param>
/// <param name="name">The name both themes' templates give it, or null where one gives none.</param>
internal sealed class EditorPart(string role, Type type, string? name)
{
    /// <summary>The role its automation id ends with.</summary>
    internal string Role { get; } = role;

    /// <summary>The name the themes' templates give it, or null.</summary>
    internal string? TemplateName { get; } = name;

    /// <summary>What tells it from another part of its type, where a template gives neither a name.</summary>
    internal Func<Control, bool>? Where { get; init; }

    /// <summary>Its name, read as it is given, or null where the package gives it none.</summary>
    internal Func<string>? Name { get; init; }

    /// <summary>Its tooltip, read as it is given, or null where the package gives it none.</summary>
    internal Func<string>? Tip { get; init; }

    /// <summary>
    /// Whether it stands for its control: it takes the control's name, shows the control's own tooltip and is read as the control
    /// would be (<see cref="GivenPart"/>).
    /// </summary>
    internal bool StandsForControl { get; init; }

    /// <summary>Whether it takes its name wherever it is, and not in a row alone.</summary>
    internal bool NamedEverywhere { get; init; }

    /// <summary>Whether <paramref name="control"/>, a control its owner's template wrote, is this part.</summary>
    internal bool Is(Control control) =>
        type.IsInstanceOfType(control) &&
        (TemplateName is null || control.Name == TemplateName) &&
        (Where is null || Where(control));
}

/// <summary>
/// The interactive parts Semi's and Fluent's templates write in each control of Avalonia's an editor in a row may hold
/// (<c>plans/00010</c>, decision 9, and its table of roles), by which <see cref="EditorRowPass"/> and
/// <see cref="EditorParts"/> find them.
/// </summary>
/// <remarks>
/// <para>
/// A control's template can hold an interactive part no view declares, so no name a view sets reaches it, and a scan of
/// the markup has no element to find. Which control a part belongs to, and of which type it is, are facts about the
/// template and no guess: the box in a numeric box is part of the <see cref="NumericUpDown"/>'s own template, though it is
/// drawn inside the <see cref="ButtonSpinner"/>, and a screen reader's report of a part is its peer's, which reads a tree
/// item's chevron as a button where it is a <see cref="ToggleButton"/>. A part looked for by the wrong one of either is
/// found nowhere, and nothing says so.
/// </para>
/// <para>
/// What a control builds in code for its items, its data or its text's selection is no part a theme writes and is not here,
/// nor is what no row can hold: a window's own buttons, a popup's host, a notification.
/// </para>
/// </remarks>
internal sealed class EditorPartKind
{
    /// <summary>The name Semi's <c>FullCarousel</c> gives the list of its items.</summary>
    private const string CarouselItemList = "PART_ItemsPresenter2";

    /// <summary>
    /// The button of a numeric box that raises its value. Its content is an icon, and a button with no name is read by its
    /// content's type: "Avalonia.Controls.PathIcon", for each of twelve such buttons (measured 2026-09-07).
    /// </summary>
    private static readonly EditorPart Raise = new(Ids.Increase, typeof(RepeatButton), "PART_IncreaseButton")
    {
        Name = static () => WrapperStrings.LabelSpinnerIncrease, Tip = static () => WrapperStrings.TipIncrease, NamedEverywhere = true,
    };

    /// <summary>The button of a numeric box that lowers its value, named for the same reason.</summary>
    private static readonly EditorPart Lower = new(Ids.Decrease, typeof(RepeatButton), "PART_DecreaseButton")
    {
        Name = static () => WrapperStrings.LabelSpinnerDecrease, Tip = static () => WrapperStrings.TipDecrease, NamedEverywhere = true,
    };

    /// <summary>
    /// The box a person types in inside a numeric box or an auto-complete box. The control is named by its view and never
    /// has the focus, and the box, which has it, had no name (measured 2026-09-07), so it takes its control's. A control its
    /// view leaves unnamed hands down none, which hides nothing.
    /// </summary>
    private static readonly EditorPart InnerBox = new(Ids.Text, typeof(TextBox), "PART_TextBox") { StandsForControl = true, NamedEverywhere = true };

    private static readonly EditorPartKind Box = new(
        Acts(Ids.Clear, typeof(Button), "PART_ClearButton", static () => WrapperStrings.TipClearText),
        Acts(Ids.Reveal, typeof(ToggleButton), "PART_RevealButton", static () => WrapperStrings.TipRevealText));

    private static readonly EditorPartKind Combo = new(
        new EditorPart(Ids.Text, typeof(TextBox), "PART_EditableTextBox") { StandsForControl = true },
        Acts(Ids.Clear, typeof(Button), "ClearButton", static () => WrapperStrings.TipClearSelection));

    /// <remarks>Its two buttons are its spinner's parts and are counted as its own, so that they count before it has one.</remarks>
    private static readonly EditorPartKind Numeric = new(InnerBox, Raise, Lower);

    private static readonly EditorPartKind Spinner = new(Raise, Lower);

    private static readonly EditorPartKind AutoComplete = new(
        InnerBox,
        Acts(Ids.SuggestionList, typeof(ListBox), "PART_SelectingItemsControl", static () => WrapperStrings.TipSuggestionList));

    private static readonly EditorPartKind CalendarDate = new(
        new EditorPart(Ids.Text, typeof(TextBox), "PART_TextBox") { StandsForControl = true },
        Acts(Ids.Clear, typeof(Button), "ClearButton", static () => WrapperStrings.TipClearDate),
        Acts(Ids.Open, typeof(Button), "PART_Button", static () => WrapperStrings.TipOpenCalendar));

    private static readonly EditorPartKind Date = new(
        new EditorPart(Ids.Open, typeof(Button), "PART_FlyoutButton") { StandsForControl = true },
        Acts(Ids.Clear, typeof(Button), "ClearButton", static () => WrapperStrings.TipClearDate));

    private static readonly EditorPartKind Time = new(
        new EditorPart(Ids.Open, typeof(Button), "PART_FlyoutButton") { StandsForControl = true },
        Acts(Ids.Clear, typeof(Button), "ClearButton", static () => WrapperStrings.TipClearTime));

    private static readonly EditorPartKind DateColumns = new(
        Before(Ids.MonthUp, "PART_MonthUpButton"), After(Ids.MonthDown, "PART_MonthDownButton"),
        Before(Ids.DayUp, "PART_DayUpButton"), After(Ids.DayDown, "PART_DayDownButton"),
        Before(Ids.YearUp, "PART_YearUpButton"), After(Ids.YearDown, "PART_YearDownButton"),
        Acts(Ids.Accept, typeof(Button), "PART_AcceptButton", static () => WrapperStrings.TipAccept),
        Acts(Ids.Dismiss, typeof(Button), "PART_DismissButton", static () => WrapperStrings.TipDismiss));

    private static readonly EditorPartKind TimeColumns = new(
        Before(Ids.HourUp, "PART_HourUpButton"), After(Ids.HourDown, "PART_HourDownButton"),
        Before(Ids.MinuteUp, "PART_MinuteUpButton"), After(Ids.MinuteDown, "PART_MinuteDownButton"),
        Before(Ids.SecondUp, "PART_SecondUpButton"), After(Ids.SecondDown, "PART_SecondDownButton"),
        Before(Ids.PeriodUp, "PART_PeriodUpButton"), After(Ids.PeriodDown, "PART_PeriodDownButton"),
        Acts(Ids.Accept, typeof(Button), "PART_AcceptButton", static () => WrapperStrings.TipAccept),
        Acts(Ids.Dismiss, typeof(Button), "PART_DismissButton", static () => WrapperStrings.TipDismiss));

    /// <remarks>
    /// The parts are its <see cref="CalendarItem"/>'s, counted as its own. Its header shows the period and is named by it, as a
    /// button is by its text.
    /// </remarks>
    private static readonly EditorPartKind Month = new(
        Before(Ids.Previous, "PART_PreviousButton"),
        new EditorPart(Ids.Header, typeof(Button), "PART_HeaderButton") { Tip = static () => WrapperStrings.TipCalendarHeader },
        After(Ids.Next, "PART_NextButton"));

    /// <remarks>
    /// The header is the part that has the focus, and its content is a panel, by whose type it was read even where the header
    /// is a string: "Avalonia.Controls.Grid", on seven expanders of one page (measured 2026-09-18). It takes the expander's
    /// name.
    /// </remarks>
    private static readonly EditorPartKind Expanding = new(
        new EditorPart(Ids.Header, typeof(ToggleButton), "ExpanderHeader") { StandsForControl = true, NamedEverywhere = true });

    private static readonly EditorPartKind Scrolled = new(
        Shows(Ids.HorizontalScroll, typeof(ScrollBar), "PART_HorizontalScrollBar", static () => WrapperStrings.NameScrollHorizontal),
        Shows(Ids.VerticalScroll, typeof(ScrollBar), "PART_VerticalScrollBar", static () => WrapperStrings.NameScrollVertical));

    private static readonly EditorPartKind Grid = new(
        Shows(Ids.HorizontalScroll, typeof(ScrollBar), "PART_HorizontalScrollbar", static () => WrapperStrings.NameScrollHorizontal),
        Shows(Ids.VerticalScroll, typeof(ScrollBar), "PART_VerticalScrollbar", static () => WrapperStrings.NameScrollVertical));

    /// <remarks>
    /// Neither theme names the two, so where each is docked tells them apart. From Avalonia 12.2 on Fluent's command bar
    /// scrolls the commands in its popup by such a view as well. A template of a host's own may scroll a menu or a command
    /// bar by a view with two bars instead, which have what any view's have.
    /// </remarks>
    private static readonly EditorPartKind ScrolledMenu = new(
        Acts(Ids.ScrollUp, typeof(RepeatButton), null, static () => WrapperStrings.TipScrollMenuUp, static part => DockPanel.GetDock(part) == Dock.Top),
        Acts(Ids.ScrollDown, typeof(RepeatButton), null, static () => WrapperStrings.TipScrollMenuDown, static part => DockPanel.GetDock(part) == Dock.Bottom),
        Shows(Ids.HorizontalScroll, typeof(ScrollBar), "PART_HorizontalScrollBar", static () => WrapperStrings.NameScrollHorizontal),
        Shows(Ids.VerticalScroll, typeof(ScrollBar), "PART_VerticalScrollBar", static () => WrapperStrings.NameScrollVertical));

    /// <remarks>
    /// Both themes' templates call the buttons of the two bars by the same four names, the first being the one at the left and
    /// the one at the top, and Fluent's call the thumb by none. Both themes give all five an automation name in English, which
    /// the pass finds set and leaves, so the words here are those of a bar whose template, a host's own, gives it none.
    /// </remarks>
    private static readonly EditorPartKind HorizontalBar = new(
        Shows(Ids.Left, typeof(RepeatButton), "PART_LineUpButton", static () => WrapperStrings.NameScrollColumnLeft),
        Shows(Ids.PageLeft, typeof(RepeatButton), "PART_PageUpButton", static () => WrapperStrings.NameScrollPageLeft),
        Shows(Ids.PageRight, typeof(RepeatButton), "PART_PageDownButton", static () => WrapperStrings.NameScrollPageRight),
        Shows(Ids.Right, typeof(RepeatButton), "PART_LineDownButton", static () => WrapperStrings.NameScrollColumnRight),
        Shows(Ids.Thumb, typeof(Thumb), null, static () => WrapperStrings.NameScrollPosition));

    private static readonly EditorPartKind VerticalBar = new(
        Shows(Ids.Up, typeof(RepeatButton), "PART_LineUpButton", static () => WrapperStrings.NameScrollLineUp),
        Shows(Ids.PageUp, typeof(RepeatButton), "PART_PageUpButton", static () => WrapperStrings.NameScrollPageUp),
        Shows(Ids.PageDown, typeof(RepeatButton), "PART_PageDownButton", static () => WrapperStrings.NameScrollPageDown),
        Shows(Ids.Down, typeof(RepeatButton), "PART_LineDownButton", static () => WrapperStrings.NameScrollLineDown),
        Shows(Ids.Thumb, typeof(Thumb), null, static () => WrapperStrings.NameScrollPosition));

    /// <remarks>Semi's <c>ToolTip</c> class gives the thumb its value as a tooltip, which the pass finds set and leaves.</remarks>
    private static readonly EditorPartKind Sliding = new(
        Acts(Ids.Decrease, typeof(RepeatButton), "PART_DecreaseButton", static () => WrapperStrings.TipDecrease),
        Acts(Ids.Increase, typeof(RepeatButton), "PART_IncreaseButton", static () => WrapperStrings.TipIncrease),
        Acts(Ids.Thumb, typeof(Thumb), null, static () => WrapperStrings.TipSliderThumb));

    /// <remarks>
    /// ⚠ A Limit (<c>plans/00010</c>): the pager's own code names its two buttons and its pages, in English and as local
    /// values, which the pass finds set and leaves, so no word of a host's reaches them. The code sets them again as the
    /// pager's template is applied and as a page's container is prepared or moved (<c>PipsPager.cs</c>, 222, 259, 266, 479,
    /// 484 and 491, Avalonia 12.1.3), so a change that gave them the host's words would set them on those events, after the
    /// control's code. A navigation page's back button is the same (<see cref="Navigation"/>).
    /// </remarks>
    private static readonly EditorPartKind Pager = new(
        Before(Ids.Previous, "PART_PreviousButton"),
        After(Ids.Next, "PART_NextButton"),
        Acts(Ids.Pages, typeof(ListBox), "PART_PipsPagerList", static () => WrapperStrings.TipPageList));

    /// <remarks>
    /// Semi's opt-in <c>FullCarousel</c> alone has the parts, and names only the list, so the list beside them tells its two buttons
    /// from those a host's own template writes.
    /// </remarks>
    private static readonly EditorPartKind Showing = new(
        Acts(Ids.Previous, typeof(Button), null, static () => WrapperStrings.TipPrevious, static part => IsBesideItemList(part, column: 0)),
        Acts(Ids.Next, typeof(Button), null, static () => WrapperStrings.TipNext, static part => IsBesideItemList(part, column: 2)),
        Acts(Ids.Items, typeof(ListBox), CarouselItemList, static () => WrapperStrings.TipItemList));

    private static readonly EditorPartKind Split = new(
        new EditorPart(Ids.Primary, typeof(Button), "PART_PrimaryButton") { StandsForControl = true },
        Acts(Ids.More, typeof(Button), "PART_SecondaryButton", static () => WrapperStrings.TipMoreOptions));

    private static readonly EditorPartKind Commands = new(
        Acts(Ids.More, typeof(Button), "PART_OverflowButton", static () => WrapperStrings.TipMoreOptions));

    /// <remarks>
    /// The chevron was read as an unnamed button, 26 of them in one tree. It is named and not hidden, though the item shows
    /// its own state: the item's peer offers scrolling and selection and no expanding, so the chevron's toggle is the only
    /// way a screen reader or a harness has to expand it (measured on a templated item). It takes no focus, so its name adds
    /// no tab stop.
    /// </remarks>
    private static readonly EditorPartKind Node = new(
        new EditorPart(Ids.Expand, typeof(ToggleButton), "PART_ExpandCollapseChevron")
        {
            Name = static () => WrapperStrings.LabelExpandCollapse, Tip = static () => WrapperStrings.TipExpandCollapse, NamedEverywhere = true,
        })
    {
        TakesHeader = true,
    };

    private static readonly EditorPartKind Group = new(
        new EditorPart(Ids.Expand, typeof(ToggleButton), "PART_ExpanderButton")
        {
            Name = static () => WrapperStrings.LabelExpandCollapse, Tip = static () => WrapperStrings.TipExpandCollapse,
        })
    {
        TakesHeader = true,
    };

    private static readonly EditorPartKind Column = new(
        Acts(Ids.Resize, typeof(Thumb), "PART_Resizer", static () => WrapperStrings.TipResizeColumn))
    {
        TakesHeader = true,
    };

    /// <remarks>Both themes name its toggles and give them a tooltip, in English, so they take an id alone.</remarks>
    private static readonly EditorPartKind Drawer = new(
        new EditorPart(Ids.DrawerCompact, typeof(ToggleButton), "PART_CompactPaneToggle"),
        new EditorPart(Ids.DrawerTop, typeof(ToggleButton), "PART_PaneButton"),
        new EditorPart(Ids.DrawerBottom, typeof(ToggleButton), "PART_BottomPaneButton"));

    /// <remarks>
    /// ⚠ A Limit (<c>plans/00010</c>): the page's own code names its back button and gives it a tooltip, in English and as
    /// local values, so it takes an id alone. The code sets them again as the button changes what it shows or whether it
    /// shows (<c>NavigationPage.cs</c>, 2071, 2091, 2092 and 2129, Avalonia 12.1.3), on which a change that gave it the
    /// host's words would set them after it.
    /// </remarks>
    private static readonly EditorPartKind Navigation = new(new EditorPart(Ids.Back, typeof(Button), "PART_BackButton"));

    private EditorPartKind(params EditorPart[] parts) => Parts = parts;

    /// <summary>The parts, whether or not a control has each of them now: Fluent shows a clear button only as it can clear.</summary>
    internal EditorPart[] Parts { get; }

    /// <summary>Whether a part's id holds the text its control's header shows, as that of a part inside an item does.</summary>
    internal bool TakesHeader { get; private init; }

    /// <summary>The kind <paramref name="control"/> is, or null where no theme writes an interactive part in it.</summary>
    internal static EditorPartKind? Of(TemplatedControl control) => control switch
    {
        ScrollBar bar => bar.Orientation == Avalonia.Layout.Orientation.Horizontal ? HorizontalBar : VerticalBar,
        ScrollViewer viewer => viewer.TemplatedParent is MenuBase or MenuItem or CommandBar ? ScrolledMenu : Scrolled,
        TextBox => Box,
        ComboBox => Combo,
        TreeViewItem => Node,
        NumericUpDown => Numeric,
        ButtonSpinner => Spinner,
        AutoCompleteBox => AutoComplete,
        Expander => Expanding,
        DataGrid => Grid,
        DataGridRowGroupHeader => Group,
        Slider => Sliding,
        SplitButton => Split,
        TableViewColumnHeader => Column,
        CalendarDatePicker => CalendarDate,
        DatePicker => Date,
        TimePicker => Time,
        DatePickerPresenter => DateColumns,
        TimePickerPresenter => TimeColumns,
        Calendar or CalendarItem => Month,
        CommandBar => Commands,
        PipsPager => Pager,
        Carousel => Showing,
        DrawerPage => Drawer,
        NavigationPage => Navigation,
        _ => null,
    };

    /// <summary>Whether a theme writes interactive parts in <paramref name="control"/>.</summary>
    internal static bool HasParts(Control control) => control is TemplatedControl templated && Of(templated) is not null;

    /// <summary>Whether <paramref name="control"/> is such a part, which its control's template wrote.</summary>
    internal static bool IsPart(Control control) => control.TemplatedParent is TemplatedControl owner && Of(owner)?.PlaceOf(control) >= 0;

    /// <summary>The place in <see cref="Parts"/> of the part <paramref name="control"/> is, which this kind's template wrote, or -1.</summary>
    internal int PlaceOf(Control control)
    {
        for (int i = 0; i < Parts.Length; i++)
        {
            if (Parts[i].Is(control))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>The place in <see cref="Parts"/> of a text box's part of <paramref name="role"/>.</summary>
    internal static int PlaceInBox(string role) => Array.FindIndex(Box.Parts, part => part.Role == role);

    /// <summary>A part whose tooltip says what it does, and is its name.</summary>
    private static EditorPart Acts(string role, Type type, string? name, Func<string> word, Func<Control, bool>? where = null) =>
        new(role, type, name) { Name = word, Tip = word, Where = where };

    /// <summary>A scroll bar or a part of one: named, and with no tooltip, so that the one of what it scrolls shows.</summary>
    private static EditorPart Shows(string role, Type type, string? name, Func<string> word) => new(role, type, name) { Name = word };

    private static bool IsBesideItemList(Control part, int column) =>
        Avalonia.Controls.Grid.GetColumn(part) == column &&
        part.Parent is Panel panel &&
        panel.Children.Any(static beside => beside is ListBox { Name: CarouselItemList });

    private static EditorPart Before(string role, string name) => Acts(role, typeof(Button), name, static () => WrapperStrings.TipPrevious);

    private static EditorPart After(string role, string name) => Acts(role, typeof(Button), name, static () => WrapperStrings.TipNext);
}
