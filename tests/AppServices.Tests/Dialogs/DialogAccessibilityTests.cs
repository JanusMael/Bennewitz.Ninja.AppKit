using System.Globalization;
using System.Reflection;
using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Bennewitz.Ninja.AppServices.AvaloniaUI.Dialogs;

namespace AppServices.Tests.Dialogs;

/// <summary>
/// Every interactive control in every window the Avalonia package builds has a name a screen reader reads,
/// a tooltip that is not blank, and an automation id unique in its window (<c>plans/00007</c>, decision 4):
/// the six dialogs <c>AvaloniaDialogService</c> shows, and <see cref="FatalErrorDialog"/> and
/// <see cref="NonFatalNoticeDialog"/>. So has every control the package declares, and the content every data
/// template it declares builds has a root named for what it shows (<c>plans/00006</c>, decision 9).
/// </summary>
/// <remarks>
/// <para>
/// Ported from ClaudeForge's <c>AccessibilityCoverageTests</c>, which guarded the two public dialogs. There
/// is no markup to scan, so each window in <see cref="DialogWindows"/> is built for real on the headless UI
/// thread and its logical tree is walked; a window class the package declares that is missing from that
/// table fails. Each control in <see cref="CommonControls"/> is walked the same way, alone in a window of its
/// own, and each template in <see cref="CommonTemplates"/> builds content for each of its sample values, whose
/// root is read. A control or a template class the package declares that is missing from its table fails, and
/// so does a control built as another class, without its style class, with a style key other than that of the
/// standard control it derives from, or with a template or a theme of its own, and a template that gives content
/// it built before.
/// </para>
/// <para>
/// The walk covers the logical tree of the UNSHOWN window, plus any <see cref="ContextMenu"/> hung off a
/// control, because a context menu joins the logical tree only when it opens. The window is deliberately
/// not shown, so this holds what the package builds whatever the theme, and <see cref="ShownWalkTests"/> what a
/// theme adds to it, and what a flyout, a tooltip or a template's content holds. A 📋 or ↗ button needs no root of its own: an <c>InlineUIContainer</c>'s child
/// is in its text block's logical tree, shown or not (measured on 2026-11-19).
/// </para>
/// <para>
/// A name is the one the control's automation peer reports, which is what UI Automation reads. A text
/// block's peer reports its text and ignores an automation name, and holds U+FFFC wherever an inline
/// control sits, itself a symbol; so the rule that a name holds no symbol, no character of category
/// <see cref="UnicodeCategory.OtherSymbol"/> and no mathematical one beyond ASCII, holds every name but that of
/// a <see cref="SelectableTextBlock"/>, which shows a message's text. A text block with a hand cursor
/// stands in for a button, and its text is a name the package gives. The words a caller passes here hold
/// none.
/// </para>
/// <para>
/// Each test of a walk asserts the number of interactive controls first, from its row in the table of windows
/// or of controls. A new control must add its id there, and a count lower than expected means the walker can no
/// longer reach something.
/// </para>
/// <para>
/// ⭐ <b>The tooltip test is XamlQuality's <c>BNXQ1011</c> for controls built in code</b>, which that
/// rule cannot see (<c>plans/00005</c>, decision 5). It requires a tooltip of every control
/// <see cref="IsInteractive"/> requires a name of: one list of what counts, this walker's, and no copy of
/// the rule's list of input types to drift from it.
/// </para>
/// </remarks>
public sealed class DialogAccessibilityTests
{
    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    /// <summary>The name of every window class in the table of windows and of every control class in the table of controls.</summary>
    public static TheoryData<string> WindowsAndControls => new(CommonControls.WalkedRows);

    /// <summary>The name of every control class in the table of controls.</summary>
    public static TheoryData<string> Controls => new(CommonControls.All.Select(entry => entry.Type.Name));

    /// <summary>The name of every data template class in the table of templates.</summary>
    public static TheoryData<string> Templates => new(CommonTemplates.All.Select(entry => entry.Type.Name));

    [Fact]
    public void Every_window_class_the_package_declares_is_in_the_table()
    {
        string[] declared = typeof(FatalErrorDialog).Assembly.GetTypes()
                                                    .Where(type => typeof(Window).IsAssignableFrom(type) && !type.IsAbstract)
                                                    .Select(type => type.FullName!)
                                                    .Order(StringComparer.Ordinal)
                                                    .ToArray();
        string[] tabled = DialogWindows.All.Select(entry => entry.Type.FullName!).Order(StringComparer.Ordinal).ToArray();

        Assert.NotEmpty(declared);
        Assert.True(declared.SequenceEqual(tabled),
            "The table of windows in DialogWindows must hold every window class the Avalonia package declares, "
            + "each with the arguments that build it.\n\nDeclared:\n  " + string.Join("\n  ", declared)
            + "\n\nIn the table:\n  " + string.Join("\n  ", tabled));
    }

