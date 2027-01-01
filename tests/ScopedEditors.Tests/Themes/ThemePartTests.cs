using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Behaviors;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Themes;

/// <summary>
/// Each interactive part a theme's templates write in a property's row and in the JSON block, hidden or in a popup too, has
/// a name, an automation id built from its control's and a tooltip, in the host's words, but for a scroll bar and its parts
/// and a box that stands for its control, over which the control's own shows; a part of a host's own control keeps what its
/// theme gives it (<c>plans/00010</c>, decision 9).
/// </summary>
public sealed class ThemePartTests : IDisposable
{
    private const string Path = "settings.part";
    private const string Name = "part";
    private const string Description = "What it is for.";

    public ThemePartTests()
    {
        WrapperStrings.ResetForTesting();
    }

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    /// <summary>A row of each kind of editor, editable and locked.</summary>
    public static MatrixTheoryData<HostTheme, string, bool> EditorsEditableAndLocked =>
        new([HostTheme.Semi, HostTheme.Fluent], EditorKinds.All, [false, true]);

    /// <summary>The editors that show a box inside another control, which has the focus and stands for it.</summary>
    public static MatrixTheoryData<HostTheme, string> EditorsWithAnInnerBox => new([HostTheme.Semi, HostTheme.Fluent], ["Number", "FreeFormEnum"]);

    /// <summary>Those with one a theme hides too, as it does the box of a combo box that takes its own values alone.</summary>
    public static MatrixTheoryData<HostTheme, string> EditorsThatHoldAnInnerBox =>
        new([HostTheme.Semi, HostTheme.Fluent], ["Number", "FreeFormEnum", "StrictEnum"]);

    /// <summary>An open list of suggestions with room below it in its window, and one at the window's foot.</summary>
    public static MatrixTheoryData<HostTheme, bool> ListsOfSuggestions => new([HostTheme.Semi, HostTheme.Fluent], [true, false]);

    /// <summary>The editors whose controls stay as a row takes another property, and which hold a part of a theme's.</summary>
    public static MatrixTheoryData<HostTheme, string> EditorsThatStay =>
        new([HostTheme.Semi, HostTheme.Fluent], ["String", "Path", "StrictEnum", "FreeFormEnum", "Number", "List"]);

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public void Dispose()
    {
        WrapperStrings.ResetForTesting();
    }

    // -----------------------------------------------------------------------
    // What each part has
    // -----------------------------------------------------------------------

    /// <summary>
    /// In a row of each kind of editor, an object's holding the row of a setting inside it, and in a locked one, whose input is
    /// disabled with all its parts.
    /// </summary>
    [Theory]
    [MemberData(nameof(EditorsEditableAndLocked))]
    public Task Each_part_of_a_theme_s_in_a_row_has_its_name_its_tooltip_and_its_id(HostTheme theme, string kind, bool locked) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        PropertyEditorWrapper row = Row(kind, Path, locked);

