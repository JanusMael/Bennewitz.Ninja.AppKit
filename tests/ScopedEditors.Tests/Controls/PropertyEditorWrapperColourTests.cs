using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.Abstractions;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Helpers;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Fakes;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// The parts of a rendered row that show no state take their keys through their classes, and follow a change of theme
/// while shown, under Semi and under Fluent (<c>plans/00010</c>, step 4): the line below the row, the property name and
/// its fill, the badge that marks a setting new, the muted texts, and a description's link and variable; a host's style
/// for each part's class wins; and the word beside a tri-state value, which keeps its converter until step 5, takes its
/// key for the theme in effect.
/// </summary>
public sealed class PropertyEditorWrapperColourTests
{
    private const string Description = "Read from EDITOR_HOME_DIR. See https://example.com/docs";

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    /// <summary>A part of a row, how it is found, the class it carries, and the key its property takes.</summary>
    private sealed record Part(
        string What, Func<PropertyEditorWrapper, PropertyEditorViewModel, AvaloniaObject> Find, string Class, AvaloniaProperty Property, string Key);

    private static readonly Part[] Parts =
    [
        new("line below the row", (row, _) => Assert.IsType<Border>(row.Content), EditorClasses.RowDivider, Border.BorderBrushProperty, EditorColors.RowDividerBrush),
        new("property name", (row, _) => Label(row), EditorClasses.PropertyHeadingLabel, TextBlock.ForegroundProperty, EditorColors.AppPropertyHeadingBrush),
        new("fill behind the property name", (row, _) => Assert.IsType<Border>(Label(row).Parent), EditorClasses.PropertyHeading, Border.BackgroundProperty, EditorColors.AppPropertyHeadingBackgroundBrush),
        new("word that marks the value overridden", (row, _) => TextBlockShowing(row, WrapperStrings.LabelOverridden), EditorClasses.SecondaryText, TextBlock.ForegroundProperty, EditorColors.SecondaryTextBrush),
        new("badge that marks the setting new", (row, _) => NewBadge(row), EditorClasses.NewBadge, Border.BackgroundProperty, EditorColors.AccentBackgroundBrush),
        new("label of that badge", (row, _) => Assert.IsType<TextBlock>(NewBadge(row).Child), EditorClasses.NewBadgeLabel, TextBlock.ForegroundProperty, EditorColors.AccentBrush),
        new("description", (row, _) => DescriptionOf(row), EditorClasses.SecondaryText, TextBlock.ForegroundProperty, EditorColors.SecondaryTextBrush),
        new("description's link", (row, _) => InlineChild(row, EditorClasses.Link), EditorClasses.Link, TextBlock.ForegroundProperty, EditorColors.LinkBrush),
        new("description's variable", (row, _) => InlineChild(row, EditorClasses.EnvVar), EditorClasses.EnvVar, TextBlock.ForegroundProperty, EditorColors.EnvVarBrush),
        new("inherited value", (row, vm) => TextBlockShowing(row, vm.InheritedDisplay!), EditorClasses.SecondaryText, TextBlock.ForegroundProperty, EditorColors.SecondaryTextBrush),
    ];

    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_part_that_shows_no_state_takes_its_key_and_follows_a_change_of_theme_while_shown(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            ResourceDictionary palette = Palette.Dictionary();
            application.RequestedThemeVariant = ThemeVariant.Light;
            (PropertyEditorWrapper row, StringPropertyEditorViewModel vm, Window window) = ShowARowOfEveryPart();

            try
            {
                AvaloniaObject[] found = [.. Parts.Select(part => part.Find(row, vm))];
                List<string> wrong = [];
                foreach (ThemeVariant variant in Palette.Changes)
                {
                    application.RequestedThemeVariant = variant;
                    Dispatcher.UIThread.RunJobs();
                    Assert.Equal(variant, window.ActualThemeVariant);

                    for (int index = 0; index < Parts.Length; index++)
                    {
                        Part part = Parts[index];
                        object? paint = found[index].GetValue(part.Property);
                        Color wanted = Palette.ColourIn(palette, variant, part.Key);
                        if (paint is not ISolidColorBrush solid || solid.Color != wanted)
                        {
                            wrong.Add($"The row's {part.What} in {variant} is {paint?.ToString() ?? "nothing"}, where {part.Key} is {wanted}");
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

    /// <summary>
    /// A host's style for each part's class, declared after the include as a host's <c>App.axaml</c> declares it, wins
    /// over the palette's in every theme.
    /// </summary>
    /// <remarks>
    /// A part that took its colour other than by its class, a lookup on the part itself as each did before
    /// <c>plans/00010</c>, would keep the palette's colour, since a value set on the element outranks every style.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_host_s_style_for_each_part_s_class_wins_over_the_palette_s(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            application.RequestedThemeVariant = ThemeVariant.Light;
            foreach (Part part in Parts.DistinctBy(part => (part.Class, part.Property)))
            {
                application.Styles.Add(new Style(selector => selector.Class(part.Class))
                {
                    Setters = { new Setter(part.Property, new SolidColorBrush(Palette.HostColour(part.Key, ThemeVariant.Dark))) },
                });
            }

            (PropertyEditorWrapper row, StringPropertyEditorViewModel vm, Window window) = ShowARowOfEveryPart();

            try
            {
                AvaloniaObject[] found = [.. Parts.Select(part => part.Find(row, vm))];
                List<string> wrong = [];
                foreach (ThemeVariant variant in Palette.Changes)
                {
                    application.RequestedThemeVariant = variant;
                    Dispatcher.UIThread.RunJobs();
                    Assert.Equal(variant, window.ActualThemeVariant);

                    for (int index = 0; index < Parts.Length; index++)
                    {
                        Part part = Parts[index];
                        object? paint = found[index].GetValue(part.Property);
                        Color wanted = Palette.HostColour(part.Key, ThemeVariant.Dark);
                        if (paint is not ISolidColorBrush solid || solid.Color != wanted)
                        {
                            wrong.Add($"The row's {part.What} in {variant} is {paint?.ToString() ?? "nothing"}, "
                                      + $"where the host's style for .{part.Class} gives {wanted}");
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

    /// <summary>
    /// The word beside a tri-state value takes the key of its value for the theme in effect, and the brush it holds
    /// follows a change of theme while shown, a variant that inherits neither reading the Default dictionary.
    /// </summary>
    /// <remarks>
    /// ⚠ Each key holds a value for each theme, so a lookup that passes no theme finds the Default dictionary's Light
    /// value in every theme. <c>BrushHelper</c>'s cache is process-wide, so it is cleared around the test.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_word_beside_a_tri_state_value_takes_its_key_for_the_theme_in_effect_and_follows_a_change(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            ResourceDictionary palette = Palette.Dictionary();
            application.RequestedThemeVariant = ThemeVariant.Light;
            BrushHelper.ResetForTesting();

            BooleanPropertyEditorViewModel vm = new(new FakeEditorSchema("settings.flag", EditorValueType.Boolean), FakeEditorScope.User);
            PropertyEditorWrapper row = new() { DataContext = vm };
            Window window = new() { Width = 900, Height = 400, Content = row };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                CheckBox box = Assert.Single(row.GetVisualDescendants().OfType<CheckBox>());
                StackPanel beside = Assert.IsType<StackPanel>(box.Parent);
                TextBlock word = Assert.IsType<TextBlock>(beside.Children[1]);
                List<string> wrong = [];

                foreach ((bool? value, string key) in (IEnumerable<(bool?, string)>)
                         [(true, EditorColors.BoolEnabled), (false, EditorColors.BoolDisabled), (null, EditorColors.BoolUnset)])
                {
                    application.RequestedThemeVariant = ThemeVariant.Light;
                    vm.Value = value;
                    Dispatcher.UIThread.RunJobs();

                    foreach (ThemeVariant variant in Palette.Changes)
                    {
                        application.RequestedThemeVariant = variant;
                        Dispatcher.UIThread.RunJobs();
                        Assert.Equal(variant, window.ActualThemeVariant);

                        Color wanted = Palette.ColourIn(palette, variant, key);
                        if (word.Foreground is not ISolidColorBrush solid || solid.Color != wanted)
                        {
                            wrong.Add($"The word for {value?.ToString() ?? "unset"} in {variant} is "
                                      + $"{word.Foreground?.ToString() ?? "nothing"}, where {key} is {wanted}");
                        }
                    }
                }

                Assert.True(wrong.Count == 0, $"Under {theme}:\n  " + string.Join("\n  ", wrong));
            }
            finally
            {
                window.Close();
                BrushHelper.ResetForTesting();
            }
        }, CancellationToken.None);

    /// <summary>
    /// Shows a row of a text setting that is new, overridden here, inherits a value from another scope and has a
    /// description holding a variable's name and a link, so the row shows every part of <see cref="Parts"/>.
    /// </summary>
    private static (PropertyEditorWrapper Row, StringPropertyEditorViewModel Vm, Window Window) ShowARowOfEveryPart()
    {
        StringPropertyEditorViewModel vm = new(
            new FakeEditorSchema("settings.home") { Description = Description, IsNew = true },
            FakeEditorScope.User);
        vm.LoadFromValue(new FakeEditorValue("settings.home").With(FakeEditorScope.Project, "inherited"), FakeEditorScope.User);
        vm.IsOverridden = true;
        Assert.True(vm.HasInheritedFromOtherScope, "The row shows no inherited value, so that part cannot be read.");

        PropertyEditorWrapper row = new() { DataContext = vm };
        Window window = new() { Width = 900, Height = 400, Content = row };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (row, vm, window);
    }

    private static TextBlock Label(PropertyEditorWrapper row) =>
        row.FindControl<TextBlock>("PropertyNameLabel") ?? throw new InvalidOperationException("The row has no PropertyNameLabel.");

    private static TextBlock TextBlockShowing(PropertyEditorWrapper row, string text) =>
        Assert.Single(row.GetVisualDescendants().OfType<TextBlock>(), block => block.Text == text);

    private static Border NewBadge(PropertyEditorWrapper row) =>
        Assert.Single(row.GetVisualDescendants().OfType<Border>(), border => Equals(ToolTip.GetTip(border), WrapperStrings.TipNewSetting));

    private static LinkifiedTextBlock DescriptionOf(PropertyEditorWrapper row) =>
        Assert.Single(row.GetVisualDescendants().OfType<LinkifiedTextBlock>());

    private static TextBlock InlineChild(PropertyEditorWrapper row, string className) =>
        Assert.Single(
            DescriptionOf(row).Inlines!.OfType<InlineUIContainer>().Select(container => container.Child).OfType<TextBlock>(),
            block => block.Classes.Contains(className));
}