    /// <summary>
    /// Every control class the Avalonia package declares, a window aside, and every flyout class, which is no control,
    /// is in the table of controls, so that the walks reach it and its row holds it to its class and its style class
    /// (<c>plans/00006</c>, decision 9). One built where it is shown, of no class of the package's, is
    /// <c>AssemblyQualityTests.BNAQ1010_no_flyout_and_no_data_template_is_made_but_of_a_class_of_the_package_s</c>'s.
    /// </summary>
    [Fact]
    public void Every_control_and_flyout_class_the_package_declares_is_in_the_table()
    {
        string[] declared = typeof(FatalErrorDialog).Assembly.GetTypes()
                                                    .Where(type => (typeof(Control).IsAssignableFrom(type)
                                                                    || typeof(FlyoutBase).IsAssignableFrom(type))
                                                                   && !typeof(Window).IsAssignableFrom(type)
                                                                   && !type.IsAbstract)
                                                    .Select(type => type.FullName!)
                                                    .Order(StringComparer.Ordinal)
                                                    .ToArray();
        string[] tabled = CommonControls.All.Select(entry => entry.Type.FullName!).Order(StringComparer.Ordinal).ToArray();

        Assert.NotEmpty(declared);
        Assert.True(declared.SequenceEqual(tabled),
            "The table of controls in CommonControls must hold every control class and every flyout class the Avalonia "
            + "package declares, a window aside, each with what builds it as a host does and its style class.\n\nDeclared:\n  "
            + string.Join("\n  ", declared) + "\n\nIn the table:\n  " + string.Join("\n  ", tabled));
    }

    /// <summary>
    /// Each row of the table of controls builds an instance of its own class, carrying its style class, by which
    /// a host's style selects it: a selector naming its type selects nothing, since its style key is the standard
    /// control's (<c>plans/00006</c>, decision 7).
    /// </summary>
    [Theory]
    [MemberData(nameof(Controls))]
    public Task Each_control_in_the_table_is_built_as_its_class_and_carries_its_style_class(string control) =>
        Session.Dispatch(() =>
        {
            CommonControls.Entry entry = CommonControls.Named(control);
            Control built = entry.Build();

            Assert.IsType(entry.Type, built);
            Assert.True(built.Classes.Contains(entry.StyleClass),
                $"{control} must carry the style class \"{entry.StyleClass}\", by which a host's style selects it, "
                + $"since a selector naming its type selects nothing. It carries: {string.Join(", ", built.Classes)}.");
        }, CancellationToken.None);

    /// <summary>
    /// Each row of the table of controls is styled as the standard Avalonia control it derives from: its style key is
    /// the nearest of its base types that the package does not declare, an Avalonia control, so the host's theme for
    /// that control styles it and a host's style for it reaches it; and it sets no control template and no control
    /// theme of its own (<c>plans/00006</c>, decision 7).
    /// </summary>
    [Theory]
    [MemberData(nameof(Controls))]
    public Task Each_control_in_the_table_takes_the_style_key_of_the_standard_control_it_derives_from_and_sets_no_template_of_its_own(
        string control) =>
        Session.Dispatch(() =>
        {
            CommonControls.Entry entry = CommonControls.Named(control);
            Control built = entry.Build();
            Type standard = entry.Type;
            while (standard.Assembly == entry.Type.Assembly && standard.BaseType is { } baseType)
            {
                standard = baseType;
            }

            Assert.True(standard.Namespace?.StartsWith("Avalonia.", StringComparison.Ordinal) is true,
                $"{control} derives from {standard.FullName}, which is no standard Avalonia control.");
            Assert.True(built.StyleKey == standard,
                $"{control}'s style key is {built.StyleKey.FullName}, not {standard.FullName}, the standard control it "
                + "derives from: its StyleKeyOverride returns that control's type, so that the host's theme for it styles it.");
            Assert.False(built.IsSet(TemplatedControl.TemplateProperty), $"{control} sets a control template of its own.");
            Assert.False(built.IsSet(StyledElement.ThemeProperty), $"{control} sets a control theme of its own.");
        }, CancellationToken.None);

