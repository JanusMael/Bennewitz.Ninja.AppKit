using System.Globalization;
using System.Reflection;
using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Converters;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Templates;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Templates;

/// <summary>
/// The four data templates (<c>plans/00010</c>, decision 6): what each shows for each of its values, as a content
/// control's content, a button's and a list box's item, with nothing for a host to declare; the classes its parts
/// carry; the names and the views a screen reader finds them by; the sizes of its glyphs and its texts; and the
/// host's words.
/// </summary>
/// <remarks>
/// <para>
/// Each value is shown under Semi and under Fluent: a theme's control templates decide where a control presents its
/// content. What is shown is read whole, as <see cref="ShownContent.Describe(Control?)"/> gives it, so a part added,
/// dropped or given another class fails as surely as a wrong glyph. <c>StateTemplateColourTests</c> holds the colours,
/// <c>AppSeverityTemplateHelpTextTests</c> a severity's help text, and <c>TemplatePlacementTests</c> where the templates
/// are found.
/// </para>
/// <para>
/// The resolver of the words is static, so each test starts from the defaults and <see cref="Dispose"/> puts them back;
/// the assembly runs one test at a time (<c>Parallelization.cs</c>).
/// </para>
/// </remarks>
public sealed class StateTemplateTests : IDisposable
{
    private const string Why = "Runs shell commands unattended.";

    /// <summary>A value, the name of what is shown for it, what is shown, and what a screen reader reads of it.</summary>
    private sealed record Row(object Value, string Name, string Shown, string Read);

    /// <summary>A template, and a row for every value it shows, or for one of each kind where there is no end to them.</summary>
    private sealed record Entry(IDataTemplate Template, Row[] Rows);

    /// <summary>
    /// The templates. An enum's value that it does not declare is there too, since each template matches every value of
    /// its type: a severity drawn as Neutral is and named by its number, and a status shown as unset.
    /// </summary>
    private static readonly Entry[] Entries =
    [
        new(new AppSeverityTemplate(),
        [
            new(AppSeverity.Neutral, "Neutral", "Border named 'Neutral' [ '○' .SeverityGlyph.SeverityNeutral ]", "Text 'Neutral'"),
            new(AppSeverity.Info, "Info", "Border named 'Info' [ '●' .SeverityGlyph.SeverityInfo ]", "Text 'Info'"),
            new(AppSeverity.Caution, "Caution", "Border named 'Caution' [ '⚠' .SeverityGlyph.SeverityCaution ]", "Text 'Caution'"),
            new(AppSeverity.Critical, "Critical", "Border named 'Critical' [ '⊗' .SeverityGlyph.SeverityCritical ]", "Text 'Critical'"),
            new((AppSeverity)7, "7", "Border named '7' [ '○' .SeverityGlyph.SeverityNeutral ]", "Text '7'"),
        ]),
        new(new DangerAssessmentTemplate(),
        [
            Banner(AppSeverity.Neutral, "Neutral", "○", EditorClasses.SeverityNeutral),
            Banner(AppSeverity.Info, "Info", "●", EditorClasses.SeverityInfo),
            Banner(AppSeverity.Caution, "Caution", "⚠", EditorClasses.SeverityCaution),
            Banner(AppSeverity.Critical, "Critical", "⊗", EditorClasses.SeverityCritical),
            Banner((AppSeverity)7, "7", "○", EditorClasses.SeverityNeutral),
            new(new DangerAssessment(AppSeverity.Caution, IsDangerNow: true, Explanation: null), "Caution",
                "Panel named 'Caution' [ Border .DangerBanner.SeverityCaution, Border .DangerBanner.SeverityCaution, "
                + "StackPanel [ '⚠' .SeverityGlyph.SeverityCaution ] ]",
                "Text 'Caution'"),
        ]),
        new(new BooleanStatusTemplate(),
        [
            new(BooleanStatus.Unset, "Unset", "Panel named 'Unset' [ 'Unset' .BooleanStatus.StatusUnset ]", "Text 'Unset'"),
            new(BooleanStatus.Enabled, "Enabled", "Panel named 'Enabled' [ 'Enabled' .BooleanStatus.StatusEnabled ]", "Text 'Enabled'"),
            new(BooleanStatus.Disabled, "Disabled", "Panel named 'Disabled' [ 'Disabled' .BooleanStatus.StatusDisabled ]", "Text 'Disabled'"),
            new((BooleanStatus)7, "Unset", "Panel named 'Unset' [ 'Unset' .BooleanStatus.StatusUnset ]", "Text 'Unset'"),
        ]),
        new(new EditorScopeTemplate(),
        [
            new(FakeEditorScope.User, "USER", "Border named 'USER' .ScopeBadge.Scope-user [ 'USER' .ScopeBadgeLabel ]", "Text 'USER'"),
            new(FakeEditorScope.Managed, "MANAGED", "Border named 'MANAGED' .ScopeBadge.Scope-managed [ 'MANAGED' .ScopeBadgeLabel ]",
                "Text 'MANAGED'"),
            new(new FakeEditorScope(4, "team-2", "Team 2"), "Team 2",
                "Border named 'Team 2' .ScopeBadge.Scope-team-2 [ 'Team 2' .ScopeBadgeLabel ]", "Text 'Team 2'"),
        ]),
    ];

