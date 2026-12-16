using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// The badges that mark a row read only, undocumented and new are read by their words, the host's where it gives any, and
/// their glyphs, 🔒, 🕵 and ✨, by nothing (<c>plans/00010</c>, decision 9).
/// </summary>
/// <remarks>
/// <para>
/// ⚠ Each test compares the whole of what a screen reader finds in the row, in the content view and in the control view,
/// since a name on an element in neither is heard by nobody, and a text block is read by its text whatever name it has.
/// </para>
/// <para>
/// ⚠ ✨ and the word beside it are one text, <c>✨ NEW</c>, which the tests compare whole. Side by side as two they are not
/// drawn where one text has them, in some fonts and at some scales (measured 2026-12-15, Skia), which the headless
/// platform, whose fonts all have one height, cannot show.
/// </para>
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
                "Text 'NEW' (New setting — added since your last session)",
            ];
            Assert.Equal(heading, HeadingIn(ShownContent.Read(row)));
            Assert.Equal(heading, HeadingIn(ShownContent.InTheControlView(row)));
            Assert.Equal(["🔒", "🕵", "✨ NEW"], GlyphsShownIn(row));
        });
    }, CancellationToken.None);

    /// <summary>A setting of one of the three kinds shows the badge of its kind, reads its word, and shows and reads no other.</summary>
    [Theory]
    [InlineData("read only", "🔒", "Text 'Read only' (Read only)")]
    [InlineData("undocumented", "🕵", "Text 'Undocumented' (Undocumented setting — not in the official documentation)")]
    [InlineData("new", "✨ NEW", "Text 'NEW' (New setting — added since your last session)")]
    public Task Each_badge_marks_a_setting_of_its_own_kind_alone(string kind, string glyph, string read) => Session.Dispatch(() =>
    {
        FakeEditorSchema schema = new("settings.name") { IsReadOnly = kind == "read only", IsUndocumented = kind == "undocumented", IsNew = kind == "new" };
        PropertyEditorWrapper row = new() { DataContext = new StringPropertyEditorViewModel(schema, FakeEditorScope.User) };

        ShownContent.WhileShown([row], _ =>
        {
            Assert.Equal([glyph], GlyphsShownIn(row));
            Assert.Equal(["Text 'name'", read], HeadingIn(ShownContent.Read(row)));
        });
    }, CancellationToken.None);

    /// <summary>A person who points at a badge's glyph is told what the badge means.</summary>
    /// <remarks>
    /// ⚠ A host's style gives each glyph a fill here. In an application the pointer finds a glyph by what it draws, and the
    /// headless platform's finds no letter, so without one this would find no badge but the filled one.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task Pointed_at_its_glyph_each_badge_says_what_it_means(HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        OpenTooltips.WithoutDelay(application);
        string[] glyphs = ["ReadOnlyGlyph", "UndocumentedGlyph", "NewBadgeLabel"];
        application.Styles.AddRange(glyphs.Select(glyph =>
            new Style(selector => selector.OfType<TextBlock>().Class(glyph)) { Setters = { new Setter(TextBlock.BackgroundProperty, Brushes.White) } }));
        PropertyEditorWrapper row = new() { DataContext = Marked() };

        ShownContent.WhileShown([row], window =>
        {
            Assert.Equal(
                [
                    "Border: Read only",
                    "Border: Undocumented setting — not in the official documentation",
                    "Border: New setting — added since your last session",
                ],
                glyphs.SelectMany(glyph => OpenTooltips.At(window, DescriptionLinks.CentreOf(window, TextOf(row, glyph)))));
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
                ["Text 'name'", "Text '‹NameReadOnly›' (‹TipReadOnly›)", "Text '‹NameUndocumented›' (‹TipUndocumented›)", "Text '‹LabelNew›' (‹TipNewSetting›)"],
                HeadingIn(ShownContent.Read(row)));
            Assert.Equal(["🔒", "🕵", "✨ ‹LabelNew›"], GlyphsShownIn(row));
            Assert.Equal(
                ["‹TipReadOnly›", "‹TipUndocumented›", "‹TipNewSetting›"],
                row.GetVisualDescendants()
                   .OfType<Border>()
                   .Where(border => border.Classes.Any(name => name is "ReadOnlyBadge" or "UndocumentedBadge" or "NewBadge"))
                   .Select(ToolTip.GetTip));
        });
    }, CancellationToken.None);

    /// <summary>A setting that is locked, undocumented and new.</summary>
    private static StringPropertyEditorViewModel Marked() =>
        new(new FakeEditorSchema("settings.name") { IsReadOnly = true, IsUndocumented = true, IsNew = true }, FakeEditorScope.User);

    /// <summary>What was read before the editor's own control, which is the first that is no text.</summary>
    private static IEnumerable<string> HeadingIn(string[] read) => read.SkipWhile(line => !line.StartsWith("Text", StringComparison.Ordinal))
                                                                       .TakeWhile(line => line.StartsWith("Text", StringComparison.Ordinal));

    /// <summary>The one text of <paramref name="row"/> that carries the style class <paramref name="ofClass"/>.</summary>
    private static TextBlock TextOf(PropertyEditorWrapper row, string ofClass) =>
        Assert.Single(row.GetVisualDescendants().OfType<TextBlock>(), text => text.Classes.Contains(ofClass));

    /// <summary>The texts that hold a glyph of <paramref name="row"/>'s badges, each whole, in the order the row shows them.</summary>
    private static IEnumerable<string?> GlyphsShownIn(PropertyEditorWrapper row) =>
        row.GetVisualDescendants()
           .OfType<TextBlock>()
           .Where(text => text.IsEffectivelyVisible && text.Classes.Any(name => name is "ReadOnlyGlyph" or "UndocumentedGlyph" or "NewBadgeLabel"))
           .Select(text => text.Text);
}
