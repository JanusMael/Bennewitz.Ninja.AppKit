using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// <c>JsonHighlightBlock</c>'s runs coloured by their classes (<c>plans/00010</c>, decision 4): each token's run takes its
/// key and follows a change of theme while shown, under Semi and under Fluent, and the punctuation and white space
/// between the tokens carry no class and take the text's colour; a host's style for each token's class wins; and a
/// style added while the text is shown leaves every run coloured, and a description's link and variable beside it.
/// </summary>
/// <remarks>
/// ⚠ <b>A style added while shown takes every element's styles away, and Avalonia applies them again only to a layoutable
/// element, at its next measure</b> (measured 2026-12-11, Avalonia 12.1.3). A <see cref="Run"/> is none, so the block
/// applies its runs' styles again at its own measure; without that a run keeps the text's colour until it is attached
/// again. A description's link and variable are text blocks inside the text, which are layoutable.
/// </remarks>
public sealed class JsonHighlightBlockTests
{
    private const string Json = """{"name": "text", "count": 42, "on": true, "none": null}""";

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    /// <summary>The class each kind of token's run carries, and the key it takes.</summary>
    private static readonly (string Class, string Key)[] Tokens =
    [
        (EditorClasses.JsonKey, EditorColors.JsonKeyBrush),
        (EditorClasses.JsonString, EditorColors.JsonStringBrush),
        (EditorClasses.JsonNumber, EditorColors.JsonNumberBrush),
        (EditorClasses.JsonKeyword, EditorColors.JsonKeywordBrush),
    ];

    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_token_s_run_takes_its_key_and_follows_a_change_of_theme_while_shown(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            ResourceDictionary palette = Palette.Dictionary();
            application.RequestedThemeVariant = ThemeVariant.Light;
            JsonHighlightBlock block = new() { Json = Json };
            Window window = new() { Width = 600, Height = 200, Content = block };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                Run[] runs = RunsOf(block);
                List<string> wrong = [];
                foreach (ThemeVariant variant in Palette.Changes)
                {
                    application.RequestedThemeVariant = variant;
                    Dispatcher.UIThread.RunJobs();
                    Assert.Equal(variant, window.ActualThemeVariant);
                    AssertColoured(runs, [], palette, variant, wrong);
                }

                Assert.True(wrong.Count == 0, $"Under {theme}:\n  " + string.Join("\n  ", wrong));
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    /// <summary>
    /// A host's style for each token's class, declared after the include as a host's <c>App.axaml</c> declares it, wins
    /// over the palette's in every theme; a run coloured on itself, as each was before <c>plans/00010</c>, would not.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_host_s_style_for_each_token_s_class_wins_over_the_palette_s(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            application.RequestedThemeVariant = ThemeVariant.Light;
            foreach ((string name, string key) in Tokens)
            {
                application.Styles.Add(new Style(selector => selector.Class(name))
                {
                    Setters = { new Setter(TextElement.ForegroundProperty, new SolidColorBrush(Palette.HostColour(key, ThemeVariant.Dark))) },
                });
            }

            JsonHighlightBlock block = new() { Json = Json };
            Window window = new() { Width = 600, Height = 200, Content = block };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                Run[] runs = RunsOf(block);
                List<string> wrong = [];
                foreach (ThemeVariant variant in Palette.Changes)
                {
                    application.RequestedThemeVariant = variant;
                    Dispatcher.UIThread.RunJobs();
                    Assert.Equal(variant, window.ActualThemeVariant);
                    foreach ((string name, string key) in Tokens)
                    {
                        Color wanted = Palette.HostColour(key, ThemeVariant.Dark);
                        foreach (Run run in runs.Where(run => run.Classes.Contains(name)))
                        {
                            if (run.Foreground is not ISolidColorBrush solid || solid.Color != wanted)
                            {
                                wrong.Add($"The run of {name} \"{run.Text}\" in {variant} is drawn in "
                                          + $"{run.Foreground?.ToString() ?? "nothing"}, where the host's style gives {wanted}");
                            }
                        }
                    }
                }

                Assert.True(wrong.Count == 0, $"Under {theme}:\n  " + string.Join("\n  ", wrong));
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_style_added_while_shown_leaves_every_run_coloured_and_a_description_s_link_and_variable(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            ResourceDictionary palette = Palette.Dictionary();
            application.RequestedThemeVariant = ThemeVariant.Light;
            JsonHighlightBlock block = new() { Json = Json };
            LinkifiedTextBlock description = new() { SourceText = "Read from EDITOR_HOME_DIR. See https://example.com/docs" };
            Window window = new() { Width = 600, Height = 300, Content = new StackPanel { Children = { block, description } } };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                Run[] runs = RunsOf(block);
                TextBlock[] inlines =
                [
                    .. description.Inlines!.OfType<InlineUIContainer>().Select(container => container.Child).OfType<TextBlock>(),
                ];
                Assert.Equal(2, inlines.Length);
                List<string> wrong = [];
                AssertColoured(runs, inlines, palette, ThemeVariant.Light, wrong);
                Assert.True(wrong.Count == 0, "Before any style is added:\n  " + string.Join("\n  ", wrong));

                application.Styles.Add(new Style(selector => selector.OfType<Border>().Class("NothingHere"))
                {
                    Setters = { new Setter(Border.TagProperty, "unrelated") },
                });
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                AssertColoured(runs, inlines, palette, ThemeVariant.Light, wrong);

                application.RequestedThemeVariant = ThemeVariant.Dark;
                Dispatcher.UIThread.RunJobs();
                AssertColoured(runs, inlines, palette, ThemeVariant.Dark, wrong);

                Assert.True(wrong.Count == 0, $"Under {theme}, after a style was added while shown:\n  " + string.Join("\n  ", wrong));
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    /// <summary>
    /// The runs of <paramref name="block"/>'s text, each kind of token among them, asserting that each run between the
    /// tokens, of punctuation or white space, carries no class and takes the text's colour.
    /// </summary>
    private static Run[] RunsOf(JsonHighlightBlock block)
    {
        SelectableTextBlock text = Assert.Single(block.GetVisualDescendants().OfType<SelectableTextBlock>());
        Run[] runs = [.. text.Inlines!.OfType<Run>()];
        Assert.All(Tokens, token => Assert.Contains(runs, run => run.Classes.Contains(token.Class)));

        Run[] between = [.. runs.Where(run => run.Text!.All(c => char.IsWhiteSpace(c) || "{}[]:,".Contains(c)))];
        Assert.NotEmpty(between);
        Assert.All(between, run => Assert.True(
            run.Classes.Count == 0 && ReferenceEquals(run.Foreground, text.Foreground),
            $"The run \"{run.Text}\" between the tokens carries [{string.Join(", ", run.Classes)}] and is drawn in "
            + $"{run.Foreground?.ToString() ?? "nothing"}, where it carries no class and takes the text's colour, "
            + $"{text.Foreground?.ToString() ?? "nothing"}"));
        return runs;
    }

    /// <summary>
    /// Adds to <paramref name="wrong"/> each run of a token, and each of <paramref name="inlines"/>, not drawn in its key's
    /// colour for <paramref name="variant"/>.
    /// </summary>
    private static void AssertColoured(
        Run[] runs, TextBlock[] inlines, ResourceDictionary palette, ThemeVariant variant, List<string> wrong)
    {
        foreach ((string name, string key) in Tokens)
        {
            Color wanted = Palette.ColourIn(palette, variant, key);
            foreach (Run run in runs.Where(run => run.Classes.Contains(name)))
            {
                Check($"The run of {name} \"{run.Text}\"", run.Foreground, wanted, key);
            }
        }

        foreach (TextBlock inline in inlines)
        {
            string key = inline.Classes.Contains(EditorClasses.Link) ? EditorColors.LinkBrush : EditorColors.EnvVarBrush;
            Check($"The description's \"{inline.Text}\"", inline.Foreground, Palette.ColourIn(palette, variant, key), key);
        }

        void Check(string what, IBrush? foreground, Color wanted, string key)
        {
            if (foreground is not ISolidColorBrush solid || solid.Color != wanted)
            {
                wrong.Add($"{what} in {variant} is drawn in {foreground?.ToString() ?? "nothing"}, where {key} is {wanted}");
            }
        }
    }
}
