using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;
using Calendar = Avalonia.Controls.Calendar;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>
/// A host's own editor in a property's row: a kind of property the package has no editor for, which a data template of the
/// host's application shows as whatever the host builds.
/// </summary>
internal static class HostEditors
{
    /// <summary>The path of the property most tests show such an editor for.</summary>
    internal const string Path = "settings.hook";

    /// <summary>
    /// Makes the test's application a host's under <paramref name="theme"/>, which shows grids and the host's kind of property,
    /// and gives the package words that tell their keys.
    /// </summary>
    internal static Application Start(HostTheme theme)
    {
        Application application = Application.Current!;
        Palette.UseWithAGrid(application, theme);
        application.DataTemplates.Add(new FuncDataTemplate<HostProperty>((property, _) => property?.Build()));
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        return application;
    }

    /// <summary>The property at <paramref name="path"/>, of the host's kind, for a row the host marks itself.</summary>
    internal static HostProperty Property(string path) => new(path, () => new Border());

    /// <summary>A row of the package's that shows <paramref name="content"/> for the property at <paramref name="path"/>.</summary>
    internal static PropertyEditorWrapper Row(string path, Control content) => new() { DataContext = new HostProperty(path, () => content) };

    /// <summary>
    /// A control of the host's own marked a row, as a host's copy of the wrapper marks its root: <paramref name="content"/>
    /// under a panel whose data is <paramref name="data"/>.
    /// </summary>
    internal static Control Marked(object? data, Control content)
    {
        StackPanel row = new() { DataContext = data, Children = { content } };
        PropertyEditorWrapper.SetIsRow(row, true);
        return row;
    }

    /// <summary>
    /// The text boxes <paramref name="editor"/> shows, in the order they are laid out in: a grid keeps its rows, and a list that
    /// virtualizes its items their containers, in the order it made them.
    /// </summary>
    internal static TextBox[] Boxes(Control editor)
    {
        return [.. editor.GetVisualDescendants().OfType<TextBox>().Where(box => box.IsEffectivelyVisible).OrderBy(PlaceOfItsItem)];

        double PlaceOfItsItem(TextBox box) =>
            box.GetVisualAncestors().FirstOrDefault(above => above is DataGridRow || above.GetVisualParent() is VirtualizingPanel)
               ?.TranslatePoint(default, editor)?.Y ?? 0;
    }

    /// <summary>
    /// Each of them by its text and the id of the vertical bar its template writes, which both themes write in every box, shown
    /// or not: what tells a box's place in its row.
    /// </summary>
    internal static string[] Bars(Control editor) => [.. Boxes(editor).Select(BarOf)];

    /// <summary>One of them.</summary>
    internal static string BarOf(TextBox box) => $"{box.Text} {After(AutomationProperties.GetAutomationId(VerticalBarOf(box)))}";

    /// <summary>That bar.</summary>
    internal static ScrollBar VerticalBarOf(TextBox box) =>
        Assert.Single(box.GetVisualDescendants().OfType<ScrollBar>(), static bar => bar.Name == "PART_VerticalScrollBar");

    /// <summary>What <paramref name="id"/> adds to <see cref="Path"/>, or the whole of one that begins with another.</summary>
    internal static string After(string? id) => id is null ? "none" : id.StartsWith(Path + "#", StringComparison.Ordinal) ? id[Path.Length..] : id;
}

/// <summary>A property of a host's own kind, which holds how its editor is built.</summary>
internal sealed class HostProperty(string path, Func<Control> build) : PropertyEditorViewModel(new FakeEditorSchema(path), FakeEditorScope.User)
{
    internal Control Build() => build();

    public override object? ToValue() => null;

    public override void LoadFromValue(IEditorValue value, IEditorScope editingScope)
    {
    }
}

/// <summary>
/// One of each standard control a theme writes an interactive part in, as a host's editor may hold it, and what
/// <c>plans/00010</c>'s table of roles and decision 9 give each of its parts there.
/// </summary>
internal static class StandardControls
{
    /// <summary>The name the host gives each, which a part that stands for its control takes.</summary>
    internal const string Name = "The host's";

    /// <summary>The tooltip the host gives each, which shows over such a part too and which the part is read with.</summary>
    internal const string Tip = "What the host says of it";

    private static readonly string[] Values = ["fast", "safe"];

