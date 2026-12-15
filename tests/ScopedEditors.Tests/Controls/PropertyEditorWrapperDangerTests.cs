using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Converters;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// What a screen reader reads of a rendered row's danger (<c>plans/00010</c>, decisions 6 and 9): its severity by the
/// severity's word, with <c>DangerAccessibleText</c> as its help text, and, while the value is the unsafe one, its banner
/// by its explanation with the same; the tooltip of the glyph, which says it to whoever points at it; and the size of
/// the two glyphs, and where the row puts them.
/// </summary>
/// <remarks>
/// <para>
/// ⚠ A coloured glyph says nothing to a screen reader, and nothing looks wrong on screen while it says nothing: the row
/// once carried the glyph with neither a name nor a help text. A sweep of the markup
/// (<c>DangerSurfaceMarkupTests</c>) holds that every danger surface binds the text; this reads what a client of the
/// automation tree hears, which the markup alone cannot show.
/// </para>
/// <para>
/// Only what the row says of its danger is read here: each element of either view whose name or help text holds the
/// severity's word, the explanation or the glyph.
/// </para>
/// </remarks>
public sealed class PropertyEditorWrapperDangerTests
{
    private const string Why = "Approves every tool.";
    private const string Other = "Reads every file.";

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    /// <summary>
    /// A danger the row's classifier finds, what a screen reader hears of it, and the text that is the tooltip of its
    /// glyph, or null where the row shows no severity.
    /// </summary>
    private sealed record Found(string What, DangerAssessment Danger, string[] Heard, string? Tip);

    private static readonly Found[] Dangers =
    [
        new("nothing to say", DangerAssessment.Unremarkable, [], null),
        new("a danger its value is clear of", new(AppSeverity.Critical, IsDangerNow: false, Why),
            [$"Text 'Critical' (Critical: {Why})"], $"Critical: {Why}"),
        new("a danger its value is in", new(AppSeverity.Critical, IsDangerNow: true, Why),
            [$"Text 'Critical' (Critical: {Why})", $"Text '{Why}' (Critical: {Why})"], $"Critical: {Why}"),
        new("another", new(AppSeverity.Caution, IsDangerNow: true, Other),
            [$"Text 'Caution' (Caution: {Other})", $"Text '{Other}' (Caution: {Other})"], $"Caution: {Other}"),
        new("a danger its value is in, unexplained", new(AppSeverity.Critical, IsDangerNow: true, Explanation: null),
            ["Text 'Critical'"], null),
        new("nothing to say again", DangerAssessment.Unremarkable, [], null),
    ];

    /// <summary>
    /// For each danger in turn, on one row whose value changes: each element that says anything of it, in the content view
    /// and in the control view, and the tooltip of the control that shows its severity.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_row_s_danger_is_read_by_its_severity_s_word_and_its_explanation_each_with_the_danger_s_text_as_its_help_text(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            (PropertyEditorWrapper row, Action<DangerAssessment> find) = ClassifiedRow();