        ShownContent.WhileShown([row], _ =>
        {
            ThemeParts.ShowEach(row);
            Assert.Equal(ThemeParts.InOrder(ThemeParts.OfAnEditor(kind, Path, Name, theme)), ThemeParts.InOrder(ThemeParts.In(row)));
            Assert.Equal(locked && kind != "Boolean", ThemeParts.ControlsIn(row).Any(part => !part.IsEffectivelyEnabled));
        });
    }, CancellationToken.None);

    /// <summary>
    /// The package's styles give each part of its own rows all it has, but for the names the helper gives everywhere. In a row it
    /// also gives what no style has set, as it does in a host's editor, and so would hide that a style had stopped giving it, or
    /// gave it to an enabled part alone.
    /// </summary>
    [Theory]
    [MemberData(nameof(EditorsEditableAndLocked))]
    public Task Each_part_of_a_theme_s_in_a_row_has_it_all_from_the_package_s_styles(HostTheme theme, string kind, bool locked) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        PropertyEditorWrapper row = Row(kind, Path, locked);

        // Its styles pick it by type and class. To the helper, which has nothing but its mark, it is a row no more.
        PropertyEditorWrapper.SetIsRow(row, false);
        ShownContent.WhileShown([row], _ =>
        {
            ThemeParts.ShowEach(row);
            Assert.Equal(ThemeParts.InOrder(ThemeParts.OfAnEditor(kind, Path, Name, theme)), ThemeParts.InOrder(ThemeParts.In(row)));
            Assert.Equal(locked && kind != "Boolean", ThemeParts.ControlsIn(row).Any(part => !part.IsEffectivelyEnabled));

            // The row inside an object's is marked, and is a string's, which has a case of its own.
            Assert.All(
                ThemeParts.ControlsIn(row).Where(part => !AutomationProperties.GetAutomationId(part)!.StartsWith($"{Path}.inside", StringComparison.Ordinal)),
                part => Assert.NotEqual(true, GivenPart.Find(part)?.IsInRow));
        });
    }, CancellationToken.None);

    /// <summary>
    /// The button that reveals a box's text has all of it from the package's styles whichever kind of toggle a theme makes it:
    /// Semi 12.1.0 writes a plain toggle button there, and 12.1.0.2 a switch of the same name.
    /// </summary>
    [Theory]
    [InlineData(typeof(ToggleButton))]
    [InlineData(typeof(ToggleSwitch))]
    public Task The_button_that_reveals_a_text_has_it_all_whichever_toggle_a_theme_makes_it(Type kind) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, HostTheme.Semi);
        application.Styles.Add(new Style(selector => selector.OfType<TextBox>())
        {
            Setters = { new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<TextBox>((_, scope) => WithAToggle(scope))) },
        });
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        PropertyEditorWrapper row = Row("String", Path);
        PropertyEditorWrapper.SetIsRow(row, false);

        ShownContent.WhileShown([row], _ =>
        {
            ToggleButton reveals = Assert.Single(row.GetVisualDescendants().OfType<ToggleButton>(), toggle => toggle.Name == "PART_RevealButton");
            Assert.IsType(kind, reveals);
            Assert.Equal(new ThemeParts.Part(Path + "#reveal", "[TipRevealText]", "[TipRevealText]"), ThemeParts.Read(reveals));
            Assert.Null(GivenPart.Find(reveals));
        });

        Panel WithAToggle(INameScope scope)
        {
            ToggleButton toggle = Assert.IsAssignableFrom<ToggleButton>(Activator.CreateInstance(kind));
            toggle.Name = "PART_RevealButton";
            return new Panel
            {
                Children =
                {
                    new TextPresenter { Name = "PART_TextPresenter" }.RegisterInNameScope(scope),
                    toggle.RegisterInNameScope(scope),
                },
            };
        }
    }, CancellationToken.None);

    /// <summary>
    /// Each button does what its id and its name say: whoever is read "Page down" and presses sees the next page, and a harness
    /// that asks for <c>#clear</c> empties the box.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_button_of_a_theme_s_does_what_its_id_says(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        JsonHighlightBlock block = new() { Json = string.Join('\n', Enumerable.Repeat(new string('1', 150), 60)), Width = 200, Height = 100 };
        PropertyEditorWrapper number = Row("Number", "settings.number");
        PropertyEditorWrapper text = Row("String", "settings.text");
        PropertyEditorWrapper choice = Row("StrictEnum", "settings.choice");

        ShownContent.WhileShown([block, number, text, choice], _ =>
        {
            foreach (Control shown in (Control[])[block, number, text, choice])
            {
                ThemeParts.ShowEach(shown);
            }

            Size small = block.SmallChange;
            Size page = block.LargeChange;
            Assert.True(small.Width < page.Width && small.Height < page.Height);
            foreach ((string role, Vector expected) in ((string, Vector)[])
                     [
                         ("#hscroll#left", new(-small.Width, 0)), ("#hscroll#page-left", new(-page.Width, 0)),
                         ("#hscroll#page-right", new(page.Width, 0)), ("#hscroll#right", new(small.Width, 0)),
                         ("#vscroll#up", new(0, -small.Height)), ("#vscroll#page-up", new(0, -page.Height)),
                         ("#vscroll#page-down", new(0, page.Height)), ("#vscroll#down", new(0, small.Height)),
                     ])
            {
                Vector from = new(300, 300);
                block.Offset = from;
                Dispatcher.UIThread.RunJobs();
                Press(block, "JsonHighlight" + role);
                Assert.Equal((role, expected), (role, block.Offset - from));
            }

            NumericUpDown value = Assert.Single(number.GetVisualDescendants().OfType<NumericUpDown>());
            value.Value = 5;
            Press(number, "settings.number#increase");
            Assert.Equal(6, value.Value);
            Press(number, "settings.number#decrease");
            Assert.Equal(5, value.Value);

            // Semi's template alone holds these three.
            if (theme == HostTheme.Semi)
            {
                TextBox box = Assert.Single(text.GetVisualDescendants().OfType<TextBox>());
                box.Text = "typed";
                Press(text, "settings.text#reveal");
                Assert.Equal((true, "typed"), (box.RevealPassword, box.Text));
                Press(text, "settings.text#clear");
                Assert.True(string.IsNullOrEmpty(box.Text));

                ComboBox combo = Assert.Single(choice.GetVisualDescendants().OfType<ComboBox>());
                combo.SelectedIndex = 1;
                Press(choice, "settings.choice#clear");
                Assert.Equal(-1, combo.SelectedIndex);
            }
        });

        static void Press(Control shown, string id)
        {
            AutomationPeer peer = ControlAutomationPeer.CreatePeerForElement(
                Assert.Single(ThemeParts.ControlsIn(shown), part => AutomationProperties.GetAutomationId(part) == id));
            if (peer is IToggleProvider toggles)
            {
                toggles.Toggle();
            }
            else
            {
                Assert.IsAssignableFrom<IInvokeProvider>(peer).Invoke();
            }

            Dispatcher.UIThread.RunJobs();
        }
    }, CancellationToken.None);

    /// <summary>
    /// In the JSON block, whose own id is a constant, or the host's where the host gives it one. In a block whose id the
    /// host takes away or empties no part has one, since a role alone would be the same in each such block.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_part_of_a_theme_s_in_the_JSON_block_has_its_name_and_its_id(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        JsonHighlightBlock block = new() { Json = "{ \"a\": 1 }", Height = 100 };

        ShownContent.WhileShown([block], _ =>
        {
            ThemeParts.ShowEach(block);
            Assert.Equal(ThemeParts.InOrder(ThemeParts.OfAScrollingView("JsonHighlight")), ThemeParts.InOrder(ThemeParts.In(block)));

            AutomationProperties.SetAutomationId(block, "backup");
            Assert.Equal(ThemeParts.InOrder(ThemeParts.OfAScrollingView("backup")), ThemeParts.InOrder(ThemeParts.In(block)));

            foreach (string? none in (string?[])[null, ""])
            {
                AutomationProperties.SetAutomationId(block, none);
                Assert.All(ThemeParts.In(block), part => Assert.Null(part.Id));
            }
        });
    }, CancellationToken.None);

    /// <summary>
    /// A part takes the words there are as it is shown, as the rest of its row does: the host's, once the host has set
    /// them, though the theme's files were loaded before.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_part_takes_the_words_there_are_as_it_is_shown(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        StackPanel rows = new() { Children = { Row("Number", "settings.before") } };

        ShownContent.WhileShown([rows], _ =>
        {
            ThemeParts.ShowEach(rows);
            ThemeParts.Part[] before = ThemeParts.In(rows);
            Assert.Contains(new ThemeParts.Part("settings.before#increase", "Increase value", "Increase the value"), before);
            Assert.Contains(new ThemeParts.Part("settings.before#text#vscroll#up", "Line up", null), before);

            WrapperStrings.Resolver = ThemeParts.InBrackets;
            PropertyEditorWrapper after = Row("Number", Path);
            rows.Children.Add(after);
            Dispatcher.UIThread.RunJobs();
            ThemeParts.ShowEach(after);
            Assert.Equal(ThemeParts.InOrder(ThemeParts.OfAnEditor("Number", Path, Name, theme)), ThemeParts.InOrder(ThemeParts.In(after)));
        });
    }, CancellationToken.None);

    /// <summary>
    /// A row given another property keeps its editor's controls, whose parts take that property's path into their ids, and
    /// an inner box its name.
    /// </summary>
    [Theory]
    [MemberData(nameof(EditorsThatStay))]
    public Task A_part_follows_its_row_to_another_property(HostTheme theme, string kind) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        PropertyEditorWrapper row = Row(kind, Path);

        ShownContent.WhileShown([row], _ =>
        {
            ThemeParts.ShowEach(row);
            Control[] parts = ThemeParts.ControlsIn(row);

            row.DataContext = EditorKinds.Editor(kind, "settings.other", "Something else.");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(parts, ThemeParts.ControlsIn(row));
            Assert.Equal(ThemeParts.InOrder(ThemeParts.OfAnEditor(kind, "settings.other", "other", theme)), ThemeParts.InOrder(ThemeParts.In(row)));
        });
    }, CancellationToken.None);

    /// <summary>An object's editor keeps its header too as its row takes another object, whose rows are built anew.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task An_object_s_header_follows_its_row_to_another_object(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        PropertyEditorWrapper row = Row("Object", Path);

        ShownContent.WhileShown([row], _ =>
        {
            Control header = Assert.Single(ThemeParts.ControlsIn(row), part => part.Name == "ExpanderHeader");
            Assert.Equal(Path + "#header", AutomationProperties.GetAutomationId(header));

            row.DataContext = EditorKinds.Editor("Object", "settings.other");
            Dispatcher.UIThread.RunJobs();

            Assert.Same(header, Assert.Single(ThemeParts.ControlsIn(row), part => part.Name == "ExpanderHeader"));
            Assert.Equal(new ThemeParts.Part("settings.other#header", "[LabelObjectSettings]", "[TipObjectSettings]"), ThemeParts.Read(header));
        });
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // The tooltip a person sees
    // -----------------------------------------------------------------------

    /// <summary>
    /// Pointed at, the box inside a numeric box or an auto-complete box shows the control's own tooltip, the property's
    /// description, so it opens as the control's does, and it shows on a locked row too, where the box is disabled.
    /// </summary>
    [Theory]
    [MemberData(nameof(EditorsWithAnInnerBox))]
    public Task The_box_inside_an_input_shows_the_description_on_an_editable_row_and_on_a_locked_one(HostTheme theme, string kind) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            OpenTooltips.WithoutDelay(application);
            PropertyEditorWrapper editable = Row(kind, "settings.editable");
            PropertyEditorWrapper locked = new() { DataContext = EditorKinds.Editor(kind, "settings.locked", Description, locked: true) };

            ShownContent.WhileShown([editable, locked], window =>
            {
                Assert.Equal((true, false), (InnerBoxOf(editable).IsEffectivelyEnabled, InnerBoxOf(locked).IsEffectivelyEnabled));
                string control = kind == "Number" ? nameof(NumericUpDown) : nameof(AutoCompleteBox);
                foreach (PropertyEditorWrapper row in (PropertyEditorWrapper[])[editable, locked])
                {
                    Assert.Equal([$"{control}: {Description}"], OpenTooltips.At(window, DescriptionLinks.CentreOf(window, InnerBoxOf(row))));
                }
            });
        }, CancellationToken.None);

    /// <summary>
    /// The box is read with its control's help text, the property's description, as the row is given another property too. Of
    /// a property with none it is read with its placeholder, as it was before, and not with its own name again, which is what
    /// the control's tooltip says there.
    /// </summary>
    [Theory]
    [MemberData(nameof(EditorsThatHoldAnInnerBox))]
    public Task The_box_inside_an_input_is_read_with_its_control_s_help_text(HostTheme theme, string kind) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        PropertyEditorWrapper row = Row(kind, Path);

        ShownContent.WhileShown([row], _ =>
        {
            Control box = Assert.Single(ThemeParts.ControlsIn(row), part => AutomationProperties.GetAutomationId(part) == IdOfTheInnerBox(kind));
            Assert.Equal(Description, HelpOf(box));

            foreach ((string? description, string read) in ((string?, string)[])[("Something else.", "Something else."), (null, "(not set)")])
            {
                row.DataContext = EditorKinds.Editor(kind, "settings.other", description);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(read, HelpOf(box));
            }
        });
    }, CancellationToken.None);

    /// <summary>
    /// While it has an error the box is read with that, as it was before it took its control's help text, which a peer reads
    /// before an error, and afterwards with its help text again.
    /// </summary>
    /// <remarks>
    /// The error is its control's where the theme's template hands the box those, as a person's entry that a host refuses
    /// gives one, and is set on the box itself where it does not: in Fluent's numeric box and in a combo box.
    /// </remarks>
    [Theory]
    [MemberData(nameof(EditorsThatHoldAnInnerBox))]
    public Task The_box_inside_an_input_is_read_with_its_error_while_it_has_one(HostTheme theme, string kind) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        PropertyEditorWrapper row = Row(kind, Path);

        ShownContent.WhileShown([row], _ =>
        {
            Control box = Assert.Single(ThemeParts.ControlsIn(row), part => AutomationProperties.GetAutomationId(part) == IdOfTheInnerBox(kind));
            bool takesItsControls = (kind, theme) is ("FreeFormEnum", _) or ("Number", HostTheme.Semi);
            Control refused = takesItsControls ? Assert.IsAssignableFrom<Control>(box.TemplatedParent) : box;

            DataValidationErrors.SetErrors(refused, ["There is no such value."]);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("There is no such value.", HelpOf(box));

            DataValidationErrors.ClearErrors(refused);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Description, HelpOf(box));
        });
    }, CancellationToken.None);

    /// <summary>
    /// Pointed at, an open list of suggestions shows its tooltip below it, or above it where its window has no room there, and
    /// so over none of them: whoever rests on one suggestion and then presses the next has the next.
    /// </summary>
    [Theory]
    [MemberData(nameof(ListsOfSuggestions))]
    public Task The_tooltip_of_a_list_of_suggestions_covers_none_of_them(HostTheme theme, bool roomBelow) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        OpenTooltips.WithoutDelay(application);
        Border above = new();
        PropertyEditorWrapper row = Row("FreeFormEnum", Path);

        ShownContent.WhileShown([above, row], window =>
        {
            AutoCompleteBox box = Assert.Single(row.GetVisualDescendants().OfType<AutoCompleteBox>());
            ListBox list = Opened();
            if (!roomBelow)
            {
                double room = window.ClientSize.Height - PlaceOf(list).Bottom;
                box.IsDropDownOpen = false;
                above.Height = room - 10;
                Dispatcher.UIThread.RunJobs();
                list = Opened();
                Assert.Equal(10, window.ClientSize.Height - PlaceOf(list).Bottom, tolerance: 1);
            }

            ListBoxItem[] suggestions = [.. list.GetVisualDescendants().OfType<ListBoxItem>()];
            Assert.Equal(2, suggestions.Length);
            Assert.Equal(["ListBox: Suggestions"], OpenTooltips.At(window, DescriptionLinks.CentreOf(window, suggestions[0])));
            Rect tooltip = PlaceOf(Assert.Single(window.GetVisualDescendants().OfType<ToolTip>()));
            Assert.True(
                roomBelow ? tooltip.Top >= PlaceOf(list).Bottom : tooltip.Bottom <= PlaceOf(list).Top,
                $"The tooltip is at {tooltip}, and the list at {PlaceOf(list)} in a window {window.ClientSize.Height} high.");

            Point next = DescriptionLinks.CentreOf(window, suggestions[1]);
            window.MouseMove(next);
            window.MouseDown(next, MouseButton.Left);
            window.MouseUp(next, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal((EditorKinds.Second, false), (box.Text, box.IsDropDownOpen));

            ListBox Opened()
            {
                box.IsDropDownOpen = true;
                Dispatcher.UIThread.RunJobs();
                return Assert.Single(ThemeParts.Under(box).OfType<ListBox>(), held => held.IsEffectivelyVisible);
            }

            Rect PlaceOf(Control control) => new Rect(control.Bounds.Size).TransformToAABB(control.TransformToVisual(window)!.Value);
        });
    }, CancellationToken.None);

    /// <summary>A scroll bar, which has no tooltip, shows that of the control it scrolls.</summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_scroll_bar_shows_the_tooltip_of_the_control_it_scrolls(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        OpenTooltips.WithoutDelay(application);
        JsonHighlightBlock block = new() { Json = string.Join('\n', Enumerable.Repeat("1,", 100)), Height = 200 };
        ToolTip.SetTip(block, "The backup's contents");

        ShownContent.WhileShown([block], window =>
        {
            ScrollBar bar = Assert.Single(ThemeParts.ControlsIn(block).OfType<ScrollBar>(), bar => bar.IsEffectivelyVisible);
            Assert.Equal(["JsonHighlightBlock: The backup's contents"], OpenTooltips.At(window, DescriptionLinks.CentreOf(window, bar)));
        });
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // What stays the host's
    // -----------------------------------------------------------------------

    /// <summary>
    /// Beside a row, a host's own controls of the same kinds keep their theme's parts: none has an id or a tooltip, nor any of
    /// the package's words but the names of a numeric box's two buttons, which have theirs wherever they are.
    /// </summary>
    /// <remarks>The words are brackets round a key, so that one is told from a theme's own, which are the same in English.</remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_parts_of_a_host_s_own_controls_keep_what_their_theme_gives_them(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        string[] values = ["fast", "safe"];
        Control[] hosts =
        [
            new TextBox(),
            new NumericUpDown(),
            new ComboBox { IsEditable = true, ItemsSource = values },
            new AutoCompleteBox { ItemsSource = values, MinimumPrefixLength = 0, FilterMode = AutoCompleteFilterMode.None },
            new Expander { Header = "Advanced", Content = "The host's." },
            new ScrollViewer { Height = 60, Content = new Border { Width = 2000, Height = 2000 } },
        ];
        foreach (Control control in hosts)
        {
            AutomationProperties.SetAutomationId(control, "host");
            ToolTip.SetTip(control, "The host's own");
        }

        WrapperStrings.Resolver = ThemeParts.InBrackets;
        ShownContent.WhileShown([Row("Number", Path), .. hosts], _ =>
        {
            foreach (Control control in hosts)
            {
                ThemeParts.ShowEach(control);
                ThemeParts.Part[] parts = ThemeParts.In(control);
                Assert.NotEmpty(parts);
                Assert.DoesNotContain(parts, part => part.Id is not null || part.Tip is not null);
                Assert.Equal(
                    control is NumericUpDown ? ["[LabelSpinnerDecrease]", "[LabelSpinnerIncrease]"] : [],
                    parts.Select(part => part.Name).Where(name => name?.StartsWith('[') == true).Order(StringComparer.Ordinal));
            }
        });
    }, CancellationToken.None);

    /// <summary>
    /// What a host's style gives a part, added after the include, replaces what the package gives it, and the parts of
    /// that part take the host's id.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_host_s_style_for_a_part_replaces_what_the_package_gives_it(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        WrapperStrings.Resolver = ThemeParts.InBrackets;
        application.Styles.AddRange(
        [
            Giving(
                selector => NumberInput(selector).Template().OfType<ButtonSpinner>().Template().OfType<RepeatButton>().Name("PART_IncreaseButton"),
                "more"),
            Giving(
                selector => NumberInput(selector).Template().OfType<TextBox>().Template().OfType<ScrollViewer>().Template().OfType<ScrollBar>().Class(":vertical"),
                "up-and-down"),
        ]);
        PropertyEditorWrapper row = Row("Number", Path);

        ShownContent.WhileShown([row], _ =>
        {
            ThemeParts.ShowEach(row);
            const string bar = Path + "#text#vscroll";
            ThemeParts.Part[] expected =
            [
                .. ThemeParts.OfAnEditor("Number", Path, Name, theme).Select(part => part.Id switch
                {
                    Path + "#increase" => new ThemeParts.Part("more", "The host's more", "The host's tooltip for more"),
                    bar => new ThemeParts.Part("up-and-down", "The host's up-and-down", "The host's tooltip for up-and-down"),
                    { } id when id.StartsWith(bar, StringComparison.Ordinal) => part with { Id = "up-and-down" + id[bar.Length..] },
                    var _ => part,
                }),
            ];
            Assert.Equal(ThemeParts.InOrder(expected), ThemeParts.InOrder(ThemeParts.In(row)));
        });

        static Selector NumberInput(Selector? selector) => selector.Class("PropertyEditor").Descendant().OfType<NumericUpDown>().Class("NumberInput");

        static Style Giving(Func<Selector?, Selector> part, string id) => new(part)
        {
            Setters =
            {
                new Setter(AutomationProperties.NameProperty, $"The host's {id}"),
                new Setter(ToolTip.TipProperty, $"The host's tooltip for {id}"),
                new Setter(AutomationProperties.AutomationIdProperty, id),
            },
        };
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // One id for each
    // -----------------------------------------------------------------------

    /// <summary>
    /// In a view of a row of each kind of editor, an enumeration's in both of its own, a JSON block and the menu of a grid
    /// that had none, with each part a theme hides, both bars of each view that scrolls and what each popup holds, no two
    /// controls have one id, and each control a person acts on has one.
    /// </summary>
    /// <remarks>
    /// Left out is the one of an enumeration's two inputs its row hides, which has the other's id and, as it is never
    /// measured, no parts. The menu is the package's and the grid is the host's, whose own parts are passed over, as are a
    /// theme's context menus, which are its own.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_id_is_one_control_s_in_a_view_of_several_rows(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.UseWithAGrid(Application.Current!, theme);
        DataGrid grid = new()
        {
            Height = 100,
            AutoGenerateColumns = false,
            ItemsSource = new[] { "a" },
            Columns = { new DataGridTextColumn { Header = "Name", Binding = new Binding(".") } },
        };
        CopyValue.SetIsEnabled(grid, true);
        Control[] views = [.. EditorKinds.All.Select(kind => Row(kind, $"settings.{kind}")), new JsonHighlightBlock { Json = "{ }", Height = 100 }];

        ShownContent.WhileShown([grid, .. views], _ =>
        {
            ContextMenu menu = Assert.IsType<ContextMenu>(grid.ContextMenu);
            menu.Open(grid);
            Dispatcher.UIThread.RunJobs();
            foreach (Control view in views.Append(menu))
            {
                ThemeParts.ShowEach(view);
            }

            Control[] shown =
            [
                .. views.Append(menu)
                        .SelectMany(ThemeParts.Under)
                        .Where(control => control.TemplatedParent is not null || control.IsEffectivelyVisible),
            ];
            int expected = EditorKinds.All.Sum(kind => ThemeParts.OfAnEditor(kind, Path, Name, theme).Length)
                           + ThemeParts.OfAScrollingView(Path).Length
                           + 2;
            Assert.Equal(expected, shown.Count(control => control.TemplatedParent is not null && ThemeParts.IsInteractive(control)));

            Assert.DoesNotContain(shown.Select(AutomationProperties.GetAutomationId).OfType<string>().CountBy(id => id), count => count.Value > 1);
            Assert.Empty(
                shown.Where(control => ThemeParts.IsInteractive(control) && string.IsNullOrEmpty(AutomationProperties.GetAutomationId(control)))
                     .Select(control => $"{control.GetType().Name} '{ShownContent.PeerName(control)}'"));
        });
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private static PropertyEditorWrapper Row(string kind, string path, bool locked = false) =>
        new() { DataContext = EditorKinds.Editor(kind, path, Description, locked) };

    private static TextBox InnerBoxOf(PropertyEditorWrapper row) =>
        Assert.Single(row.GetVisualDescendants().OfType<TextBox>(), box => box.Name == "PART_TextBox" && box.IsEffectivelyVisible);

    /// <summary>The id of the box inside the input of an editor of <paramref name="kind"/>: its input's, then its role.</summary>
    private static string IdOfTheInnerBox(string kind) => kind == "FreeFormEnum" ? Path + "#free-form#text" : Path + "#text";

    private static string? HelpOf(Control part) => ControlAutomationPeer.CreatePeerForElement(part).GetHelpText();
}