    /// <summary>In the month each calendar shows.</summary>
    private static readonly DateTime Shown = new(2026, 12, 15);

    /// <summary>The month each calendar shows, as the machine's culture writes it.</summary>
    internal static string ShownMonth => Shown.ToString(CultureInfo.CurrentCulture.DateTimeFormat.YearMonthPattern, CultureInfo.CurrentCulture);

    private static readonly Dictionary<string, Func<Control>> Built = new(StringComparer.Ordinal)
    {
        ["TextBox"] = () => new TextBox(),
        ["MaskedTextBox"] = () => new MaskedTextBox(),
        ["ComboBox"] = () => new ComboBox { IsEditable = true, ItemsSource = Values },
        ["NumericUpDown"] = () => new NumericUpDown { Value = 1 },
        ["ButtonSpinner"] = () => new ButtonSpinner { Content = "1" },
        ["AutoCompleteBox"] = () => new AutoCompleteBox { ItemsSource = Values, MinimumPrefixLength = 0, FilterMode = AutoCompleteFilterMode.None },
        ["CalendarDatePicker"] = () => new CalendarDatePicker { DisplayDate = Shown },
        ["DatePicker"] = () => new DatePicker(),
        ["TimePicker"] = () => new TimePicker { UseSeconds = true, ClockIdentifier = "12HourClock" },
        ["Calendar"] = () => new Calendar { DisplayDate = Shown },
        ["Expander"] = () => new Expander { Header = new TextBlock { Text = "Advanced" }, Content = "The host's." },
        ["ScrollViewer"] = () => new ScrollViewer { Height = 60, Content = new Border { Width = 2000, Height = 2000 } },
        ["ListBox"] = () => new ListBox { ItemsSource = Values, Height = 60 },
        ["HorizontalScrollBar"] = () => Bar(Orientation.Horizontal),
        ["VerticalScrollBar"] = () => Bar(Orientation.Vertical),
        ["Slider"] = () => new Slider { Maximum = 10, Value = 4 },
        ["VerticalSlider"] = () => new Slider { Orientation = Orientation.Vertical, Height = 100, Maximum = 10, Value = 4 },
        ["PipsPager"] = () => new PipsPager { NumberOfPages = 3 },
        ["Carousel"] = () => new Carousel { ItemsSource = Values, Theme = CarouselWithParts() },
        ["SplitButton"] = () => new SplitButton { Content = "Run", Flyout = new Flyout { Content = "More" } },
        ["ToggleSplitButton"] = () => new ToggleSplitButton { Content = "Run", Flyout = new Flyout { Content = "More" } },
        ["CommandBar"] = () => new CommandBar { SecondaryCommands = { new CommandBarButton { Label = "Export" } } },
        ["Menu"] = () => new Menu { Items = { new MenuItem { Header = "File", Items = { new MenuItem { Header = "Open" } } } } },
        ["TreeView"] = () => new TreeView { Items = { new TreeViewItem { Header = "Models", Items = { new TreeViewItem { Header = "One" } } } } },
        ["DataGrid"] = () => new DataGrid
        {
            Height = 120, AutoGenerateColumns = false, ItemsSource = Values, Columns = { new DataGridTextColumn { Header = "Name", Binding = new Binding(".") } },
        },
        ["TableView"] = () => new TableView
        {
            Height = 120, ItemsSource = Values, Columns = [new TableViewColumn { Header = "Name", Binding = new Binding("."), Width = new GridLength(100) }],
        },
        ["DrawerPage"] = () => new DrawerPage { Height = 200, Width = 300, Content = new ContentPage { Content = "Page" }, Drawer = "Drawer" },
        ["NavigationPage"] = () => new NavigationPage { Height = 200, Width = 300, Content = new ContentPage { Header = "Page", Content = "Page" } },
    };

    /// <summary>The names of them all.</summary>
    internal static readonly string[] All = [.. Built.Keys];

    /// <summary>The one called <paramref name="kind"/>, anew, named and tipped by the host and with no id.</summary>
    internal static Control Build(string kind)
    {
        Control control = Built[kind]();
        AutomationProperties.SetName(control, Name);
        ToolTip.SetTip(control, Tip);
        return control;
    }