    private static readonly Row[] Rows = [.. Entries.SelectMany(entry => entry.Rows)];

    public StateTemplateTests()
    {
        WrapperStrings.ResetForTesting();
    }

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    public void Dispose()
    {
        WrapperStrings.ResetForTesting();
    }

    // -----------------------------------------------------------------------
    // What each value shows
    // -----------------------------------------------------------------------

    /// <summary>
    /// With no template of a host's declared, each value shows the same wherever it is presented, its parts carrying
    /// their classes and its root its name.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task With_nothing_declared_each_value_is_shown_as_a_content_control_s_content_a_button_s_and_a_list_box_s_item(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            List<string> wrong = [];

            foreach (Row row in Rows)
            {
                ContentControl content = new() { Content = row.Value };
                Button button = new() { Content = row.Value };
                ListBox list = new() { ItemsSource = new[] { row.Value } };
                ShownContent.WhileShown([content, button, list], _ =>
                {
                    Compare("a content control", content);
                    Compare("a button", button);
                    Compare("a list box's item", ItemOf(list));
                });

                void Compare(string where, ContentControl control)
                {
                    string shown = ShownContent.Describe(control.Presenter?.Child);
                    if (shown != row.Shown)
                    {
                        wrong.Add($"{row.Value} in {where} shows {shown},\n    not {row.Shown}");
                    }
                }
            }

