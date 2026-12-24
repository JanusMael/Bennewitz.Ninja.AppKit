using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// The badges that mark a row read only, undocumented, new and of a value no editor matches are read by their words, the
/// host's where it gives any, and their glyphs, 🔒, 🕵, ✨ and ⚠, by nothing (<c>plans/00010</c>, decision 9).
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
    /// <summary>What a factory of a host's says of a value it has no editor for.</summary>
    private const string Notice = "No editor takes this shape.";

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
                $"Text 'No matching editor' ({Notice})",
            ];
            Assert.Equal(heading, HeadingIn(ShownContent.Read(row)));
            Assert.Equal(heading, HeadingIn(ShownContent.InTheControlView(row)));
            Assert.Equal(["🔒", "🕵", "✨ NEW", "⚠"], GlyphsShownIn(row));
        });
    }, CancellationToken.None);

    /// <summary>A setting of one of the four kinds shows the badge of its kind, reads its word, and shows and reads no other.</summary>
    [Theory]
    [InlineData("read only", "🔒", "Text 'Read only' (Read only)")]
    [InlineData("undocumented", "🕵", "Text 'Undocumented' (Undocumented setting — not in the official documentation)")]
    [InlineData("new", "✨ NEW", "Text 'NEW' (New setting — added since your last session)")]
    [InlineData("of a value no editor matches", "⚠", $"Text 'No matching editor' ({Notice})")]
    public Task Each_badge_marks_a_setting_of_its_own_kind_alone(string kind, string glyph, string read) => Session.Dispatch(() =>
    {
        FakeEditorSchema schema = new("settings.name") { IsReadOnly = kind == "read only", IsUndocumented = kind == "undocumented", IsNew = kind == "new" };
        string? notice = kind == "of a value no editor matches" ? Notice : null;
        PropertyEditorWrapper row = new() { DataContext = new StringPropertyEditorViewModel(schema, FakeEditorScope.User) { UnsupportedShapeNotice = notice } };

        ShownContent.WhileShown([row], _ =>
        {
            Assert.Equal([glyph], GlyphsShownIn(row));
            Assert.Equal(["Text 'name'", read], HeadingIn(ShownContent.Read(row)));
        });
    }, CancellationToken.None);

    /// <summary>
    /// The row of a map, or of a value of any other shape the package's factory has no editor for, warns that what is typed in
    /// its text box takes the value's place: read by its word, and told whole to who points at it, between the strokes of its
    /// glyph too. The row of a string, which has an editor, warns of nothing.
    /// </summary>
    /// <remarks>No style of the test's gives the badge a fill, so the headless pointer finds it by the package's own.</remarks>
    [Theory]
    [InlineData(HostTheme.Semi, EditorValueType.Dictionary)]
    [InlineData(HostTheme.Fluent, EditorValueType.Dictionary)]
    [InlineData(HostTheme.Semi, EditorValueType.Complex)]
    [InlineData(HostTheme.Semi, EditorValueType.Unknown)]
    public Task The_row_of_a_value_no_editor_matches_warns_that_what_is_typed_takes_its_place(HostTheme theme, EditorValueType shape) =>
        Session.Dispatch(() =>
        {
            const string Warning =
                "No structured editor matches this value's shape — it is shown as a plain text box, "
                + "and what is typed there replaces the value. Register a specialized editor factory to edit it properly.";
            Palette.Use(Application.Current!, theme);
            OpenTooltips.WithoutDelay(Application.Current!);
            PropertyEditorWrapper row = Made(shape), plain = Made(EditorValueType.String);

            ShownContent.WhileShown([row, plain], window =>
            {
                Assert.Equal(["Text 'name'", $"Text 'No matching editor' ({Warning})"], HeadingIn(ShownContent.Read(row)));
                Assert.Equal(["⚠"], GlyphsShownIn(row));
                Border badge = Assert.Single(row.GetVisualDescendants().OfType<Border>(), border => border.Classes.Contains("UnsupportedShapeBadge"));
                Assert.Equal([$"Border: {Warning}"], OpenTooltips.At(window, DescriptionLinks.CentreOf(window, badge)));
                Assert.Single(row.GetVisualDescendants().OfType<TextBox>(), box => box.IsEffectivelyVisible && box.IsEffectivelyEnabled);

                Assert.Equal(["Text 'name'"], HeadingIn(ShownContent.Read(plain)));
                Assert.Empty(GlyphsShownIn(plain));
            });

            static PropertyEditorWrapper Made(EditorValueType shape) =>
                new() { DataContext = new DefaultPropertyEditorFactory().Create(new FakeEditorSchema("settings.name", shape), null, FakeEditorScope.User) };
        }, CancellationToken.None);

    /// <summary>The warning follows the notice of the row's editor while the row is shown, and an empty one is none.</summary>
    [Fact]
    public Task The_warning_follows_its_editor_s_notice_and_an_empty_one_is_none() => Session.Dispatch(() =>
    {
        StringPropertyEditorViewModel editor = new(new FakeEditorSchema("settings.name"), FakeEditorScope.User);
        PropertyEditorWrapper row = new() { DataContext = editor };

        ShownContent.WhileShown([row], _ =>
        {
            foreach ((string? notice, string[] read) in new (string?, string[])[]
                     {
                         (Notice, ["Text 'name'", $"Text 'No matching editor' ({Notice})"]),
                         ("Another reason.", ["Text 'name'", "Text 'No matching editor' (Another reason.)"]),
                         ("", ["Text 'name'"]),
                         (Notice, ["Text 'name'", $"Text 'No matching editor' ({Notice})"]),
                         (null, ["Text 'name'"]),
                     })
            {
                editor.UnsupportedShapeNotice = notice;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(read, HeadingIn(ShownContent.Read(row)));
            }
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
        string[] glyphs = ["ReadOnlyGlyph", "UndocumentedGlyph", "NewBadgeLabel", "UnsupportedShapeGlyph"];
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
                    $"Border: {Notice}",
                ],
                glyphs.SelectMany(glyph => OpenTooltips.At(window, DescriptionLinks.CentreOf(window, TextOf(row, glyph)))));
        });
    }, CancellationToken.None);

    /// <summary>A row that is none of the four shows no badge and reads none.</summary>
    [Fact]
    public Task A_row_that_is_none_of_the_four_shows_and_reads_no_badge() => Session.Dispatch(() =>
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
        PropertyEditorWrapper row = new() { DataContext = Marked(DefaultPropertyEditorFactory.NoStructuredEditorNotice) };

        ShownContent.WhileShown([row], _ =>
        {
            Assert.Equal(
                [
                    "Text 'name'", "Text '‹NameReadOnly›' (‹TipReadOnly›)", "Text '‹NameUndocumented›' (‹TipUndocumented›)",
                    "Text '‹LabelNew›' (‹TipNewSetting›)", "Text '‹NameNoStructuredEditor›' (‹LabelNoStructuredEditor›)",
                ],
                HeadingIn(ShownContent.Read(row)));
            Assert.Equal(["🔒", "🕵", "✨ ‹LabelNew›", "⚠"], GlyphsShownIn(row));
            Assert.Equal(
                ["‹TipReadOnly›", "‹TipUndocumented›", "‹TipNewSetting›", "‹LabelNoStructuredEditor›"],
                row.GetVisualDescendants()
                   .OfType<Border>()
                   .Where(border => border.Classes.Any(name => name is "ReadOnlyBadge" or "UndocumentedBadge" or "NewBadge" or "UnsupportedShapeBadge"))
                   .Select(ToolTip.GetTip));
        });
    }, CancellationToken.None);

    /// <summary>A setting that is locked, undocumented and new, and whose value no editor matches, of which its row says <paramref name="notice"/>.</summary>
    private static StringPropertyEditorViewModel Marked(string notice = Notice) =>
        new(new FakeEditorSchema("settings.name") { IsReadOnly = true, IsUndocumented = true, IsNew = true }, FakeEditorScope.User) { UnsupportedShapeNotice = notice };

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
           .Where(text => text.IsEffectivelyVisible && text.Classes.Any(name => name is "ReadOnlyGlyph" or "UndocumentedGlyph" or "NewBadgeLabel" or "UnsupportedShapeGlyph"))
           .Select(text => text.Text);
}