    /// <summary>
    /// Shows what a theme hides in <paramref name="shown"/> and in each popup its templates write there, which it opens one after
    /// the other, whatever opens them for a person and whatever they hold.
    /// </summary>
    internal static void ShowEach(Control shown)
    {
        ThemeParts.ShowPartsOf(shown);
        HashSet<Popup> opened = [];
        while (ThemeParts.Under(shown).OfType<Popup>().FirstOrDefault(popup => popup.TemplatedParent is not null && !opened.Contains(popup)) is { } popup)
        {
            opened.Add(popup);
            popup.SetCurrentValue(Popup.IsOpenProperty, true);
            Dispatcher.UIThread.RunJobs();
            ThemeParts.ShowPartsOf(Assert.IsAssignableFrom<Control>(popup.Child));
        }
    }

    /// <summary>
    /// Each interactive part a theme writes in the one called <paramref name="kind"/>, where <paramref name="at"/> is its id or,
    /// where it has none, its row's path, and null where it has neither: a part then has no id.
    /// </summary>
    internal static ThemeParts.Part[] PartsOf(string kind, string? at, HostTheme theme)
    {
        bool semi = theme == HostTheme.Semi;
        return kind switch
        {
            "TextBox" or "MaskedTextBox" => OfATextBox(at),
            "ComboBox" => [Stands("#text"), .. Bars(Id("#text")), .. Bars(at), .. OnlyIf(semi, Acts("#clear", "TipClearSelection"))],
            "NumericUpDown" => [Stands("#text"), .. OfATextBox(Id("#text")), .. Spinner()],
            "ButtonSpinner" => Spinner(),
            "AutoCompleteBox" =>
                [Stands("#text"), .. OfATextBox(Id("#text")), Acts("#suggestion-list", "TipSuggestionList"), .. Bars(Id("#suggestion-list"))],
            "CalendarDatePicker" =>
            [
                Stands("#text"), .. OfATextBox(Id("#text")), .. OnlyIf(semi, Acts("#clear", "TipClearDate")), Acts("#open", "TipOpenCalendar"), .. Month(),
            ],
            "DatePicker" =>
            [
                Stands("#open"), .. OnlyIf(semi, Acts("#clear", "TipClearDate")), .. Columns("month", "day", "year"),
                Acts("#accept", "TipAccept"), Acts("#dismiss", "TipDismiss"),
            ],
            "TimePicker" =>
            [
                Stands("#open"), .. OnlyIf(semi, Acts("#clear", "TipClearTime")), .. Columns("hour", "minute", "second", "period"),
                Acts("#accept", "TipAccept"), Acts("#dismiss", "TipDismiss"),
            ],
            "Calendar" => Month(),
            "Expander" => [Stands("#header")],
            "ScrollViewer" or "ListBox" or "DataGrid" => Bars(at),
            "HorizontalScrollBar" => OfABar(at, horizontal: true),
            "VerticalScrollBar" => OfABar(at, horizontal: false),
            "Slider" or "VerticalSlider" => [Acts("#decrease", "TipDecrease"), Acts("#increase", "TipIncrease"), Acts("#thumb", "TipSliderThumb")],

            // The pager's own code names its two buttons, in English.
            "PipsPager" =>
            [
                new ThemeParts.Part(Id("#previous"), "Previous page", "[TipPrevious]"), new ThemeParts.Part(Id("#next"), "Next page", "[TipNext]"),
                Acts("#pages", "TipPageList"), .. Bars(Id("#pages")),
            ],

            // Semi's opt-in theme alone writes the parts; the standard one of either theme is a view that scrolls.
            "Carousel" =>
            [
                .. Bars(at),
                .. OnlyIf(semi, [Acts("#previous", "TipPrevious"), Acts("#next", "TipNext"), Acts("#items", "TipItemList"), .. Bars(Id("#items"))]),
            ],
            "SplitButton" or "ToggleSplitButton" => [Stands("#primary"), Acts("#more", "TipMoreOptions")],
            "CommandBar" => [Acts("#more", "TipMoreOptions")],

            // Each item has a popup of its own, the one inside the other too.
            "Menu" =>
            [
                Acts("#scroll-up", "TipScrollMenuUp"), Acts("#scroll-down", "TipScrollMenuDown"),
                Acts("#scroll-up2", "TipScrollMenuUp"), Acts("#scroll-down2", "TipScrollMenuDown"),
            ],
            "TreeView" => [Expands("Models"), Expands("One"), .. Bars(at)],
            "TableView" => [Acts("#resize:Name", "TipResizeColumn"), .. Bars(at)],

            // Both themes name the three, and tip them, in English.
            "DrawerPage" =>
            [
                .. new[] { "#drawer-compact", "#drawer-top", "#drawer-bottom" }
                    .Select(role => new ThemeParts.Part(Id(role), "Toggle navigation drawer", "Toggle navigation drawer")),
            ],

            // The page's own code names its button, and tips it, in English.
            "NavigationPage" => [new ThemeParts.Part(Id("#back"), "Go back", "Go back")],
            var _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "No such control here."),
        };

