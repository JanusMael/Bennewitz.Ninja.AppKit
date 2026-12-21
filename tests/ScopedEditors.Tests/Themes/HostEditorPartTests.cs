using System.Reflection;
using System.Reflection.Emit;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Diagnostics;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Markup.Xaml.XamlIl.Runtime;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Themes;

/// <summary>A way a host gives a part of a theme's a name, a tooltip or an id of its own.</summary>
public enum HostsWay
{
    /// <summary>In a control template of its own, as its markup would: at the priority a template's values have.</summary>
    Template,

    /// <summary>In a control theme of its own for the control, in a style of the theme's for the part.</summary>
    ControlTheme,

    /// <summary>In a plain style of the application's, after the package's files.</summary>
    Style,

    /// <summary>In such a style, added once the package has given the part its own.</summary>
    StyleAddedLater,

    /// <summary>On the part itself, in code, as the control's template is applied.</summary>
    Instance,

    /// <summary>The same, as the part's current value, which is reported to have no priority.</summary>
    CurrentValue,
}

/// <summary>
/// An editor of a host's own in a row, the package's or one the host marks, holds standard controls: each interactive part
/// a theme writes in one has its name, its tooltip and its id there, where nothing of the host's, of the theme's or of the
/// control's own code has set them (<c>plans/00010</c>, decision 9).
/// </summary>
public sealed class HostEditorPartTests : IDisposable
{
    private const string Path = HostEditors.Path;

    public HostEditorPartTests()
    {
        WrapperStrings.ResetForTesting();
        LinkifiedTextBlock.ResetForTests();
    }

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    public static MatrixTheoryData<HostTheme, string> Controls => new([HostTheme.Semi, HostTheme.Fluent], StandardControls.All);

    /// <summary>Those one part of which stands for them: it has the focus, or is what a person presses, and the control has none.</summary>
    public static MatrixTheoryData<HostTheme, string> ControlsAPartStandsFor =>
        new(
            [HostTheme.Semi, HostTheme.Fluent],
            ["ComboBox", "NumericUpDown", "AutoCompleteBox", "CalendarDatePicker", "DatePicker", "TimePicker", "Expander", "SplitButton", "ToggleSplitButton"]);

    public static MatrixTheoryData<HostTheme, HostsWay> Ways => new([HostTheme.Semi, HostTheme.Fluent], Enum.GetValues<HostsWay>());

    /// <summary>The controls in which a theme writes a list, with its role and its word. Semi's opt-in carousel alone has one.</summary>
    public static TheoryData<HostTheme, string, string, string> Lists => new()
    {
        { HostTheme.Semi, "AutoCompleteBox", "#suggestion-list", "TipSuggestionList" },
        { HostTheme.Semi, "PipsPager", "#pages", "TipPageList" },
        { HostTheme.Semi, "Carousel", "#items", "TipItemList" },
        { HostTheme.Fluent, "AutoCompleteBox", "#suggestion-list", "TipSuggestionList" },
        { HostTheme.Fluent, "PipsPager", "#pages", "TipPageList" },
    };

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public void Dispose()
    {
        WrapperStrings.ResetForTesting();
        LinkifiedTextBlock.ResetForTests();
    }

    // -----------------------------------------------------------------------
    // What each part has
    // -----------------------------------------------------------------------

    /// <summary>
    /// In a row of the package's, which a host's data template fills, and in a control the host marks a row, whose data is a
    /// property editor's; and, where that data is another's, with no id but under a control that has one. A part that stands
    /// for its control takes the control's name, and a name or a tooltip the theme's template writes, or the control's own
    /// code sets, stays as it is, in English here.
    /// </summary>
    /// <remarks>
    /// Nothing but these parts is given anything: what a control builds in code, for its items, its data or its text's
    /// selection, stays as the control builds it, but for a calendar's day buttons, which are named.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Controls))]
    public Task Each_part_of_a_standard_control_has_its_name_its_tooltip_and_its_id(HostTheme theme, string kind) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        Control withItsOwnId = StandardControls.Build(kind);
        AutomationProperties.SetAutomationId(withItsOwnId, "hook");
        (Control Row, string? At)[] rows =
        [
            (HostEditors.Row(Path, StandardControls.Build(kind)), Path),
            (HostEditors.Marked(HostEditors.Property("settings.copy"), StandardControls.Build(kind)), "settings.copy"),
            (HostEditors.Marked("no property's", StandardControls.Build(kind)), null),
            (HostEditors.Marked("no property's", withItsOwnId), "hook"),
        ];