    /// <summary>
    /// Every data template class the Avalonia package declares is in the table of templates, so that the content
    /// it builds is walked (<c>plans/00006</c>, decision 9).
    /// </summary>
    [Fact]
    public void Every_data_template_class_the_package_declares_is_in_the_table()
    {
        string[] declared = typeof(FatalErrorDialog).Assembly.GetTypes()
                                                    .Where(type => typeof(IDataTemplate).IsAssignableFrom(type)
                                                                   && type is { IsAbstract: false, IsInterface: false })
                                                    .Select(type => type.FullName!)
                                                    .Order(StringComparer.Ordinal)
                                                    .ToArray();
        string[] tabled = CommonTemplates.All.Select(entry => entry.Type.FullName!).Order(StringComparer.Ordinal).ToArray();

        Assert.NotEmpty(declared);
        Assert.True(declared.SequenceEqual(tabled),
            "The table of templates in CommonTemplates must hold every data template class the Avalonia package "
            + "declares, each with what builds it and the values it is built for.\n\nDeclared:\n  "
            + string.Join("\n  ", declared) + "\n\nIn the table:\n  " + string.Join("\n  ", tabled));
    }

    /// <summary>
    /// Each template in the table of templates matches each of its sample values and builds for it content whose
    /// root has a name its automation peer reports, not blank and with no symbol: a button or a list item showing
    /// the value is named by that root (<c>plans/00006</c>, decisions 5 and 9).
    /// </summary>
    [Theory]
    [MemberData(nameof(Templates))]
    public Task Each_template_builds_for_each_sample_value_content_whose_root_is_named_with_no_symbol(string template) =>
        Session.Dispatch(() =>
        {
            CommonTemplates.Entry entry = CommonTemplates.Named(template);
            IDataTemplate built = entry.Build();
            List<string> failures = [];

            Assert.NotEmpty(entry.Samples);
            foreach (object sample in entry.Samples)
            {
                Control? root = built.Match(sample) ? built.Build(sample) : null;
                if (root is null)
                {
                    failures.Add($"  • {sample}: the template {(built.Match(sample) ? "builds nothing for it" : "does not match it")}.");
                    continue;
                }

                string name = ControlAutomationPeer.CreatePeerForElement(root).GetName();
                if (string.IsNullOrWhiteSpace(name))
                {
                    failures.Add($"  • {sample}: its root, a {root.GetType().Name}, has no name its automation peer reports.");
                }
                else if (FirstSymbol(name) is { } symbol)
                {
                    failures.Add($"  • {sample}: its root's name \"{name}\" holds the symbol U+{symbol.Value:X4}.");
                }
            }

            Assert.True(failures.Count == 0,
                $"Accessibility coverage regression in {template}: the content it builds for each value needs a root "
                + "named for what it shows, with no symbol, since a button or a list item showing the value is named "
                + "by it.\n\n" + string.Join('\n', failures)
                + "\n\nFix: AutomationProperties.SetName on the content's root, from DialogStrings.");
        }, CancellationToken.None);

    /// <summary>
    /// Each template in the table of templates builds new content each time it is asked, for each of its sample
    /// values, and recycles none, so that content shown follows each change of the value it shows
    /// (<c>plans/00006</c>, decisions 5 and 7).
    /// </summary>
    [Theory]
    [MemberData(nameof(Templates))]
    public Task Each_template_builds_new_content_each_time_it_is_asked_and_recycles_none(string template) =>
        Session.Dispatch(() =>
        {
            CommonTemplates.Entry entry = CommonTemplates.Named(template);
            IDataTemplate built = entry.Build();
            Control? previous = null;

            Assert.NotEmpty(entry.Samples);
            foreach (object sample in entry.Samples)
            {
                Control? first = built.Build(sample);
                Control? second = built.Build(sample);
                Assert.True(first is not null, $"{template} builds nothing for {sample}.");
                Assert.False(ReferenceEquals(first, second), $"{template} gives {sample} the content it built for it before.");
                Assert.False(ReferenceEquals(first, previous), $"{template} gives {sample} the content it built for another value.");
                if (built is IRecyclingDataTemplate recycling && previous is not null)
                {
                    Assert.False(ReferenceEquals(previous, recycling.Build(sample, previous)),
                        $"{template} recycles the content it built for another value when it is handed {sample}.");
                }

                previous = first;
            }
        }, CancellationToken.None);

