namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Accessibility;

/// <summary>
/// Every interactive control the package answers for, in each view of <see cref="Scenes"/>, has a name a screen reader reads,
/// a tooltip and an automation id unique in what its window holds, and every glyph's word is read in its place
/// (<c>plans/00010</c>, decision 14).
/// </summary>
/// <remarks>
/// <para>
/// The package answers for its own controls and for the parts a theme writes in them and in a property's row, a host's editor
/// there included. What <see cref="Walker"/> passes over, the host's own controls, what a standard control builds in its own
/// code and a theme's context flyouts, is counted, so that a walk that took one of the package's for one of those fails.
/// </para>
/// <para>
/// Each test asserts first that the walk met what the view names: the package's own by their ids, a theme's parts by their
/// number. A control the package gains adds its id to <see cref="CommonControls"/> or to <see cref="Scenes"/>. A count that
/// falls with no control gone means that the walker no longer reaches a place.
/// </para>
/// </remarks>
public sealed class WalkTests
{
    /// <summary>The glyphs of a row that shows everything: its severity, beside its name and in its banner, and its four badges.</summary>
    private static readonly string[] OfARow = ["⊗", "⊗", Lock, "🕵", "✨ ‹LabelNew›", "⚠"];

    /// <summary>The one of them a row that is not locked has not.</summary>
    private const string Lock = "🔒";

    public static MatrixTheoryData<HostTheme, string> Views => new([HostTheme.Semi, HostTheme.Fluent], Scenes.All);

    /// <summary>A button a theme draws as an icon alone, given no name, is read by its icon's type, which is none.</summary>
    [Theory]
    [MemberData(nameof(Views))]
    public async Task Each_control_has_a_name_its_peer_reports_with_no_symbol(HostTheme theme, string view)
    {
        Assert.Empty((await Met(theme, view)).Where(found => string.IsNullOrWhiteSpace(found.Name) || (!found.IsNamedByItsText && Walker.HoldsASymbol(found.Name)))
                                             .Select(found => $"{found.Where} is named '{found.Name}'"));
    }

    /// <summary>A scroll bar and its parts owe none, and neither does a part over which its control's shows.</summary>
    [Theory]
    [MemberData(nameof(Views))]
    public async Task Each_control_but_a_scroll_bar_s_shows_a_tooltip(HostTheme theme, string view)
    {
        Assert.Empty((await Met(theme, view)).Where(found => !found.IsOfAScrollBar && string.IsNullOrWhiteSpace(found.Tip))
                                             .Select(found => $"{found.Where} shows '{found.Tip}'"));
    }

    /// <summary>
    /// The id is the one set on the control: its peer would give the name its theme's template calls a part that has none. What
    /// the view hides counts too, so a harness that finds a control by its id in the tree finds one (the maintainer's choice of
    /// 2027-01-01).
    /// </summary>
    [Theory]
    [MemberData(nameof(Views))]
    public async Task Each_control_has_an_id_no_other_in_its_view_has(HostTheme theme, string view)
    {
        Found[] met = await Met(theme, view);
        Assert.Empty(met.Where(found => string.IsNullOrWhiteSpace(found.Id)).Select(found => found.Where));
        Assert.DoesNotContain(met.Select(found => $"{found.Id}").Concat((await Walker.Of(theme, view)).Hidden).CountBy(id => id), count => count.Value > 1);
    }

    /// <summary>
    /// A glyph is in neither view, and the name of what it is in is read by what the content view holds there, since an
    /// element out of it has a name that nobody hears.
    /// </summary>
    [Theory]
    [MemberData(nameof(Views))]
    public async Task Each_glyph_s_word_is_read_in_its_place(HostTheme theme, string view)
    {
        Walk walk = await Walker.Of(theme, view);

        Assert.DoesNotContain(walk.Glyphs, glyph => glyph.Wrong is not null);
        Assert.Equal(GlyphsIn(view).Order(StringComparer.Ordinal), walk.Glyphs.Select(glyph => glyph.Text).Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// In a host's editor of every standard control the walks pass over each control the host built, what two of them build in
    /// their own code and each context flyout a theme sets, and in no other view one that a standard control's code builds.
    /// </summary>
    [Theory]
    [MemberData(nameof(Views))]
    public async Task What_is_passed_over_is_counted(HostTheme theme, string view)
    {
        Walk walk = await Walker.Of(theme, view);

        string[] builtInCode = [.. walk.Of(Whose.Standard).Select(found => found.Type).Distinct().Order(StringComparer.Ordinal)];
        switch (view)
        {
            case Scenes.HostsInARow or Scenes.HostsOwnRow:
                Assert.Equal(["CalendarButton", "CalendarDayButton"], builtInCode);
                Assert.Equal(walk.Hosts, walk.Of(Whose.Host).Length);
                Assert.True(walk.ThemesFlyouts > 0, "No theme's context flyout was met, so nothing shows that the walks pass one over.");
                break;

            // The grid's bars and, in a menu of the host's, its item and the two buttons its theme scrolls it by.
            case "CopyValue" or "CopyValue in a host's menu":
                Assert.Empty(builtInCode);
                Assert.Equal(view == "CopyValue" ? 0 : 1, walk.Of(Whose.Host).Count(found => found.Type == "MenuItem"));
                Assert.Contains(walk.Of(Whose.Host), found => found.Type == "ScrollBar");
                Assert.Equal(view == "CopyValue" ? 0 : 2, walk.Of(Whose.Host).Count(found => found.Where.EndsWith("in ScrollViewer", StringComparison.Ordinal)));
                break;

            default:
                Assert.Empty(builtInCode);
                Assert.Empty(walk.Of(Whose.Host));
                break;
        }
    }

    /// <summary>The controls the package answers for in <paramref name="view"/>, held first to the theme and to those the view names.</summary>
    private static async Task<Found[]> Met(HostTheme theme, string view)
    {
        Walk walk = await Walker.Of(theme, view);
        Assert.Equal(theme, walk.Theme);
        Assert.Empty(walk.Of(Whose.Package).Where(found => !walk.Ids.Contains(found.Id)).Select(found => found.Where));
        Assert.Equal(walk.Ids.Order(StringComparer.Ordinal), walk.Of(Whose.Package).Select(found => found.Id).Order(StringComparer.Ordinal));
        Assert.True(walk.Parts == walk.Of(Whose.Theme).Length,
            $"{view} has {walk.Parts} parts of a theme's, and the walk met {walk.Of(Whose.Theme).Length}:\n  "
            + string.Join("\n  ", walk.Of(Whose.Theme).Select(found => found.Where)));
        return walk.Answered;
    }

    private static string[] GlyphsIn(string view) => view switch
    {
        "AppSeverityTemplate" => ["○", "●", "⚠", "⊗"],
        "DangerAssessmentTemplate" => ["○", "●", "⚠", "⊗", "⚠"],
        Scenes.EveryRow => [.. EditorKinds.All.SelectMany(kind => GlyphsIn(Scenes.RowOf(kind))).SelectMany(glyph => glyph == Lock ? (string[])[glyph] : [glyph, glyph])],
        "a row of FreeFormEnum" => [.. OfARow, "▾"],
        "a row of List" => [.. OfARow, "×", "×"],
        "a row of Object" => [.. OfARow, .. OfARow],
        _ when EditorKinds.All.Any(kind => Scenes.RowOf(kind) == view) => OfARow,
        var _ => [],
    };
}