        ShownContent.WhileShown([.. rows.Select(row => row.Row)], _ =>
        {
            foreach ((Control row, string? at) in rows)
            {
                StandardControls.ShowEach(row);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(ThemeParts.InOrder(StandardControls.PartsOf(kind, at, theme)), ThemeParts.InOrder(ThemeParts.In(row)));

                // None comes from a style of the package's, which would take the place of what a host's theme gives the part.
                Control[] parts = ThemeParts.ControlsIn(row);
                Assert.All(
                    parts.Where(part => AutomationProperties.GetAutomationId(part) is not null),
                    part => Assert.Equal(BindingPriority.Style, part.GetDiagnostic(AutomationProperties.AutomationIdProperty).Priority));

                // A list's tooltip alone opens elsewhere than at the pointer.
                Assert.All(parts, part => Assert.Equal(part is ListBox, part.IsSet(ToolTip.PlacementProperty)));
                Assert.Empty(
                    ThemeParts.Under(row)
                              .Where(control => GivenPart.Find(control) is not null && control is not CalendarDayButton && !parts.Contains(control))
                              .Select(control => $"{control.GetType().Name}#{control.Name}"));
            }
        });
    }, CancellationToken.None);

    /// <summary>
    /// The two buttons by which a command bar scrolls the commands in its popup have what a menu's have, where a theme scrolls
    /// them by a menu's view, as Fluent does from Avalonia 12.2 on.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_buttons_that_scroll_a_command_bar_s_popup_have_what_a_menu_s_have(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        CommandBar bar = new()
        {
            Template = new FuncControlTemplate<CommandBar>((_, _) => new Panel
            {
                Children = { new Popup { Child = new ScrollViewer { Template = new FuncControlTemplate<ScrollViewer>((_, scope) => AsAMenu(scope)) } } },
            }),
        };
        Control row = HostEditors.Row(Path, bar);

        ShownContent.WhileShown([row], _ =>
        {
            StandardControls.ShowEach(row);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(
            [
                new ThemeParts.Part(Path + "#scroll-down", "[TipScrollMenuDown]", "[TipScrollMenuDown]"),
                new ThemeParts.Part(Path + "#scroll-up", "[TipScrollMenuUp]", "[TipScrollMenuUp]"),
            ], ThemeParts.InOrder(ThemeParts.In(row)));
        });

        static Control AsAMenu(INameScope scope) => new DockPanel
        {
            Children =
            {
                new RepeatButton { [DockPanel.DockProperty] = Dock.Top }, new RepeatButton { [DockPanel.DockProperty] = Dock.Bottom },
                new ScrollContentPresenter { Name = "PART_ContentPresenter" }.RegisterInNameScope(scope),
            },
        };
    }, CancellationToken.None);

    /// <summary>
    /// A command bar or a menu whose template, a host's own, scrolls by a plain view has the view's two bars told as any
    /// view's are, though the two scroll by a menu's view in the themes.
    /// </summary>
    [Theory]
    [InlineData(HostTheme.Semi, false)]
    [InlineData(HostTheme.Semi, true)]
    [InlineData(HostTheme.Fluent, false)]
    [InlineData(HostTheme.Fluent, true)]
    public Task A_plain_view_a_host_scrolls_its_commands_by_has_what_any_view_has(HostTheme theme, bool isMenu) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        ThemeParts.Part[] ofAnyView = PartsOf(APlainView());
        Assert.Contains(ofAnyView, part => part.Id == Path + "#hscroll" && !string.IsNullOrEmpty(part.Name));
        Assert.Contains(ofAnyView, part => part.Id == Path + "#vscroll" && !string.IsNullOrEmpty(part.Name));

        TemplatedControl commands = isMenu ? new Menu() : new CommandBar();
        commands.Template = new FuncControlTemplate<TemplatedControl>((_, _) => new Panel { Children = { APlainView() } });
        Assert.Equal(ofAnyView, PartsOf(commands));

        static ScrollViewer APlainView() => new() { Content = new Border { Width = 5000, Height = 5000 } };

        ThemeParts.Part[] PartsOf(Control editor)
        {
            Control row = HostEditors.Row(Path, editor);
            ThemeParts.Part[] parts = [];
            ShownContent.WhileShown([row], _ =>
            {
                StandardControls.ShowEach(row);
                Dispatcher.UIThread.RunJobs();
                parts = [.. ThemeParts.InOrder(ThemeParts.In(row))];
            });
            return parts;
        }
    }, CancellationToken.None);

    /// <summary>
    /// The table of controls holds each interactive part that either theme writes in a control of Avalonia's two packages, by
    /// its control, its type and its name, but for a grid's group's, which <see cref="HostEditorIdTests"/> reads in a grid with
    /// groups. So a raise of Avalonia or of Semi that brings another fails here until the table, and the package, has it.
    /// </summary>
    /// <remarks>
    /// What the table holds and no control has as it is made is compared too, so that a sweep that sees less fails: Semi's
    /// opt-in carousel, and the thumb of Fluent's vertical slider, to which Fluent gives a name of its own.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_table_holds_every_part_a_theme_writes(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = HostEditors.Start(theme);
        Control[] table = [.. StandardControls.All.Select(StandardControls.Build)];
        Control[] every =
        [
            .. new[] { typeof(Button), typeof(DataGrid) }
               .SelectMany(type => type.Assembly.GetExportedTypes())
               .Where(type => type.IsAssignableTo(typeof(TemplatedControl)) && !type.IsAssignableTo(typeof(TopLevel)))
               .Where(type => !type.IsAbstract && type.GetConstructor(Type.EmptyTypes) is not null)
               .Select(type => Assert.IsAssignableFrom<TemplatedControl>(Activator.CreateInstance(type)))
               .Where(control => application.TryFindResource(control.StyleKey, out object? found) && found is ControlTheme),
        ];

        ShownContent.WhileShown([.. table, .. every], _ =>
        {
            string[] held = PartsIn(table);
            string[] written = PartsIn(every);
            Assert.Equal(["DataGridRowGroupHeader: ToggleButton PART_ExpanderButton"], written.Except(held));
            Assert.Equal(
                theme == HostTheme.Semi ? ["Carousel: Button ", "Carousel: ListBox PART_ItemsPresenter2"] : ["Slider: Thumb SliderThumb"],
                held.Except(written));
        });

        static string[] PartsIn(Control[] shown)
        {
            foreach (Control control in shown)
            {
                StandardControls.ShowEach(control);
            }

            return
            [
                .. shown.SelectMany(ThemeParts.ControlsIn)
                        .Select(part => $"{part.TemplatedParent!.GetType().Name}: {part.GetType().Name} {part.Name}")
                        .Distinct()
                        .Order(StringComparer.Ordinal),
            ];
        }
    }, CancellationToken.None);

    /// <summary>
    /// The table tells each part for one as it joins its row, with its control's template still being applied. A part of a control
    /// counted long since may come alone, and then nothing else asks for the pass that gives it what it takes.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_part_is_told_for_one_as_it_joins_its_row(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        DataGrid grouped = new()
        {
            Height = 120, AutoGenerateColumns = false, Columns = { new DataGridTextColumn { Header = "Name", Binding = new Binding(".") } },
            ItemsSource = new DataGridCollectionView(new[] { "a" }) { GroupDescriptions = { new DataGridPathGroupDescription(nameof(string.Length)) } },
        };
        HashSet<Control> told = [];
        using IDisposable heard = EditorParts.RowProperty.Changed.AddClassHandler<Control>((control, e) =>
        {
            if (e.NewValue is not null && EditorPartKind.IsPart(control))
            {
                told.Add(control);
            }
        });

        ShownContent.WhileShown([.. StandardControls.All.Select(StandardControls.Build).Append(grouped).Select(control => HostEditors.Row(Path, control))], window =>
        {
            StandardControls.ShowEach(window);
            Control[] parts = ThemeParts.ControlsIn(window);
            Assert.Contains(parts, part => part.TemplatedParent is DataGridRowGroupHeader);
            Assert.Empty(parts.Except(told).Select(part => $"{part.TemplatedParent!.GetType().Name}: {part.GetType().Name} {part.Name}"));
        });
    }, CancellationToken.None);

    /// <summary>
    /// Over the part that stands for its control a person sees the tooltip the host gives the control, opened by the control:
    /// so it is at the host's place, after the host's delays and heard by the host's handlers there. And a screen reader, whose
    /// focus is on the part, reads the part, while it is in the row, with the control's help text or, where the host gives it
    /// none, with what its tooltip says.
    /// </summary>
    [Theory]
    [MemberData(nameof(ControlsAPartStandsFor))]
    public Task A_tooltip_a_host_gives_its_control_is_the_one_over_the_part_that_stands_for_it(HostTheme theme, string kind) => Session.Dispatch(() =>
    {
        OpenTooltips.WithoutDelay(HostEditors.Start(theme));
        Control control = StandardControls.Build(kind);
        Control row = HostEditors.Marked(HostEditors.Property(Path), control);

        ShownContent.WhileShown([row], window =>
        {
            Control part = WhatStandsFor(kind, row, theme);
            int opened = 0;
            ToolTip.AddToolTipOpeningHandler(control, (_, _) => opened++);
            Assert.Equal([$"{control.GetType().Name}: {StandardControls.Tip}"], OpenTooltips.At(window, DescriptionLinks.CentreOf(window, part)));
            Assert.Equal((1, null, StandardControls.Tip), (opened, ToolTip.GetTip(part), HelpOf(part)));

            ToolTip.SetTip(control, "Something else");
            Assert.Equal("Something else", HelpOf(part));
            AutomationProperties.SetHelpText(control, "What it is read with");
            Assert.Equal("What it is read with", HelpOf(part));
            control.ClearValue(AutomationProperties.HelpTextProperty);
            ToolTip.SetTip(control, new TextBlock { Text = "A control" });
            Assert.Null(AutomationProperties.GetHelpText(part));

            ToolTip.SetTip(control, StandardControls.Tip);
            row.DataContext = HostEditors.Property("settings.other");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(StandardControls.Tip, HelpOf(part));
            PropertyEditorWrapper.SetIsRow(row, false);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal((BindingPriority.Unset, null), (part.GetDiagnostic(AutomationProperties.HelpTextProperty).Priority, AutomationProperties.GetHelpText(part)));
        });
    }, CancellationToken.None);

    /// <summary>
    /// While it has an error, the part that stands for its control is read with that, as it is in no row: a peer reads a help text
    /// before an error. Afterwards it is read as it was before.
    /// </summary>
    /// <remarks>The error is set on the part itself, since the themes' templates hand only some of these parts their control's.</remarks>
    [Theory]
    [MemberData(nameof(ControlsAPartStandsFor))]
    public Task The_part_that_stands_for_its_control_is_read_with_its_error_while_it_has_one(HostTheme theme, string kind) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        Control control = StandardControls.Build(kind);
        Control row = HostEditors.Row(Path, control);

        ShownContent.WhileShown([row], _ =>
        {
            Control part = WhatStandsFor(kind, row, theme);
            foreach (string read in (string[])[StandardControls.Tip, "What it is read with"])
            {
                Assert.Equal(read, HelpOf(part));
                DataValidationErrors.SetErrors(part, ["There is no such value."]);
                Assert.Equal("There is no such value.", HelpOf(part));

                DataValidationErrors.ClearErrors(part);
                Assert.Equal(read, HelpOf(part));
                AutomationProperties.SetHelpText(control, "What it is read with");
            }
        });
    }, CancellationToken.None);

    /// <summary>
    /// Pointed at, each list a theme writes shows its tooltip at its edge, below it or, where its window has no room there, above
    /// it, and so over none of its items: whoever rests on one and then presses the next has the next.
    /// </summary>
    [Theory]
    [MemberData(nameof(Lists))]
    public Task The_tooltip_of_each_list_a_theme_writes_covers_none_of_its_items(HostTheme theme, string kind, string role, string word) => Session.Dispatch(() =>
    {
        OpenTooltips.WithoutDelay(HostEditors.Start(theme));
        Control control = StandardControls.Build(kind);
        if (control is PipsPager pager)
        {
            pager.Orientation = Orientation.Vertical;
        }

        Control row = HostEditors.Row(Path, control);
        ShownContent.WhileShown([row], window =>
        {
            ThemeParts.ShowEach(row);
            Control part = Assert.Single(ThemeParts.ControlsIn(row), part => AutomationProperties.GetAutomationId(part) == Path + role);
            ListBox list = Assert.IsAssignableFrom<ListBox>(part);
            ListBoxItem[] items = [.. list.GetVisualDescendants().OfType<ListBoxItem>()];
            Assert.True(items.Length > 1, $"The list shows {items.Length} items.");

            Assert.Equal([$"{list.GetType().Name}: [{word}]"], OpenTooltips.At(window, DescriptionLinks.CentreOf(window, items[0])));
            Rect tooltip = PlaceOf(Assert.Single(window.GetVisualDescendants().OfType<ToolTip>()));
            Rect held = PlaceOf(list);
            Assert.True(
                Math.Abs(tooltip.Top - held.Bottom) <= 1 || Math.Abs(tooltip.Bottom - held.Top) <= 1,
                $"The tooltip is at {tooltip}, and the list at {held}.");

            Rect PlaceOf(Control shown) => new Rect(shown.Bounds.Size).TransformToAABB(shown.TransformToVisual(window)!.Value);
        });
    }, CancellationToken.None);

    /// <summary>
    /// Two boxes with no id of their own number the buttons they share by their places in the editor: the second's is
    /// <c>#clear2</c> whether or not the first's is shown, which under Fluent is only while the box has the focus.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_parts_two_controls_share_are_numbered_by_the_controls_places(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        TextBox first = ClearableBox();
        TextBox second = ClearableBox();

        ShownContent.WhileShown([HostEditors.Row(Path, new StackPanel { Children = { first, second } })], _ =>
        {
            Assert.True(second.Focus());
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(theme == HostTheme.Semi, ClearButtonOf(first) is not null);
            Assert.Equal(Clears("#clear2"), ThemeParts.Read(Assert.IsAssignableFrom<Button>(ClearButtonOf(second))));

            Assert.True(first.Focus());
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(theme == HostTheme.Semi, ClearButtonOf(second) is not null);
            Assert.Equal(Clears("#clear"), ThemeParts.Read(Assert.IsAssignableFrom<Button>(ClearButtonOf(first))));
        });
    }, CancellationToken.None);

    /// <summary>
    /// Fluent's two buttons of a text box carry no name and no class, and are told by the control themes they hold: each
    /// takes its role and its words, and fails here should a raise of Avalonia rename a theme's key.
    /// </summary>
    [Fact]
    public Task Fluent_s_two_buttons_of_a_text_box_are_told_by_their_themes() => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Fluent);
        TextBox hidden = new() { Classes = { "revealPasswordButton" }, PasswordChar = '*', Text = "secret" };
        TextBox shown = ClearableBox();

        ShownContent.WhileShown([HostEditors.Row(Path, new StackPanel { Children = { hidden, shown } })], _ =>
        {
            Assert.True(shown.Focus());
            Dispatcher.UIThread.RunJobs();

            ToggleButton reveal = Assert.IsType<ToggleButton>(hidden.InnerRightContent);
            Assert.Equal(new ThemeParts.Part(Path + "#reveal", "[TipRevealText]", "[TipRevealText]"), ThemeParts.Read(reveal));
            Button clear = Assert.IsType<Button>(shown.InnerRightContent);
            Assert.Equal(Clears("#clear2"), ThemeParts.Read(clear));
        });
    }, CancellationToken.None);

    /// <summary>
    /// The parts of a scroll bar the host templates itself, to which its template gives no words, take the package's, a name
    /// each and no tooltip. Both themes name theirs themselves, in English, and so show none of these.
    /// </summary>
    [Theory]
    [InlineData(Orientation.Horizontal)]
    [InlineData(Orientation.Vertical)]
    public Task The_parts_of_a_scroll_bar_the_host_templates_take_the_package_s_words(Orientation orientation) => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Semi);
        ScrollBar bar = new()
        {
            Orientation = orientation,
            Template = new FuncControlTemplate<ScrollBar>(static (_, scope) => new StackPanel
            {
                Children =
                {
                    Wordless("PART_LineUpButton", scope), Wordless("PART_PageUpButton", scope), new Thumb(),
                    Wordless("PART_PageDownButton", scope), Wordless("PART_LineDownButton", scope),
                },
            }),
        };
        (string Role, string Word)[] parts = orientation == Orientation.Horizontal
            ?
            [
                ("#left", "NameScrollColumnLeft"), ("#page-left", "NameScrollPageLeft"), ("#thumb", "NameScrollPosition"),
                ("#page-right", "NameScrollPageRight"), ("#right", "NameScrollColumnRight"),
            ]
            :
            [
                ("#up", "NameScrollLineUp"), ("#page-up", "NameScrollPageUp"), ("#thumb", "NameScrollPosition"),
                ("#page-down", "NameScrollPageDown"), ("#down", "NameScrollLineDown"),
            ];

        ShownContent.WhileShown([HostEditors.Row(Path, bar)], _ =>
            Assert.Equal(
                ThemeParts.InOrder(parts.Select(part => new ThemeParts.Part(Path + part.Role, $"[{part.Word}]", null))),
                ThemeParts.InOrder(ThemeParts.In(bar))));

        static RepeatButton Wordless(string name, INameScope scope) => new RepeatButton { Name = name }.RegisterInNameScope(scope);
    }, CancellationToken.None);

    /// <summary>
    /// A control of the host's own derived from a standard one, in which the theme its style key names writes the same parts, has
    /// them as that one has. Four are shown, and one derived from each control the package knows parts of is told for its kind.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_control_of_the_host_s_derived_from_a_standard_one_has_its_parts(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        (string Kind, Control Own)[] owns =
        [
            ("TextBox", new OwnTextBox()), ("NumericUpDown", new OwnNumericUpDown { Value = 1 }), ("Slider", new OwnSlider { Maximum = 10, Value = 4 }),
            ("Expander", new OwnExpander { Header = new TextBlock { Text = "Advanced" }, Content = "The host's." }),
        ];

        ShownContent.WhileShown([.. owns.Select(own => HostEditors.Row(Path, own.Own))], _ => Assert.All(owns, own =>
        {
            AutomationProperties.SetName(own.Own, StandardControls.Name);
            StandardControls.ShowEach(own.Own);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ThemeParts.InOrder(StandardControls.PartsOf(own.Kind, Path, theme)), ThemeParts.InOrder(ThemeParts.In(own.Own)));
        }));

        ModuleBuilder hosts = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("TheHosts"), AssemblyBuilderAccess.Run).DefineDynamicModule("TheHosts");
        Type[] withParts =
        [
            .. new[] { typeof(Button), typeof(DataGrid) }
               .SelectMany(type => type.Assembly.GetExportedTypes())
               .Where(type => type.IsAssignableTo(typeof(TemplatedControl)) && !type.IsAssignableTo(typeof(TopLevel)))
               .Where(type => type is { IsAbstract: false, IsSealed: false } && type.GetConstructor(Type.EmptyTypes) is not null)
               .Where(type => KindOf(type) is not null),
        ];
        Assert.InRange(withParts.Length, 25, 60);
        Assert.All(withParts, type => Assert.Same(KindOf(type), KindOf(hosts.DefineType($"Own{type.Name}", TypeAttributes.Public, type).CreateType())));

        static EditorPartKind? KindOf(Type type) => EditorPartKind.Of(Assert.IsAssignableFrom<TemplatedControl>(Activator.CreateInstance(type)));
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // What stays the host's
    // -----------------------------------------------------------------------

    /// <summary>What a tooltip of the host's shows, which a person reads and does not act on, is left alone.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task What_a_tooltip_of_the_host_s_shows_is_left_alone(HostTheme theme) => Session.Dispatch(() =>
    {
        OpenTooltips.WithoutDelay(HostEditors.Start(theme));
        TextBox inside = new() { Text = "inside" };
        Border pointed = new() { Width = 20, Height = 20, Background = Brushes.Gray };
        ToolTip.SetTip(pointed, inside);

        ShownContent.WhileShown([HostEditors.Row(Path, pointed)], window =>
        {
            Assert.Single(OpenTooltips.At(window, DescriptionLinks.CentreOf(window, pointed)));
            Assert.Same(pointed.GetValue(EditorParts.RowProperty), inside.GetValue(EditorParts.RowProperty));
            Control[] parts = ThemeParts.ControlsIn(inside);
            Assert.NotEmpty(parts);
            Assert.All(parts, part => Assert.Equal((null, null), (AutomationProperties.GetAutomationId(part), ToolTip.GetTip(part))));
        });
    }, CancellationToken.None);

    /// <summary>
    /// A button the host puts beside a box's text stays the host's, set on the box or given by a style, with a control theme of
    /// its own or none, in a box that has the focus and would show Fluent's own in its place.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_button_of_the_host_s_in_a_text_box_stays_the_host_s(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = HostEditors.Start(theme);
        application.Styles.Add(new Style(selector => selector.OfType<TextBox>().Class("browsed"))
        {
            Setters = { new Setter(TextBox.InnerRightContentProperty, new FuncTemplate<Control>(() => new Button { Content = "Browse" })) },
        });
        TextBox styled = ClearableBox();
        styled.Classes.Add("browsed");
        (TextBox Box, string Content)[] boxes =
        [
            (Holding(new Button { Content = "Pick" }), "Pick"),
            (Holding(new Button { Content = "Themed", Theme = new ControlTheme(typeof(Button)) }), "Themed"),
            (Holding(new ToggleButton { Content = "Toggled", Theme = new ControlTheme(typeof(ToggleButton)) }), "Toggled"),
            (styled, "Browse"),
        ];
        StackPanel editor = new();
        editor.Children.AddRange(boxes.Select(box => box.Box));

        ShownContent.WhileShown([HostEditors.Row(Path, editor)], _ =>
        {
            foreach ((TextBox box, string content) in boxes)
            {
                Assert.True(box.Focus());
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(new ThemeParts.Part(null, content, null), ThemeParts.Read(Assert.IsAssignableFrom<Button>(box.InnerRightContent)));
            }
        });

        static TextBox Holding(Button button)
        {
            TextBox box = ClearableBox();
            box.InnerRightContent = button;
            return box;
        }
    }, CancellationToken.None);

    /// <summary>
    /// So does one that a carousel's template of the host's own writes, where Semi's opt-in one has its two, which no name tells:
    /// the list of items beside them does, and nothing else of that list's name.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_button_of_the_host_s_in_a_carousel_stays_the_host_s(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        Button[] hosts = [.. new[] { 0, 1, 2 }.Select(column => new Button { Content = $"The host's {column}", [Grid.ColumnProperty] = column })];
        Carousel carousel = new()
        {
            ItemsSource = new[] { "fast", "safe" },
            Template = new FuncControlTemplate<Carousel>((_, scope) =>
            {
                Grid grid = new() { Children = { new ItemsPresenter { Name = "PART_ItemsPresenter" }.RegisterInNameScope(scope) } };
                grid.Children.Add(new Border { Name = "PART_ItemsPresenter2" });
                grid.Children.AddRange(hosts);
                return grid;
            }),
        };

        ShownContent.WhileShown([HostEditors.Row(Path, carousel)], _ => Assert.Equal(
            hosts.Select(button => new ThemeParts.Part(null, $"{button.Content}", null)), hosts.Select(ThemeParts.Read)));
    }, CancellationToken.None);

    /// <summary>
    /// A button of the host's own that holds Fluent's theme for the clear button, as its markup gives it through a static
    /// resource, is told from Fluent's by nothing where the host puts it at a box's right, as Fluent does its own, so it takes
    /// Fluent's role and words there, but for what the host sets on it. Anywhere else it stays the host's.
    /// </summary>
    [Fact]
    public Task A_button_of_the_host_s_that_holds_Fluent_s_theme_is_read_as_Fluent_s() => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Fluent);
        Button plain = Reusing();
        Button named = Reusing();
        Button left = Reusing();
        AutomationProperties.SetName(named, "Wipe it");
        StackPanel editor = new()
        {
            Children = { new TextBox { InnerRightContent = plain }, new TextBox { InnerRightContent = named, InnerLeftContent = left } },
        };

        ShownContent.WhileShown([HostEditors.Row(Path, editor)], _ =>
        {
            Assert.Equal(Clears("#clear"), ThemeParts.Read(plain));
            Assert.Equal(Clears("#clear2") with { Name = "Wipe it" }, ThemeParts.Read(named));
            Assert.Equal(new ThemeParts.Part(null, "Wipe", null), ThemeParts.Read(left));
        });

        static Button Reusing() => new()
        {
            Content = "Wipe", Theme = Assert.IsType<ControlTheme>(new StaticResourceExtension("FluentTextBoxButton").ProvideValue(new Markup())),
        };
    }, CancellationToken.None);

    /// <summary>
    /// A name, a tooltip, an id and a help text the host gives a part in any way it has win, as the part is first shown and once
    /// the row has given its parts everything anew, whether the part takes the package's words or, as the first of a split button's
    /// two does, its control's.
    /// </summary>
    [Theory]
    [MemberData(nameof(Ways))]
    public Task What_a_host_gives_a_part_wins(HostTheme theme, HostsWay way) => Session.Dispatch(() =>
    {
        string[] names = ["PART_PrimaryButton", "PART_SecondaryButton"];
        Application application = HostEditors.Start(theme);
        SplitButton split = new() { Content = "Run" };
        AutomationProperties.SetName(split, "Runs it");
        AutomationProperties.SetHelpText(split, "What it is read with");
        switch (way)
        {
            case HostsWay.Template:
                split.Template = new FuncControlTemplate<SplitButton>((_, scope) =>
                {
                    StackPanel both = new();
                    both.Children.AddRange(names.Select(name => new Button { Name = name }.RegisterInNameScope(scope)));
                    Assert.All(both.Children, part => GiveAll(part, BindingPriority.Template));
                    return both;
                });
                break;
            case HostsWay.ControlTheme:
                Assert.True(application.TryFindResource(typeof(SplitButton), out object? standard));
                split.Theme = new ControlTheme(typeof(SplitButton)) { BasedOn = Assert.IsType<ControlTheme>(standard) };
                Assert.All(names, name => split.Theme.Children.Add(GivingAll(name, selector => selector.Nesting())));
                break;
            case HostsWay.Style:
                application.Styles.AddRange(names.Select(name => GivingAll(name, selector => selector.OfType<SplitButton>())));
                break;
            case HostsWay.Instance:
                split.TemplateApplied += (_, e) => Assert.All(names, name => GiveAll(Assert.IsType<Button>(e.NameScope.Find(name)), BindingPriority.LocalValue));
                break;
            case HostsWay.CurrentValue:
                split.TemplateApplied += (_, e) => Assert.All(names, name => GiveAll(Assert.IsType<Button>(e.NameScope.Find(name)), priority: null));
                break;
        }

        Control row = HostEditors.Marked(HostEditors.Property(Path), split);
        ShownContent.WhileShown([row], window =>
        {
            if (way == HostsWay.StyleAddedLater)
            {
                Assert.Equal(
                    [
                        (new ThemeParts.Part(Path + "#primary", "Runs it", null), "What it is read with"),
                        (new ThemeParts.Part(Path + "#more", "[TipMoreOptions]", "[TipMoreOptions]"), null),
                    ],
                    ReadBoth());
                window.Styles.AddRange(names.Select(name => GivingAll(name, selector => selector.OfType<SplitButton>())));
                Dispatcher.UIThread.RunJobs();
            }

            (ThemeParts.Part, string?)[] hosts = [.. names.Select(name => (new ThemeParts.Part("its id", $"The name of {name}", "Its tooltip"), "Its help text"))];
            Assert.Equal(hosts, ReadBoth());

            row.DataContext = HostEditors.Property("settings.other");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(hosts, ReadBoth());
        });

        (ThemeParts.Part, string?)[] ReadBoth() =>
        [
            .. names.Select(name => Assert.Single(split.GetVisualDescendants().OfType<Button>(), part => part.Name == name))
                    .Select(part => (ThemeParts.Read(part), AutomationProperties.GetHelpText(part))),
        ];

        static void GiveAll(Control part, BindingPriority? priority)
        {
            Give(AutomationProperties.NameProperty, $"The name of {part.Name}");
            Give(ToolTip.TipProperty, "Its tooltip");
            Give(AutomationProperties.AutomationIdProperty, "its id");
            Give(AutomationProperties.HelpTextProperty, "Its help text");

            void Give<T>(StyledProperty<T> property, T value)
            {
                if (priority is { } at)
                {
                    part.SetValue(property, value, at);
                }
                else
                {
                    part.SetCurrentValue(property, value);
                }
            }
        }

        static Style GivingAll(string name, Func<Selector?, Selector> owner) => new(selector => owner(selector).Template().OfType<Button>().Name(name))
        {
            Setters =
            {
                new Setter(AutomationProperties.NameProperty, $"The name of {name}"),
                new Setter(ToolTip.TipProperty, "Its tooltip"),
                new Setter(AutomationProperties.AutomationIdProperty, "its id"),
                new Setter(AutomationProperties.HelpTextProperty, "Its help text"),
            },
        };
    }, CancellationToken.None);

    /// <summary>A part the host gives one of the three takes the other two, and keeps its number where it has an id of the host's.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_part_the_host_gives_one_of_the_three_takes_the_others(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = HostEditors.Start(theme);
        application.Styles.AddRange(
        [
            GivingOne("named", AutomationProperties.NameProperty),
            GivingOne("identified", AutomationProperties.AutomationIdProperty),
            GivingOne("tipped", ToolTip.TipProperty),
        ]);
        SplitButton[] splits = [.. new[] { "named", "identified", "tipped" }.Select(kind => new SplitButton { Content = "Run", Name = kind })];
        StackPanel editor = new();
        editor.Children.AddRange(splits);

        ShownContent.WhileShown([HostEditors.Row(Path, editor)], _ =>
        {
            Assert.Equal(
                [
                    new ThemeParts.Part(Path + "#more", "The host's", "[TipMoreOptions]"),
                    new ThemeParts.Part("The host's", "[TipMoreOptions]", "[TipMoreOptions]"),
                    new ThemeParts.Part(Path + "#more3", "[TipMoreOptions]", "The host's"),
                ],
                splits.Select(split => ThemeParts.Read(MoreOf(split))));
        });

        // By name: what a style picks by class it gives above the package's priority, so it would win whatever the package gave.
        static Style GivingOne(string kind, AvaloniaProperty property) =>
            new(selector => MorePart(selector.OfType<SplitButton>().Name(kind))) { Setters = { new Setter(property, "The host's") } };
    }, CancellationToken.None);

    /// <summary>
    /// The tooltip a host gives a list opens where the host has it, at the pointer where it says nothing of that; and the package's
    /// opens at the place the host gives it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Where_a_list_s_tooltip_opens_stays_the_host_s_where_the_host_gives_either(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = HostEditors.Start(theme);
        application.Styles.AddRange(
        [
            Giving("tipped", new Setter(ToolTip.TipProperty, "The host's")),
            Giving("placed", new Setter(ToolTip.PlacementProperty, PlacementMode.Right), new Setter(ToolTip.VerticalOffsetProperty, 4.0)),
        ]);
        PipsPager[] pagers = [.. new[] { "tipped", "placed" }.Select(kind => new PipsPager { NumberOfPages = 2, Name = kind })];
        StackPanel editor = new();
        editor.Children.AddRange(pagers);

        ShownContent.WhileShown([HostEditors.Row(Path, editor)], _ =>
            Assert.Equal(
                [("The host's", PlacementMode.Pointer, 20.0), ("[TipPageList]", PlacementMode.Right, 4.0)],
                pagers.Select(PagesOf).Select(pages => (ToolTip.GetTip(pages), ToolTip.GetPlacement(pages), ToolTip.GetVerticalOffset(pages)))));

        // By name: what a style picks by class it gives above the package's priority, so it would win whatever the package gave.
        static Style Giving(string kind, params Setter[] setters)
        {
            Style style = new(selector => selector.OfType<PipsPager>().Name(kind).Template().OfType<ListBox>().Name("PART_PipsPagerList"));
            foreach (Setter setter in setters)
            {
                style.Setters.Add(setter);
            }

            return style;
        }
    }, CancellationToken.None);

    /// <summary>
    /// A name a host's style gives through a binding whose first value comes late is the host's from the start: the package
    /// gives none, and the host's shows as it arrives and stays once the row has given its parts everything anew. So is a
    /// tooltip the host's style sets to null, which says that the part has none.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task What_a_host_s_style_gives_late_shows_as_it_arrives_and_a_tooltip_it_sets_to_null_is_none(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = HostEditors.Start(theme);
        Late late = new();
        application.Styles.Add(new Style(selector => MorePart(selector.OfType<SplitButton>()))
        {
            Setters = { new Setter(AutomationProperties.NameProperty, late.ToBinding()), new Setter(ToolTip.TipProperty, null) },
        });
        SplitButton split = new() { Content = "Run" };
        Control row = HostEditors.Marked(HostEditors.Property(Path), split);

        ShownContent.WhileShown([row], _ =>
        {
            Button more = MoreOf(split);
            Assert.Equal((null, null, Path + "#more"), (AutomationProperties.GetName(more), ToolTip.GetTip(more), AutomationProperties.GetAutomationId(more)));

            late.Give("The host's, late");
            Assert.Equal("The host's, late", ShownContent.PeerName(more));

            row.DataContext = HostEditors.Property("settings.other");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new ThemeParts.Part("settings.other#more", "The host's, late", null), ThemeParts.Read(more));
        });
    }, CancellationToken.None);

    /// <summary>
    /// A control the host marks a row no more gives each of its parts back what it had, as though nothing had been given, though
    /// it was given twice, but for a name the part has wherever it is; and marked again gives it all again.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task What_is_taken_back_leaves_a_part_as_though_nothing_had_been_given(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        SplitButton split = new() { Content = "Run" };
        AutomationProperties.SetName(split, "Runs it");
        AutomationProperties.SetHelpText(split, "What it is read with");
        PipsPager pager = new() { NumberOfPages = 2 };
        NumericUpDown number = new();
        Control row = HostEditors.Marked(HostEditors.Property(Path), new StackPanel { Children = { split, pager, number } });
        AvaloniaProperty[] properties =
        [
            AutomationProperties.NameProperty, ToolTip.TipProperty, ToolTip.PlacementProperty, ToolTip.VerticalOffsetProperty,
            AutomationProperties.HelpTextProperty, AutomationProperties.AutomationIdProperty,
        ];

        ShownContent.WhileShown([row], _ =>
        {
            Control[] parts =
            [
                .. split.GetVisualDescendants()
                        .OfType<Button>()
                        .Where(part => part.TemplatedParent == split)
                        .OrderBy(part => part.Name, StringComparer.Ordinal),
                PagesOf(pager),
            ];
            Assert.Equal(Given(Path), parts.Select(ThemeParts.Read));
            Assert.Equal((PlacementMode.Bottom, 0.0), (ToolTip.GetPlacement(parts[^1]), ToolTip.GetVerticalOffset(parts[^1])));
            Assert.Equal(["What it is read with", null, null], parts.Select(AutomationProperties.GetHelpText));

            row.DataContext = HostEditors.Property("settings.other");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Given("settings.other"), parts.Select(ThemeParts.Read));

            PropertyEditorWrapper.SetIsRow(row, false);
            Dispatcher.UIThread.RunJobs();
            Border untouched = new();
            foreach (Control part in parts)
            {
                Assert.All(properties, property => Assert.False(part.IsSet(property), $"{property} of {part.Name} is still set."));
                Assert.All(
                    properties,
                    property => Assert.Equal((BindingPriority.Unset, untouched.GetValue(property)), (part.GetDiagnostic(property).Priority, part.GetValue(property))));
            }

            RepeatButton raises = Assert.Single(number.GetVisualDescendants().OfType<RepeatButton>(), part => part.Name == "PART_IncreaseButton");
            Assert.Equal(new ThemeParts.Part(null, "[LabelSpinnerIncrease]", null), ThemeParts.Read(raises));

            PropertyEditorWrapper.SetIsRow(row, true);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Given("settings.other"), parts.Select(ThemeParts.Read));
        });

        static ThemeParts.Part[] Given(string path) =>
        [
            new(path + "#primary", "Runs it", null), new(path + "#more", "[TipMoreOptions]", "[TipMoreOptions]"),
            new(path + "#pages", "[TipPageList]", "[TipPageList]"),
        ];
    }, CancellationToken.None);

    /// <summary>
    /// The thumb of a slider of Semi's <c>ToolTip</c> class shows the slider's value, which a person asked the theme for, from
    /// the first or once the class is set, and the package's words while it is not.
    /// </summary>
    [Fact]
    public Task A_slider_s_thumb_shows_its_value_where_the_host_asks_Semi_for_it() => Session.Dispatch(() =>
    {
        HostEditors.Start(HostTheme.Semi);
        Slider asked = new() { Maximum = 10, Value = 4, Classes = { "ToolTip" } };
        Slider later = new() { Maximum = 10, Value = 4 };

        ShownContent.WhileShown([HostEditors.Row(Path, new StackPanel { Children = { asked, later } })], _ =>
        {
            string value = 4.0.ToString("f", System.Globalization.CultureInfo.CurrentCulture);
            Assert.Equal(new ThemeParts.Part(Path + "#thumb", "[TipSliderThumb]", value), ThemeParts.Read(ThumbOf(asked)));
            Assert.Equal(new ThemeParts.Part(Path + "#thumb2", "[TipSliderThumb]", "[TipSliderThumb]"), ThemeParts.Read(ThumbOf(later)));

            later.Classes.Add("ToolTip");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(value, ToolTip.GetTip(ThumbOf(later)));

            later.Classes.Remove("ToolTip");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("[TipSliderThumb]", ToolTip.GetTip(ThumbOf(later)));
        });

        static Thumb ThumbOf(Slider slider) => Assert.Single(slider.GetVisualDescendants().OfType<Thumb>());
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // The package's own controls in a host's editor
    // -----------------------------------------------------------------------

    /// <summary>
    /// A JSON block and a description's link a host's editor holds beside a standard control are covered by the package's
    /// styles as they are elsewhere: the block's bars by its own id, in the package's words, and the link in the palette's
    /// colour.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_package_s_own_controls_in_a_host_s_editor_are_covered_as_elsewhere(HostTheme theme) => Session.Dispatch(() =>
    {
        HostEditors.Start(theme);
        JsonHighlightBlock block = new() { Json = "{ \"a\": 1 }", Height = 100 };
        LinkifiedTextBlock text = new() { SourceText = "See https://example.com/docs" };
        ScrollViewer beside = new() { Height = 60, Content = new Border { Width = 2000, Height = 2000 } };

        ShownContent.WhileShown([HostEditors.Row(Path, new StackPanel { Children = { beside, block, text } })], _ =>
        {
            ThemeParts.ShowEach(block);
            ThemeParts.ShowEach(beside);
            Assert.Equal(ThemeParts.InOrder(ThemeParts.OfAScrollingView("JsonHighlight")), ThemeParts.InOrder(ThemeParts.In(block)));
            Assert.Equal(ThemeParts.InOrder(StandardControls.Bars(Path)), ThemeParts.InOrder(ThemeParts.In(beside)));

            HyperlinkButton link = Assert.Single(DescriptionLinks.In(text));
            Assert.Equal("LinkifiedText#link:https://example.com/docs", AutomationProperties.GetAutomationId(link));
            Assert.Equal(
                Palette.ColourIn(Palette.Dictionary(), ThemeVariant.Light, EditorColors.LinkBrush),
                Assert.IsAssignableFrom<ISolidColorBrush>(DescriptionLinks.WordsOf(link).Foreground).Color);
        });
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>A box that shows its clear button: under Semi by its template, and under Fluent while it has the focus.</summary>
    private static TextBox ClearableBox() => new() { Classes = { "clearButton" }, Text = "a" };

    private static Button? ClearButtonOf(TextBox box) =>
        box.InnerRightContent as Button ?? box.GetVisualDescendants().OfType<Button>().SingleOrDefault(button => button.Name == "PART_ClearButton");

    private static ThemeParts.Part Clears(string role) => new(Path + role, "[TipClearText]", "[TipClearText]");

    private static Selector MorePart(Selector owner) => owner.Template().OfType<Button>().Name("PART_SecondaryButton");

    private static Button MoreOf(SplitButton split) =>
        Assert.Single(split.GetVisualDescendants().OfType<Button>(), button => button.Name == "PART_SecondaryButton");

    private static ListBox PagesOf(PipsPager pager) => Assert.Single(pager.GetVisualDescendants().OfType<ListBox>());

    /// <summary>The part that stands for the one control of <paramref name="kind"/> in <paramref name="row"/>.</summary>
    private static Control WhatStandsFor(string kind, Control row, HostTheme theme)
    {
        string? id = Assert.Single(StandardControls.PartsOf(kind, Path, theme), part => part.Name == StandardControls.Name).Id;
        return Assert.Single(ThemeParts.ControlsIn(row), part => AutomationProperties.GetAutomationId(part) == id);
    }

    private static string? HelpOf(Control part) => ControlAutomationPeer.CreatePeerForElement(part).GetHelpText();

    private sealed class OwnTextBox : TextBox
    {
        protected override Type StyleKeyOverride => typeof(TextBox);
    }

    private sealed class OwnNumericUpDown : NumericUpDown
    {
        protected override Type StyleKeyOverride => typeof(NumericUpDown);
    }

    private sealed class OwnSlider : Slider
    {
        protected override Type StyleKeyOverride => typeof(Slider);
    }

    private sealed class OwnExpander : Expander
    {
        protected override Type StyleKeyOverride => typeof(Expander);
    }

    /// <summary>What a static resource in a host's markup asks for what is above it: the application alone.</summary>
    private sealed class Markup : IServiceProvider, IAvaloniaXamlIlParentStackProvider
    {
        public IEnumerable<object> Parents => [Application.Current!];

        public object? GetService(Type serviceType) => serviceType == typeof(IAvaloniaXamlIlParentStackProvider) ? this : null;
    }

    /// <summary>A value a host's binding has none of yet.</summary>
    private sealed class Late : IObservable<object?>
    {
        private readonly List<IObserver<object?>> _observers = [];

        public IDisposable Subscribe(IObserver<object?> observer)
        {
            _observers.Add(observer);
            return new Subscription(() => _observers.Remove(observer));
        }

        internal void Give(object? value)
        {
            Assert.NotEmpty(_observers);
            foreach (IObserver<object?> observer in _observers.ToArray())
            {
                observer.OnNext(value);
            }
        }

        private sealed class Subscription(Action end) : IDisposable
        {
            public void Dispose() => end();
        }
    }
}