            Assert.True(wrong.Count == 0, $"Under {theme}:\n  " + string.Join("\n  ", wrong));
        }, CancellationToken.None);

    /// <summary>
    /// A control that shows a value shows each other it is given after it, whatever its type, in content built for it:
    /// none is recycled, so nothing is left of the value before.
    /// </summary>
    [Fact]
    public Task A_control_taken_through_every_value_shows_each_in_new_content() => Session.Dispatch(() =>
    {
        ContentControl content = new();
        ShownContent.WhileShown([content], _ =>
        {
            HashSet<Control> before = new(ReferenceEqualityComparer.Instance);
            foreach (Row row in Rows.Concat(Rows.AsEnumerable().Reverse().Skip(1)))
            {
                content.Content = row.Value;
                Dispatcher.UIThread.RunJobs();

                Control? shown = content.Presenter?.Child;
                Assert.Equal(row.Shown, ShownContent.Describe(shown));
                Assert.True(before.Add(shown!), $"{row.Value} is shown in content the control showed before.");
            }
        });
    }, CancellationToken.None);

    [Fact]
    public Task Each_template_builds_new_content_each_time_it_is_asked_and_recycles_none() => Session.Dispatch(() =>
    {
        foreach (Entry entry in Entries)
        {
            Assert.False(entry.Template is IRecyclingDataTemplate, $"{entry.Template.GetType().Name} recycles what it built.");
            foreach (Row row in entry.Rows)
            {
                Control? first = entry.Template.Build(row.Value);
                Assert.NotNull(first);
                Assert.NotSame(first, entry.Template.Build(row.Value));
            }
        }
    }, CancellationToken.None);

    /// <summary>
    /// Each template matches every value of its own type, one its enum does not declare included, and no other, for
    /// which it builds nothing: a boolean least of all, which a host may present as content of its own.
    /// </summary>
    [Fact]
    public Task Each_template_matches_every_value_of_its_type_and_builds_nothing_for_any_other() => Session.Dispatch(() =>
    {
        object?[] others = [null, true, false, 2, "Critical", "user"];

        foreach (Entry entry in Entries)
        {
            string template = entry.Template.GetType().Name;
            Assert.All(entry.Rows, row => Assert.True(entry.Template.Match(row.Value), $"{template} does not match {row.Value}."));
            Assert.All(
                others.Concat(Rows.Except(entry.Rows).Select(row => row.Value)),
                other =>
                {
                    Assert.False(entry.Template.Match(other), $"{template} matches {other ?? "null"}.");
                    Assert.Null(entry.Template.Build(other));
                });
        }
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Names and views
    // -----------------------------------------------------------------------

    /// <summary>
    /// A button and a list item take the name of the root their value is shown by, which holds no symbol, in the
    /// package's words and then in a host's.
    /// </summary>
    /// <remarks>
    /// ⚠ The package's own words cannot show where the name comes from: a button whose content has no name is named by
    /// the value's own text, and the severity <c>Critical</c> reads there as its word does. A host's words tell the two
    /// apart.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_button_and_a_list_item_are_named_by_what_they_show_with_no_symbol(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        List<string> wrong = [];

        NameEach("in the package's words", (row, _) => row.Name);
        WrapperStrings.Resolver = Marked;
        NameEach("in a host's", (_, root) => AutomationProperties.GetName(root));

        Assert.True(wrong.Count == 0, $"Under {theme}:\n  " + string.Join("\n  ", wrong));

        void NameEach(string words, Func<Row, Control, string?> expected)
        {
            foreach (Row row in Rows)
            {
                Button button = new() { Content = row.Value };
                ListBox list = new() { ItemsSource = new[] { row.Value } };
                ShownContent.WhileShown([button, list], _ =>
                {
                    Compare("button", button);
                    Compare("list item", ItemOf(list));
                });

                void Compare(string what, ContentControl control)
                {
                    string? wanted = expected(row, control.Presenter!.Child!);
                    string? name = ShownContent.PeerName(control);
                    if (name is null || name != wanted || HoldsASymbol(name))
                    {
                        wrong.Add($"A {what} that shows {row.Value} is named '{name}' {words}, not '{wanted}'");
                    }
                }
            }
        }
    }, CancellationToken.None);

    /// <summary>
    /// A severity, and a danger with no explanation, whose glyph is all they show, are read by the severity's word,
    /// from the root in the content view; every other value by the text it shows, its root in neither view. No glyph is
    /// in either, and nothing is in the control view alone.
    /// </summary>
    /// <remarks>
    /// The glyph is read as its symbol's name where it is left in a view, "circled times", and the root's name read
    /// nowhere where the root is left out of the content view: neither shows in what a sighted test reads.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_value_is_read_once_by_its_word_or_its_text_and_no_glyph_is_in_a_view(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        List<string> wrong = [];

        foreach (Row row in Rows)
        {
            ContentControl content = new() { Content = row.Value };
            ShownContent.WhileShown([content], _ =>
            {
                Compare("content", ShownContent.Read(content));
                Compare("control", ShownContent.InTheControlView(content));
            });

            void Compare(string view, string[] read)
            {
                if (!read.SequenceEqual([row.Read]))
                {
                    wrong.Add($"The {view} view holds {(read.Length == 0 ? "nothing" : string.Join(", ", read))} for {row.Value}, not {row.Read}");
                }
            }
        }

        Assert.True(wrong.Count == 0, $"Under {theme}:\n  " + string.Join("\n  ", wrong));
    }, CancellationToken.None);

    /// <summary>
    /// <see cref="AppSeverityTemplate.Names"/> gives each severity's word, by which a host names a control that shows a
    /// severity and takes no name from it, a menu item's header among them.
    /// </summary>
    [Fact]
    public Task Names_gives_each_severity_s_word_and_a_menu_item_bound_through_it_is_named_by_it() => Session.Dispatch(() =>
    {
        foreach (Row row in Entries.Single(entry => entry.Template is AppSeverityTemplate).Rows)
        {
            Assert.Equal(row.Name, AppSeverityTemplate.Names.Convert(row.Value, typeof(string), null, CultureInfo.InvariantCulture));

            MenuItem item = new() { Header = row.Value };
            item.Bind(AutomationProperties.NameProperty, new Binding { Source = row.Value, Converter = AppSeverityTemplate.Names });
            ShownContent.WhileShown([new Menu { Items = { item } }], _ => Assert.Equal(row.Name, ShownContent.PeerName(item)));
        }
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Sizes and fonts
    // -----------------------------------------------------------------------

    /// <summary>
    /// A severity's glyph is drawn at its severity's scale times the font size its content inherits, whichever element
    /// sets that, and follows a change of it; so a host sets the base where it presents a severity.
    /// </summary>
    /// <remarks>
    /// At one size for every severity Critical's glyph is drawn smaller than Caution's, the defect the scales exist for
    /// (<c>AppSeverityToFontSizeConverterTests</c>); until the template showed it, a guard over the markup held each
    /// glyph to the converter.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_severity_s_glyph_is_its_scale_times_the_font_size_it_inherits_and_follows_a_change_of_it(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            foreach (AppSeverity severity in Enum.GetValues<AppSeverity>())
            {
                ContentControl content = new() { Content = severity, FontSize = 14 };
                ShownContent.WhileShown([content], window =>
                {
                    TextBlock glyph = GlyphIn(content);
                    Assert.Equal(14 * AppSeverityToFontSizeConverter.ScaleFor(severity), glyph.FontSize, 1e-9);
                    Assert.Same(AppSeverityToGlyphConverter.GlyphFontFamily, glyph.FontFamily);

                    content.FontSize = 11;
                    Assert.Equal(11 * AppSeverityToFontSizeConverter.ScaleFor(severity), glyph.FontSize, 1e-9);

                    content.ClearValue(TextElement.FontSizeProperty);
                    window.FontSize = 30;
                    Assert.Equal(30 * AppSeverityToFontSizeConverter.ScaleFor(severity), glyph.FontSize, 1e-9);
                });
            }
        }, CancellationToken.None);

    /// <summary>
    /// The banner's glyph is drawn at its severity's scale times 14, and its explanation at 11, whatever font size the
    /// banner is shown in.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_banner_s_glyph_is_its_scale_times_14_and_its_explanation_is_11_whatever_it_inherits(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            foreach (AppSeverity severity in Enum.GetValues<AppSeverity>())
            {
                ContentControl content = new() { Content = new DangerAssessment(severity, IsDangerNow: true, Why), FontSize = 30 };
                ShownContent.WhileShown([content], _ =>
                {
                    TextBlock glyph = GlyphIn(content);
                    Assert.Equal(14 * AppSeverityToFontSizeConverter.ScaleFor(severity), glyph.FontSize, 1e-9);
                    Assert.Same(AppSeverityToGlyphConverter.GlyphFontFamily, glyph.FontFamily);
                    Assert.Equal(11, Assert.Single(content.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == Why).FontSize);
                });
            }
        }, CancellationToken.None);

    /// <summary>A long explanation wraps at 720, where a short one takes one line, so a banner never outgrows its row.</summary>
    [Fact]
    public Task A_long_explanation_wraps_at_720() => Session.Dispatch(() =>
    {
        ContentControl brief = new() { Content = new DangerAssessment(AppSeverity.Caution, IsDangerNow: true, Why) };
        ContentControl wordy = new()
        {
            Content = new DangerAssessment(AppSeverity.Caution, IsDangerNow: true, string.Join(' ', Enumerable.Repeat(Why, 20))),
        };

        ShownContent.WhileShown([brief, wordy], _ =>
        {
            Rect oneLine = ExplanationIn(brief).Bounds;
            Rect wrapped = ExplanationIn(wordy).Bounds;
            Assert.True(oneLine.Width is > 0 and < 720, $"A short explanation is {oneLine.Width} wide.");
            Assert.True(wrapped.Width <= 720, $"A long explanation is {wrapped.Width} wide, past 720.");
            Assert.True(
                wrapped.Height >= 2 * oneLine.Height,
                $"A long explanation is {wrapped.Height} high and a short one {oneLine.Height}: it does not wrap.");
        });

        static TextBlock ExplanationIn(Control shown) => Assert.Single(
            shown.GetVisualDescendants().OfType<TextBlock>(), text => !text.Classes.Contains(EditorClasses.SeverityGlyph));
    }, CancellationToken.None);

    /// <summary>
    /// The label of a scope's badge is drawn at 10 and bold whatever the badge is shown in, and a status's word at the
    /// size and the weight it inherits, which whatever shows it sets.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_scope_s_label_is_10_and_bold_whatever_it_inherits_and_a_status_s_word_is_as_it_inherits(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            ContentControl scope = new() { Content = FakeEditorScope.User, FontSize = 30, FontWeight = FontWeight.Light };
            ContentControl status = new() { Content = BooleanStatus.Enabled, FontSize = 30, FontWeight = FontWeight.Light };

            ShownContent.WhileShown([scope, status], _ =>
            {
                TextBlock label = Assert.Single(scope.GetVisualDescendants().OfType<TextBlock>());
                Assert.Equal((10, FontWeight.Bold), (label.FontSize, label.FontWeight));

                TextBlock word = Assert.Single(status.GetVisualDescendants().OfType<TextBlock>());
                Assert.Equal((30, FontWeight.Light), (word.FontSize, word.FontWeight));
            });
        }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // The words
    // -----------------------------------------------------------------------

    /// <summary>Under a resolver that marks every key, every word shown, named or read is the host's.</summary>
    [Fact]
    public Task Under_a_resolver_that_marks_every_key_every_word_shown_or_read_is_the_host_s() => Session.Dispatch(() =>
    {
        WrapperStrings.Resolver = Marked;
        (object Value, string Shown, string Read)[] marked =
        [
            (AppSeverity.Neutral, "Border named '‹NameSeverityNeutral›' [ '○' .SeverityGlyph.SeverityNeutral ]", "Text '‹NameSeverityNeutral›'"),
            (AppSeverity.Info, "Border named '‹NameSeverityInfo›' [ '●' .SeverityGlyph.SeverityInfo ]", "Text '‹NameSeverityInfo›'"),
            (AppSeverity.Caution, "Border named '‹NameSeverityCaution›' [ '⚠' .SeverityGlyph.SeverityCaution ]", "Text '‹NameSeverityCaution›'"),
            (AppSeverity.Critical, "Border named '‹NameSeverityCritical›' [ '⊗' .SeverityGlyph.SeverityCritical ]", "Text '‹NameSeverityCritical›'"),
            (new DangerAssessment(AppSeverity.Critical, IsDangerNow: true, Why),
                "Panel named '‹NameSeverityCritical›' [ Border .DangerBanner.SeverityCritical, Border .DangerBanner.SeverityCritical, "
                + $"StackPanel [ '⊗' .SeverityGlyph.SeverityCritical, '{Why}' ] ]",
                $"Text '{Why}' (‹NameDanger› ‹NameSeverityCritical› {Why})"),
            (BooleanStatus.Unset, "Panel named '‹LabelStatusUnset›' [ '‹LabelStatusUnset›' .BooleanStatus.StatusUnset ]", "Text '‹LabelStatusUnset›'"),
            (BooleanStatus.Enabled, "Panel named '‹LabelStatusEnabled›' [ '‹LabelStatusEnabled›' .BooleanStatus.StatusEnabled ]",
                "Text '‹LabelStatusEnabled›'"),
            (BooleanStatus.Disabled, "Panel named '‹LabelStatusDisabled›' [ '‹LabelStatusDisabled›' .BooleanStatus.StatusDisabled ]",
                "Text '‹LabelStatusDisabled›'"),
        ];

        ContentControl content = new();
        ShownContent.WhileShown([content], _ =>
        {
            foreach ((object value, string shown, string read) in marked)
            {
                content.Content = value;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(shown, ShownContent.Describe(content.Presenter?.Child));
                Assert.Equal([read], ShownContent.Read(content));
            }
        });

        Assert.Equal("‹NameSeverityInfo›", AppSeverityTemplate.Names.Convert(AppSeverity.Info, typeof(string), null, CultureInfo.InvariantCulture));
    }, CancellationToken.None);

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>A host's text for <paramref name="key"/> that shows which word it is, and takes a danger's two values.</summary>
    private static string Marked(string key) => key == nameof(WrapperStrings.NameDanger) ? $"‹{key}› {{0}} {{1}}" : $"‹{key}›";

    /// <summary>The row of a danger of <paramref name="severity"/> with an explanation.</summary>
    private static Row Banner(AppSeverity severity, string word, string glyph, string ofSeverity) =>
        new(new DangerAssessment(severity, IsDangerNow: true, Why),
            word,
            $"Panel named '{word}' [ Border .DangerBanner.{ofSeverity}, Border .DangerBanner.{ofSeverity}, "
            + $"StackPanel [ '{glyph}' .SeverityGlyph.{ofSeverity}, '{Why}' ] ]",
            $"Text '{Why}' ({word}: {Why})");

    private static ListBoxItem ItemOf(ListBox list) => Assert.IsType<ListBoxItem>(list.ContainerFromIndex(0));

    private static TextBlock GlyphIn(Control shown) =>
        Assert.Single(shown.GetVisualDescendants().OfType<TextBlock>(), text => text.Classes.Contains(EditorClasses.SeverityGlyph));

    /// <summary>Whether a name holds a character of category <see cref="UnicodeCategory.OtherSymbol"/>, or an arrow.</summary>
    private static bool HoldsASymbol(string name) =>
        name.EnumerateRunes().Any(rune => Rune.GetUnicodeCategory(rune) == UnicodeCategory.OtherSymbol || rune.Value is >= 0x2190 and <= 0x21FF);
}