            ShownContent.WhileShown([row], _ =>
            {
                foreach (Found found in Dangers)
                {
                    find(found.Danger);

                    Assert.Equal(found.Heard, AboutTheDanger(ShownContent.Read(row)));
                    Assert.Equal(found.Heard, AboutTheDanger(ShownContent.InTheControlView(row)));

                    ContentControl severity = Assert.Single(row.GetVisualDescendants().OfType<ContentControl>(), control => control.Content is AppSeverity);
                    Assert.True(
                        severity.IsVisible == found.Tip is not null,
                        $"With {found.What}, the row {(severity.IsVisible ? "shows" : "does not show")} a severity.");
                    if (found.Tip is not null)
                    {
                        Assert.Equal(found.Tip, ToolTip.GetTip(severity));
                        Assert.Equal(found.Tip, AutomationProperties.GetHelpText(severity));
                    }
                }
            });
        }, CancellationToken.None);

    /// <summary>
    /// The row's glyph and its banner's are drawn at their severity's scale times 14, whatever font size the row is shown
    /// in.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_row_s_glyph_and_its_banner_s_are_their_severity_s_scale_times_14_whatever_font_size_the_row_inherits(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            (PropertyEditorWrapper row, Action<DangerAssessment> find) = ClassifiedRow();
            row.FontSize = 30;

            ShownContent.WhileShown([row], _ =>
            {
                foreach (AppSeverity severity in Enum.GetValues<AppSeverity>())
                {
                    find(new DangerAssessment(severity, IsDangerNow: true, Why));

                    double size = 14 * AppSeverityToFontSizeConverter.ScaleFor(severity);
                    TextBlock[] glyphs = [.. row.GetVisualDescendants().OfType<TextBlock>().Where(text => text.Classes.Contains(EditorClasses.SeverityGlyph))];
                    Assert.Equal(2, glyphs.Length);
                    Assert.All(glyphs, glyph => Assert.Equal(size, glyph.FontSize, 1e-9));
                }
            });
        }, CancellationToken.None);

    /// <summary>
    /// A row's severity is centred in its line, and its banner stands at the left, 2 clear of what is above and below it,
    /// no wider than its explanation needs, so it reads as one setting's problem and not as a page's alert; and in a row
    /// narrower than that, the whole explanation is within the row.
    /// </summary>
    [Fact]
    public Task A_row_s_severity_is_centred_and_its_banner_is_no_wider_than_it_needs_nor_than_the_row() => Session.Dispatch(() =>
    {
        (PropertyEditorWrapper row, Action<DangerAssessment> find) = ClassifiedRow();
        ShownContent.WhileShown([row], _ =>
        {
            find(new DangerAssessment(AppSeverity.Critical, IsDangerNow: true, string.Join(' ', Enumerable.Repeat(Why, 4))));
            row.UpdateLayout();
            ContentControl severity = Assert.Single(row.GetVisualDescendants().OfType<ContentControl>(), control => control.Content is AppSeverity);
            ContentControl banner = Assert.Single(row.GetVisualDescendants().OfType<ContentControl>(), control => control.Content is DangerAssessment);
            StackPanel lines = Assert.IsType<StackPanel>(banner.Parent);

            Assert.Equal(VerticalAlignment.Center, severity.VerticalAlignment);
            Assert.Equal(new Thickness(0, 2), banner.Margin);
            Assert.Equal(0, banner.Bounds.X);
            Assert.True(
                banner.Bounds.Width == banner.DesiredSize.Width && banner.Bounds.Width < lines.Bounds.Width,
                $"The banner is {banner.Bounds.Width} wide, where it needs {banner.DesiredSize.Width} of the row's {lines.Bounds.Width}.");

            row.MaxWidth = Math.Floor(banner.Bounds.Width * 2 / 3);
            row.UpdateLayout();
            TextBlock explanation = Assert.Single(
                banner.GetVisualDescendants().OfType<TextBlock>(), text => !text.Classes.Contains(EditorClasses.SeverityGlyph));
            double right = explanation.TranslatePoint(new Point(explanation.Bounds.Width, 0), lines)!.Value.X;
            Assert.True(right < lines.Bounds.Width, $"The explanation reaches {right} in a row that holds {lines.Bounds.Width}.");
        });
    }, CancellationToken.None);

    /// <summary>
    /// A row of a setting a product's classifier has something to say of, and what has it find a danger, as a change of
    /// the value has it find another.
    /// </summary>
    private static (PropertyEditorWrapper Row, Action<DangerAssessment> Find) ClassifiedRow()
    {
        FakeDangerClassifier classifier = new(DangerAssessment.Unremarkable);
        BooleanPropertyEditorViewModel vm = new(new FakeEditorSchema("settings.approve", EditorValueType.Boolean), FakeEditorScope.User);
        vm.AttachDangerClassifier(classifier);

        return (new PropertyEditorWrapper { DataContext = vm }, danger =>
        {
            classifier.Assessment = danger;
            vm.Value = vm.Value is not true;
            Dispatcher.UIThread.RunJobs();
        });
    }

    /// <summary>Those of <paramref name="read"/> that hold a severity's word, an explanation or a glyph.</summary>
    private static IEnumerable<string> AboutTheDanger(string[] read) =>
        read.Where(line => new[] { "Critical", "Caution", "Neutral", Why, Other, "⊗", "⚠", "○" }
                .Any(said => line.Contains(said, StringComparison.Ordinal)));
}