    [Theory]
    [MemberData(nameof(WindowsAndControls))]
    public Task Every_interactive_control_is_named_by_its_peer(string row) => Session.Dispatch(() =>
    {
        (Window built, _, List<Control> interactive) = Walk(row);
        List<string> failures = [];

        foreach (Control control in interactive)
        {
            string name = ControlAutomationPeer.CreatePeerForElement(control).GetName();

            if (string.IsNullOrWhiteSpace(name))
            {
                failures.Add($"  • {Label(control)}: its automation peer reports no name.");
            }
            else if (control is not SelectableTextBlock && FirstSymbol(name) is { } symbol)
            {
                // A screen reader reads a symbol's own name aloud: "clipboard Copy", "north east arrow".
                failures.Add($"  • {Label(control)}: its name \"{name}\" holds the symbol U+{symbol.Value:X4}.");
            }
        }

        Assert.True(failures.Count == 0,
            $"Accessibility coverage regression in {Owner(row, built)}: every interactive control needs a name its "
            + "automation peer reports, with no symbol in a name the package gives.\n\n" + string.Join('\n', failures)
            + "\n\nFix: a button is named by its label, or by AutomationProperties.SetName where its label is a "
            + "glyph; a text box by AutomationProperties.SetName.");
    }, CancellationToken.None);

    /// <summary>
    /// Every control the walker finds carries a tooltip that is not blank: not unset, and not a string of
    /// white space. Content other than a string counts as a tooltip.
    /// </summary>
    [Theory]
    [MemberData(nameof(WindowsAndControls))]
    public Task Every_interactive_control_has_a_tooltip(string row) => Session.Dispatch(() =>
    {
        (Window built, _, List<Control> interactive) = Walk(row);
        List<string> failures = [];

        foreach (Control control in interactive)
        {
            object? tip = ToolTip.GetTip(control);

            if (tip is null)
            {
                failures.Add($"  • {Label(control)}: ToolTip.Tip is not set.");
            }
            else if (tip is string text && string.IsNullOrWhiteSpace(text))
            {
                failures.Add($"  • {Label(control)}: ToolTip.Tip is blank.");
            }
        }

        Assert.True(failures.Count == 0,
            $"Tooltip coverage regression in {Owner(row, built)}: every interactive control needs a tooltip that says "
            + "what it does to the person pointing at it.\n\n" + string.Join('\n', failures)
            + "\n\nFix: call ToolTip.SetTip(control, \"...\") where the control is built; where it has help "
            + "text, the tooltip says the same.");
    }, CancellationToken.None);

