using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Bennewitz.Ninja.ScopedEditors.Abstractions;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Themes;

/// <summary>
/// <c>EditorClasses.Severity</c> (<c>plans/00010</c>, decision 4): set to a severity, it gives an element that severity's
/// class alone of the four and leaves every other class, and the foreground of a text block and of a content control
/// it is set on takes the severity's key, following a change of severity and of theme while shown.
/// </summary>
public sealed class EditorClassesTests
{
    /// <summary>Each severity with the class it gives.</summary>
    private static readonly (AppSeverity Severity, string Class, string Key)[] Severities =
    [
        (AppSeverity.Neutral, EditorClasses.SeverityNeutral, EditorColors.AppSeverityNeutralBrush),
        (AppSeverity.Info, EditorClasses.SeverityInfo, EditorColors.AppSeverityInfoBrush),
        (AppSeverity.Caution, EditorClasses.SeverityCaution, EditorColors.AppSeverityCautionBrush),
        (AppSeverity.Critical, EditorClasses.SeverityCritical, EditorColors.AppSeverityCriticalBrush),
    ];

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    [Fact]
    public Task Each_severity_gives_its_class_alone_of_the_four_and_leaves_every_other_class() => Session.Dispatch(() =>
    {
        Assert.Equal(Enum.GetValues<AppSeverity>().Order(), Severities.Select(row => row.Severity).Order());
        TextBlock text = new();

        // A host's classes, one of them named as a severity's class begins, which a severity leaves as it leaves any.
        string[] hosts = ["HostsOwn", "SeverityDot"];
        text.Classes.AddRange(hosts);

        foreach ((AppSeverity severity, string given, string _) in Severities.Concat(Severities.AsEnumerable().Reverse()))
        {
            EditorClasses.SetSeverity(text, severity);

            Assert.Equal(severity, EditorClasses.GetSeverity(text));
            Assert.Equal([given], SeverityClassesOf(text));
            Assert.All(hosts, host => Assert.Contains(host, text.Classes));
        }

        EditorClasses.SetSeverity(text, null);
        Assert.Null(EditorClasses.GetSeverity(text));
        Assert.Empty(SeverityClassesOf(text));
        Assert.All(hosts, host => Assert.Contains(host, text.Classes));

        EditorClasses.SetSeverity(text, AppSeverity.Caution);
        EditorClasses.SetSeverity(text, (AppSeverity)99);
        Assert.Empty(SeverityClassesOf(text));
        Assert.All(hosts, host => Assert.Contains(host, text.Classes));
    }, CancellationToken.None);

    [Fact]
    public void Neither_accessor_takes_a_missing_element()
    {
        Assert.Throws<ArgumentNullException>(() => EditorClasses.SetSeverity(null!, AppSeverity.Info));
        Assert.Throws<ArgumentNullException>(() => EditorClasses.GetSeverity(null!));
    }

    /// <summary>
    /// A text block and a content control, each given each severity in turn while shown, take that severity's key as
    /// the palette declares it, in each theme they are taken through.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_foreground_of_a_text_block_and_of_a_content_control_takes_its_severity_s_key_and_follows_each_change(
        HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        ResourceDictionary palette = Palette.Dictionary();
        application.RequestedThemeVariant = ThemeVariant.Light;
        TextBlock text = new() { Text = "Text given a severity" };
        ContentControl content = new() { Content = "Content given a severity" };
        Window window = new() { Width = 400, Height = 200, Content = new StackPanel { Children = { text, content } } };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            List<string> wrong = [];
            foreach ((AppSeverity severity, string _, string key) in Severities)
            {
                EditorClasses.SetSeverity(text, severity);
                EditorClasses.SetSeverity(content, severity);

                foreach (ThemeVariant variant in Palette.Changes)
                {
                    application.RequestedThemeVariant = variant;
                    Dispatcher.UIThread.RunJobs();
                    Assert.Equal(variant, window.ActualThemeVariant);
                    Color wanted = Palette.ColourIn(palette, variant, key);

                    Check("text block", text.Foreground);
                    Check("content control", content.Foreground);

                    void Check(string what, IBrush? foreground)
                    {
                        if (foreground is not ISolidColorBrush solid || solid.Color != wanted)
                        {
                            wrong.Add($"A {what} given {severity} in {variant} is drawn in "
                                      + $"{foreground?.ToString() ?? "nothing"}, where {key} is {wanted}");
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

    private static string[] SeverityClassesOf(StyledElement element) =>
        [.. Severities.Select(row => row.Class).Where(element.Classes.Contains)];
}