        string? Id(string role) => at is null ? null : at + role;

        ThemeParts.Part Acts(string role, string word) => new(Id(role), $"[{word}]", $"[{word}]");

        // With no tooltip of its own, so that the control's shows over it.
        ThemeParts.Part Stands(string role) => new(Id(role), Name, null);

        ThemeParts.Part Expands(string header) => new(Id("#expand:" + header), "[LabelExpandCollapse]", "[TipExpandCollapse]");

        ThemeParts.Part[] Spinner() =>
            [new(Id("#increase"), "[LabelSpinnerIncrease]", "[TipIncrease]"), new(Id("#decrease"), "[LabelSpinnerDecrease]", "[TipDecrease]")];

        // The header shows the month and is named by it.
        ThemeParts.Part[] Month() =>
        [
            Acts("#previous", "TipPrevious"),
            new(Id("#header"), ShownMonth, "[TipCalendarHeader]"),
            Acts("#next", "TipNext"),
        ];

        ThemeParts.Part[] OfATextBox(string? box) =>
        [
            .. Bars(box),
            .. OnlyIf(semi,
                new ThemeParts.Part(box is null ? null : box + "#clear", "[TipClearText]", "[TipClearText]"),
                new ThemeParts.Part(box is null ? null : box + "#reveal", "[TipRevealText]", "[TipRevealText]")),
        ];

        // Each column scrolls by a view with no id, so their bars are numbered by their places.
        ThemeParts.Part[] Columns(params string[] columns) =>
        [
            .. columns.SelectMany((column, place) => (ThemeParts.Part[])
            [
                .. Bars(at, place == 0 ? "" : $"{place + 1}"), Acts($"#{column}-up", "TipPrevious"), Acts($"#{column}-down", "TipNext"),
            ]),
        ];
    }

    /// <summary>
    /// The two bars of a view in the control whose id is <paramref name="scrolled"/>, which the package names, and their parts,
    /// which the theme does, in English. None has a tooltip.
    /// </summary>
    internal static ThemeParts.Part[] Bars(string? scrolled, string number = "")
    {
        string? across = scrolled is null ? null : $"{scrolled}#hscroll{number}";
        string? along = scrolled is null ? null : $"{scrolled}#vscroll{number}";
        return
        [
            new(across, "[NameScrollHorizontal]", null), .. OfABar(across, horizontal: true),
            new(along, "[NameScrollVertical]", null), .. OfABar(along, horizontal: false),
        ];
    }

    private static ThemeParts.Part[] OfABar(string? bar, bool horizontal)
    {
        (string Role, string Name)[] parts = horizontal
            ? [("#left", "Column left"), ("#page-left", "Page left"), ("#thumb", "Position"), ("#page-right", "Page right"), ("#right", "Column right")]
            : [("#up", "Line up"), ("#page-up", "Page up"), ("#thumb", "Position"), ("#page-down", "Page down"), ("#down", "Line down")];
        return [.. parts.Select(part => new ThemeParts.Part(bar is null ? null : bar + part.Role, part.Name, null))];
    }

    private static ThemeParts.Part[] OnlyIf(bool held, params ThemeParts.Part[] parts) => held ? parts : [];

    private static ScrollBar Bar(Orientation orientation) =>
        new() { Orientation = orientation, MinWidth = 100, MinHeight = 100, Maximum = 10, ViewportSize = 1, Visibility = ScrollBarVisibility.Visible };

    private static ControlTheme? CarouselWithParts() =>
        Application.Current!.TryFindResource("FullCarousel", out object? theme) ? Assert.IsType<ControlTheme>(theme) : null;
}