    /// <summary>
    /// Every control the walker finds carries an automation id, no two alike in the window, and the ids are the
    /// ones its row names: in a window, <c>Dialog</c> and each control's role, a role the window repeats numbered
    /// from its second; for a control of the table of controls, its own constant.
    /// </summary>
    [Theory]
    [MemberData(nameof(WindowsAndControls))]
    public Task Every_interactive_control_has_an_automation_id_unique_in_its_window(string row) => Session.Dispatch(() =>
    {
        (Window built, string[] ids, List<Control> interactive) = Walk(row);
        List<string> failures = [];
        Dictionary<string, Control> seen = new(StringComparer.Ordinal);

        foreach (Control control in interactive)
        {
            string? id = AutomationProperties.GetAutomationId(control);

            if (string.IsNullOrWhiteSpace(id))
            {
                failures.Add($"  • {Label(control)}: AutomationProperties.AutomationId is not set.");
            }
            else if (!seen.TryAdd(id, control))
            {
                failures.Add($"  • {Label(control)}: its id \"{id}\" is also {Label(seen[id])}'s.");
            }
        }

        Assert.True(failures.Count == 0,
            $"Automation id regression in {Owner(row, built)}: every interactive control needs an id no other control "
            + "in its window has, so a harness finds it whatever its label.\n\n" + string.Join('\n', failures)
            + "\n\nFix: call AutomationProperties.SetAutomationId(control, DialogAutomationIds.<Role>) where the "
            + "control is built, numbering a role the window repeats; a control of its own sets its constant.");

        Assert.Equal(ids.Order(StringComparer.Ordinal), seen.Keys.Order(StringComparer.Ordinal));
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>
    /// Builds the window the row named <paramref name="row"/> walks, walks it, and asserts the walker found as
    /// many interactive controls as the row has ids.
    /// </summary>
    private static (Window Built, string[] Ids, List<Control> Interactive) Walk(string row)
    {
        (Window built, string[] ids) = CommonControls.Walked(row);
        List<Control> interactive = CollectInteractiveControls(built);

        Assert.True(interactive.Count == ids.Length,
            $"{Owner(row, built)}: the walker found {interactive.Count} interactive controls but its row names "
            + $"{ids.Length} ids for it. If you added or removed a control, update its ids in DialogWindows or "
            + "CommonControls. If the count dropped without a removal, the walker no longer reaches a control (a "
            + "flyout or template root, for example) and needs a new root.");

        return (built, ids, interactive);
    }

    /// <summary>
    /// Every interactive control reachable from <paramref name="window"/> through the logical
    /// tree, descending into each control's <see cref="Control.ContextMenu"/> as an extra root.
    /// </summary>
    private static List<Control> CollectInteractiveControls(Window window)
    {
        List<Control> result = [];
        HashSet<Control> seen = [];
        Queue<ILogical> roots = new();
        roots.Enqueue(window);

        while (roots.Count > 0)
        {
            ILogical root = roots.Dequeue();
            foreach (ILogical logical in Enumerable.Repeat(root, 1).Concat(root.GetLogicalDescendants()))
            {
                if (logical is not Control control || !seen.Add(control))
                {
                    continue;
                }

                if (IsInteractive(control))
                {
                    result.Add(control);
                }

                if (control.ContextMenu is { } menu)
                {
                    roots.Enqueue(menu);

                    // Items added directly are logical children of the menu; enqueue them too so the
                    // walk does not depend on that detail of ItemsControl.
                    foreach (ILogical menuItem in menu.Items.OfType<ILogical>())
                    {
                        roots.Enqueue(menuItem);
                    }
                }
            }
        }

        return result;
    }

    internal static bool IsInteractive(Control control)
    {
        // Button covers ToggleButton, CheckBox, RadioButton, ToggleSwitch and RepeatButton.
        // DataGrid is absent because this library does not reference Avalonia.Controls.DataGrid.
        return control is Button
                   or TextBox
                   or ComboBox
                   or ListBox
                   or MenuItem
                   or Slider
                   or NumericUpDown
                   or AutoCompleteBox
                   or DatePicker
                   or TimePicker
                   or CalendarDatePicker
                   or SelectableTextBlock
                   or ScrollBar
                   or Thumb
               || (control is TextBlock text && IsHandCursor(text.Cursor) && !IsInsideButton(text));
    }

    /// <summary>
    /// A TextBlock inside a Button takes its name from the Button and is never separately
    /// focusable, so naming it as well would only make a screen reader say it twice.
    /// </summary>
    /// <remarks>
    /// ⚠ Cursor is an INHERITED property, so a hand-cursor Button's content TextBlock would trip
    /// the hand-cursor rule below on a control that is not a link at all.
    /// </remarks>
    private static bool IsInsideButton(Control control)
    {
        for (ILogical? parent = control.GetLogicalParent(); parent is not null; parent = parent.GetLogicalParent())
        {
            if (parent is Button)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// A hand cursor on a TextBlock marks a link-styled TextBlock acting as a button, which a
    /// keyboard cannot reach. <see cref="Cursor"/> exposes no type accessor; its
    /// <see cref="Cursor.ToString"/> is the <see cref="StandardCursorType"/> name.
    /// </summary>
    private static bool IsHandCursor(Cursor? cursor)
    {
        return cursor is not null
               && string.Equals(cursor.ToString(), nameof(StandardCursorType.Hand), StringComparison.Ordinal);
    }

    /// <summary>
    /// The first character of <paramref name="name"/> a screen reader would read by its own name: one of
    /// category <see cref="UnicodeCategory.OtherSymbol"/>, ⚠, ⛔, 📋 and ↗ among them, or a mathematical one no
    /// keyboard types, → and × among them (<c>plans/00012</c>, decision 8).
    /// </summary>
    internal static Rune? FirstSymbol(string name)
    {
        foreach (Rune rune in name.EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) == UnicodeCategory.OtherSymbol
                || (Rune.GetUnicodeCategory(rune) == UnicodeCategory.MathSymbol && !rune.IsAscii))
            {
                return rune;
            }
        }

        return null;
    }

    /// <summary>The row named <paramref name="row"/> as a failure names it: a window by its class and title, a control alone in a window by its class.</summary>
    private static string Owner(string row, Window window)
    {
        return window.GetType().Name == row ? $"{row} \"{window.Title}\"" : $"{row}, alone in a window";
    }

    private static string Label(Control control)
    {
        string? text = control switch
        {
            TextBlock tb => tb.Inlines?.Text ?? tb.Text,
            ContentControl cc => cc.Content?.ToString(),
            MenuItem mi => mi.Header?.ToString(),
            TextBox tbx => tbx.Text,
            _ => control.Name,
        };

        text = (text ?? string.Empty).ReplaceLineEndings(" ");
        text = text.Length > 40 ? text[..40] + "…" : text;
        return $"{control.GetType().Name} \"{text}\"";
    }
}
