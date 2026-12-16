using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// The badges that mark a row read only, undocumented and new are read by their words, the host's where it gives any, and
/// their glyphs, 🔒, 🕵 and ✨, by nothing (<c>plans/00010</c>, decision 9).
/// </summary>
/// <remarks>
/// ⚠ Each test compares the whole of what a screen reader finds in the row, in the content view and in the control view,
/// since a name on an element in neither is heard by nobody, and a text block is read by its text whatever name it has.
/// </remarks>
public sealed class PropertyEditorWrapperBadgeTests : IDisposable
{
    public PropertyEditorWrapperBadgeTests()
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

    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_badge_is_read_by_its_word_and_its_glyph_by_nothing(HostTheme theme) => Session.Dispatch(() =>
    {
        Palette.Use(Application.Current!, theme);
        PropertyEditorWrapper row = new() { DataContext = Marked() };

        ShownContent.WhileShown([row], _ =>
        {
            string[] heading =
            [
                "Text 'name'",
                "Text 'Read only' (Read only)",
                "Text 'Undocumented' (Undocumented setting — not in the official documentation)",
                "Text 'NEW'",
            ];
            Assert.Equal(heading, HeadingIn(ShownContent.Read(row)));
            Assert.Equal(heading, HeadingIn(ShownContent.InTheControlView(row)));
            Assert.Equal(["🔒", "🕵", "✨ "], GlyphsShownIn(row));
        });
    }, CancellationToken.None);

    /// <summary>A row that is none of the three shows no badge and reads none.</summary>
    [Fact]
    public Task A_row_that_is_none_of_the_three_shows_and_reads_no_badge() => Session.Dispatch(() =>
    {
        PropertyEditorWrapper row = new() { DataContext = new StringPropertyEditorViewModel(new FakeEditorSchema("settings.name"), FakeEditorScope.User) };

        ShownContent.WhileShown([row], _ =>
        {
            Assert.Equal(["Text 'name'"], HeadingIn(ShownContent.Read(row)));
            Assert.Empty(GlyphsShownIn(row));
        });
    }, CancellationToken.None);

    /// <summary>The words and the tooltips are the host's, and the glyphs stay outside them.</summary>
    [Fact]
    public Task The_words_of_the_badges_and_their_tooltips_are_the_host_s() => Session.Dispatch(() =>
    {
        WrapperStrings.Resolver = key => $"‹{key}›";
        PropertyEditorWrapper row = new() { DataContext = Marked() };

        ShownContent.WhileShown([row], _ =>
        {
            Assert.Equal(
                ["Text 'name'", "Text '‹NameReadOnly›' (‹TipReadOnly›)", "Text '‹NameUndocumented›' (‹TipUndocumented›)", "Text '‹LabelNew›'"],
                HeadingIn(ShownContent.Read(row)));
            Assert.Equal(["🔒", "🕵", "✨ "], GlyphsShownIn(row));
            Assert.Equal(
                ["‹TipReadOnly›", "‹TipUndocumented›", "‹TipNewSetting›"],
                row.GetVisualDescendants()
                   .OfType<Border>()
                   .Where(border => border.Classes.Any(name => name is "ReadOnlyBadge" or "UndocumentedBadge" or "NewBadge"))
                   .Select(ToolTip.GetTip));
        });
    }, CancellationToken.None);

    /// <summary>
    /// The word of NEW stands where one text of the glyph and the word would have it, and the badge is as wide as that text
    /// makes it.
    /// </summary>
    /// <remarks>
    /// Avalonia's layout rounds each width up to a whole pixel, so two texts side by side could be a pixel wider than one
    /// of both. A letter of the headless platform's is as wide as its font size, 9 here, so at 175 percent the glyph's text
    /// and the word's each end in the middle of a pixel.
    /// </remarks>
    [Fact]
    public Task The_word_of_NEW_stands_where_one_text_of_its_glyph_and_the_word_would_have_it() => Session.Dispatch(() =>
    {
        const double Scaling = 1.75;
        PropertyEditorWrapper row = new() { DataContext = Marked() };
        Border asOneText = new()
        {
            Padding = new Thickness(6, 2),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock { Text = "✨ NEW", FontSize = 9, FontWeight = FontWeight.Bold },
        };

        ShownContent.WhileShown([row, asOneText], window =>
        {
            window.SetRenderScaling(Scaling);
            Dispatcher.UIThread.RunJobs();

            Border badge = Assert.Single(row.GetVisualDescendants().OfType<Border>(), border => border.Classes.Contains("NewBadge"));
            TextBlock glyph = Assert.Single(badge.GetVisualDescendants().OfType<TextBlock>(), text => text.Classes.Contains("NewBadgeGlyph"));
            TextBlock word = Assert.Single(badge.GetVisualDescendants().OfType<TextBlock>(), text => text.Classes.Contains("NewBadgeLabel"));
            double end = glyph.TextLayout.WidthIncludingTrailingWhitespace;
            Assert.False(double.IsInteger(end * Scaling), $"The glyph's text is {end} wide, a whole number of pixels, so this would see no rounding.");
            Assert.Equal(end, word.Bounds.X);
            Assert.Equal(asOneText.Bounds.Width, badge.Bounds.Width);
        });
    }, CancellationToken.None);

    /// <summary>A setting that is locked, undocumented and new.</summary>
    private static StringPropertyEditorViewModel Marked() =>
        new(new FakeEditorSchema("settings.name") { IsReadOnly = true, IsUndocumented = true, IsNew = true }, FakeEditorScope.User);

    /// <summary>What was read before the editor's own control, which is the first that is no text.</summary>
    private static IEnumerable<string> HeadingIn(string[] read) => read.SkipWhile(line => !line.StartsWith("Text", StringComparison.Ordinal))
                                                                       .TakeWhile(line => line.StartsWith("Text", StringComparison.Ordinal));

    private static IEnumerable<string?> GlyphsShownIn(PropertyEditorWrapper row) =>
        row.GetVisualDescendants()
           .OfType<TextBlock>()
           .Where(text => text.IsEffectivelyVisible && text.Classes.Any(name => name is "ReadOnlyGlyph" or "UndocumentedGlyph" or "NewBadgeGlyph"))
           .Select(text => text.Text);
}
