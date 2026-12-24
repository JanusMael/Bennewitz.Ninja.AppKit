using System.Text.RegularExpressions;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Localization;

/// <summary>
/// Every word the package shows, names or reads in a view of <see cref="Scenes"/> is the host's once its resolver gives it, and
/// every key of <see cref="WrapperStrings"/> is shown in one, or by a view model or a converter that
/// <see cref="WrapperStringsTests"/> reads (<c>plans/00010</c>, decision 14).
/// </summary>
/// <remarks>
/// The views are walked under a resolver that gives each key its own name in marks, so a word that came from anywhere else has
/// none. What is left of a view's words once the marks, what the view was given, the glyphs and the white space are taken out
/// is the package's English, or a theme's. Each word a view was given has to be met too: one that is not says that the view no
/// longer shows what it was built to.
/// </remarks>
public sealed partial class WalkedWordsTests
{
    /// <summary>
    /// The English that stays in a host's editor, all of it on a part a theme writes: what two standard controls' own code sets,
    /// over any value the package could give, and what a template writes, a scroll bar's and a drawer page's, which is the
    /// host's theme's to say. Both themes write the same.
    /// </summary>
    private static readonly string[] PassedOver =
    [
        "Go back", "Next page", "Previous page",
        "Column left", "Column right", "Line down", "Line up", "Page down", "Page left", "Page right", "Page up", "Position",
        "Toggle navigation drawer",
    ];

    /// <summary>
    /// The keys no view shows, each of them a word of a view model or a converter, read from it in
    /// <see cref="WrapperStringsTests"/>: a size in bytes, which a host shows, a list's count and its example, and the notice of
    /// a value no editor matches, which the views give in a host's words and <c>PropertyEditorWrapperBadgeTests</c> reads.
    /// </summary>
    private static readonly string[] ShownByNoView =
    [
        nameof(WrapperStrings.LabelBytes),
        nameof(WrapperStrings.LabelExample),
        nameof(WrapperStrings.LabelGigabytes),
        nameof(WrapperStrings.LabelItemCount),
        nameof(WrapperStrings.LabelKilobytes),
        nameof(WrapperStrings.LabelMegabytes),
        nameof(WrapperStrings.LabelNoStructuredEditor),
    ];

    public static MatrixTheoryData<HostTheme, string> Views => new([HostTheme.Semi, HostTheme.Fluent], Scenes.All);

    [Theory]
    [MemberData(nameof(Views))]
    public async Task Each_word_the_package_gives_is_the_host_s(HostTheme theme, string view)
    {
        Walk walk = await Walker.Of(theme, view);
        Assert.NotEmpty(walk.Says);

        Said[] english = [.. walk.Says.Where(said => IsEnglish(said.Text, walk.Given))];
        string[] passedOver = view is Scenes.HostsInARow or Scenes.HostsOwnRow ? PassedOver : [];
        Assert.Empty(english.Where(said => !passedOver.Contains(said.Text)).Select(said => $"{said.Where} says '{said.Text}'"));
        Assert.Empty(passedOver.Except(english.Select(said => said.Text)));
        Assert.DoesNotContain(walk.Given, given => !walk.Says.Any(said => said.Text.Contains(given, StringComparison.Ordinal)));
    }

    [Fact]
    public async Task Each_key_is_shown_in_a_view_or_by_a_view_model_or_a_converter()
    {
        HashSet<string> shown = [];
        foreach (string view in Scenes.All)
        {
            foreach (HostTheme theme in (HostTheme[])[HostTheme.Semi, HostTheme.Fluent])
            {
                Walk walk = await Walker.Of(theme, view);
                shown.UnionWith(walk.Says.SelectMany(said => Marks().Matches(said.Text)).Select(mark => mark.Groups[1].Value));
            }
        }

        string[] declared = [.. WrapperStringsTests.Declared.Select(word => word.Key).Order(StringComparer.Ordinal)];
        Assert.Equal(ShownByNoView, declared.Where(key => !shown.Contains(key)));
        Assert.Empty(shown.Except(declared));
        Assert.All(ShownByNoView, key => Assert.Contains(WrapperStringsTests.Shown, word => word.Marked.Contains($"‹{key}›", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Whether anything is left of <paramref name="text"/> without the host's marks, the words its view was
    /// <paramref name="given"/>, the glyphs and the white space.
    /// </summary>
    private static bool IsEnglish(string text, string[] given)
    {
        string left = given.OrderByDescending(word => word.Length).Aggregate(Marks().Replace(text, ""), (left, word) => left.Replace(word, "", StringComparison.Ordinal));
        return !string.IsNullOrWhiteSpace(Walker.WithoutSymbols(left));
    }

    [GeneratedRegex("‹([A-Za-z]+)›")]
    private static partial Regex Marks();
}
