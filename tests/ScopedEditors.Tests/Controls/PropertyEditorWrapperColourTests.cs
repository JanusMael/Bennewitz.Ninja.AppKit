using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.Abstractions;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Fakes;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// The parts of a rendered row take their keys through their classes, and follow a change of theme while shown, under
/// Semi and under Fluent (<c>plans/00010</c>, steps 4 and 5): the line below the row, the property name and its fill, the
/// badge that marks a setting new, the muted texts, and a description's link and variable; and, through the package's
/// data templates, its severity's glyph, its danger's banner, its scopes' badges and the word beside a tri-state value. A
/// host's style for each part's class wins; and the word follows its value, in a locked row too.
/// </summary>
/// <remarks>
/// What each template shows for each of its values, in its colours, is held by <c>Templates/</c>'s tests; here is that the
/// row shows its states through them.
/// </remarks>
public sealed class PropertyEditorWrapperColourTests
{
    private const string Description = "Read from EDITOR_HOME_DIR. See https://example.com/docs";
    private const string Why = "Runs shell commands unattended.";

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    /// <summary>
    /// A part of a row, how it is found, the class it carries, the property its colour is read from, and the key that
    /// takes.
    /// </summary>
    private sealed record Part(
        string What, Func<PropertyEditorWrapper, PropertyEditorViewModel, AvaloniaObject> Find, string Class, AvaloniaProperty Property, string Key)
    {
        /// <summary>
        /// The property a style for the class sets: the one the colour is read from, but for the banner's tint, which is
        /// filled with the brush of its own line.
        /// </summary>
        public AvaloniaProperty Set { get; init; } = Property;
    }

    private static readonly Part[] Parts =
    [
        new("line below the row", (row, _) => Assert.IsType<Border>(row.Content), EditorClasses.RowDivider, Border.BorderBrushProperty, EditorColors.RowDividerBrush),
        new("severity's glyph", (row, _) => GlyphIn(Shown<AppSeverity>(row)[0]), EditorClasses.SeverityCaution, TextBlock.ForegroundProperty, EditorColors.AppSeverityCautionBrush),
        new("property name", (row, _) => Label(row), EditorClasses.PropertyHeadingLabel, TextBlock.ForegroundProperty, EditorColors.AppPropertyHeadingBrush),
        new("fill behind the property name", (row, _) => Assert.IsType<Border>(Label(row).Parent), EditorClasses.PropertyHeading, Border.BackgroundProperty, EditorColors.AppPropertyHeadingBackgroundBrush),
        new("badge of the scope in effect", (row, _) => Shown<IEditorScope>(row)[0], EditorClasses.ScopeBadge, Border.BackgroundProperty, EditorColors.ScopeBadgeBrush),
        new("label of that badge", (row, _) => LabelIn(Shown<IEditorScope>(row)[0]), EditorClasses.ScopeBadgeLabel, TextBlock.ForegroundProperty, EditorColors.ScopeBadgeTextBrush),
        new("word that marks the value overridden", (row, _) => TextBlockShowing(row, WrapperStrings.LabelOverridden), EditorClasses.SecondaryText, TextBlock.ForegroundProperty, EditorColors.SecondaryTextBrush),
        new("badge that marks the setting new", (row, _) => NewBadge(row), EditorClasses.NewBadge, Border.BackgroundProperty, EditorColors.AccentBackgroundBrush),
        new("glyph of that badge", (row, _) => TextOfClass(NewBadge(row), EditorClasses.NewBadgeGlyph), EditorClasses.NewBadgeGlyph, TextBlock.ForegroundProperty, EditorColors.AccentBrush),
        new("word of that badge", (row, _) => TextOfClass(NewBadge(row), EditorClasses.NewBadgeLabel), EditorClasses.NewBadgeLabel, TextBlock.ForegroundProperty, EditorColors.AccentBrush),
        new("banner's tint", (row, _) => LayerOfTheBanner(row, 0), EditorClasses.DangerBanner, Border.BackgroundProperty, EditorColors.AppSeverityCautionBrush) { Set = Border.BorderBrushProperty },
        new("banner's outline", (row, _) => LayerOfTheBanner(row, 1), EditorClasses.DangerBanner, Border.BorderBrushProperty, EditorColors.AppSeverityCautionBrush),
        new("banner's glyph", (row, _) => GlyphIn(Shown<DangerAssessment>(row)[0]), EditorClasses.SeverityCaution, TextBlock.ForegroundProperty, EditorColors.AppSeverityCautionBrush),
        new("description", (row, _) => DescriptionOf(row), EditorClasses.SecondaryText, TextBlock.ForegroundProperty, EditorColors.SecondaryTextBrush),
        new("description's link", (row, _) => WordsOfTheLink(row, EditorClasses.Link), EditorClasses.Link, TextBlock.ForegroundProperty, EditorColors.LinkBrush),
        new("description's variable", (row, _) => WordsOfTheLink(row, EditorClasses.EnvVar), EditorClasses.EnvVar, TextBlock.ForegroundProperty, EditorColors.EnvVarBrush),
        new("word beside the value", (row, _) => WordBesideTheValue(row), EditorClasses.StatusUnset, TextBlock.ForegroundProperty, EditorColors.BoolUnset),
        new("badge of the scope inherited from", (row, _) => Shown<IEditorScope>(row)[1], EditorClasses.ScopeBadge, Border.BackgroundProperty, EditorColors.ScopeBadgeBrush),
        new("label of that scope's badge", (row, _) => LabelIn(Shown<IEditorScope>(row)[1]), EditorClasses.ScopeBadgeLabel, TextBlock.ForegroundProperty, EditorColors.ScopeBadgeTextBrush),
        new("inherited value", (row, vm) => TextBlockShowing(row, vm.InheritedDisplay!), EditorClasses.SecondaryText, TextBlock.ForegroundProperty, EditorColors.SecondaryTextBrush),
    ];

    [Theory]
    [MemberData(nameof(Themes))]
    public Task Each_part_takes_its_key_and_follows_a_change_of_theme_while_shown(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            ResourceDictionary palette = Palette.Dictionary();
            application.RequestedThemeVariant = ThemeVariant.Light;
            (PropertyEditorWrapper row, BooleanPropertyEditorViewModel vm, Window window) = ShowARowOfEveryPart();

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
                        if (Palette.Drawn(paint) != wanted)
                        {
                            wrong.Add($"The row's {part.What} in {variant} is {Palette.Describe(paint)}, where {part.Key} is {wanted}");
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
            foreach (Part part in Parts.DistinctBy(part => (part.Class, part.Set)))
            {
                application.Styles.Add(new Style(selector => selector.Class(part.Class))
                {
                    Setters = { new Setter(part.Set, new SolidColorBrush(Palette.HostColour(part.Key, ThemeVariant.Dark))) },
                });
            }

            (PropertyEditorWrapper row, BooleanPropertyEditorViewModel vm, Window window) = ShowARowOfEveryPart();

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
                        if (Palette.Drawn(paint) != wanted)
                        {
                            wrong.Add($"The row's {part.What} in {variant} is {Palette.Describe(paint)}, "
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
    /// The word beside a tri-state value is its value's, at the size and weight the row gives it and in its value's key,
    /// following each change of the value and of the theme while shown; and in a locked row too, whose editor is disabled.
    /// </summary>
    /// <remarks>
    /// ⚠ Each key holds a value for each theme, so a lookup that passes no theme finds the Default dictionary's Light
    /// value in every theme, and one made once keeps the theme it was made in.
    /// </remarks>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task The_word_beside_a_tri_state_value_is_its_value_s_in_its_key_in_a_locked_row_too(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Palette.Use(application, theme);
            ResourceDictionary palette = Palette.Dictionary();

            foreach (bool locked in (bool[])[false, true])
            {
                application.RequestedThemeVariant = ThemeVariant.Light;
                FakeEditorSchema schema = new("settings.flag", EditorValueType.Boolean) { IsReadOnly = locked };
                BooleanPropertyEditorViewModel vm = new(schema, FakeEditorScope.User);
                PropertyEditorWrapper row = new() { DataContext = vm };
                List<string> wrong = [];

                ShownContent.WhileShown([row], window =>
                {
                    foreach ((bool? value, string shown, string key) in (IEnumerable<(bool?, string, string)>)
                             [
                                 (true, "Enabled", EditorColors.BoolEnabled),
                                 (false, "Disabled", EditorColors.BoolDisabled),
                                 (null, "Unset", EditorColors.BoolUnset),
                             ])
                    {
                        vm.Value = value;
                        Dispatcher.UIThread.RunJobs();
                        TextBlock word = WordBesideTheValue(row);
                        Assert.Equal(shown, word.Text);
                        Assert.Equal((11, FontWeight.SemiBold), (word.FontSize, word.FontWeight));
                        Assert.Equal(!locked, word.IsEffectivelyEnabled);

                        foreach (ThemeVariant variant in Palette.Changes)
                        {
                            application.RequestedThemeVariant = variant;
                            Dispatcher.UIThread.RunJobs();
                            Assert.Equal(variant, window.ActualThemeVariant);

                            Color wanted = Palette.ColourIn(palette, variant, key);
                            if (Palette.Drawn(word.Foreground) != wanted)
                            {
                                wrong.Add($"{shown} in {variant} is {Palette.Describe(word.Foreground)}, where {key} is {wanted}");
                            }
                        }
                    }
                });

                Assert.True(wrong.Count == 0, $"Under {theme}, in a row that is {(locked ? "" : "not ")}locked:\n  " + string.Join("\n  ", wrong));
            }
        }, CancellationToken.None);

    /// <summary>
    /// Shows a row of a tri-state setting that is new, overridden here, inherits a value from another scope, holds a
    /// danger its value is in and has a description holding an address and a variable's name, a link too by the contract
    /// its window is given, so the row shows every part of <see cref="Parts"/>.
    /// </summary>
    private static (PropertyEditorWrapper Row, BooleanPropertyEditorViewModel Vm, Window Window) ShowARowOfEveryPart()
    {
        BooleanPropertyEditorViewModel vm = new(
            new FakeEditorSchema("settings.home", EditorValueType.Boolean) { Description = Description, IsNew = true },
            FakeEditorScope.User);
        vm.AttachDangerClassifier(new FakeDangerClassifier(new DangerAssessment(AppSeverity.Caution, IsDangerNow: true, Why)));
        vm.LoadFromValue(new FakeEditorValue("settings.home").With(FakeEditorScope.Project, true), FakeEditorScope.User);
        vm.IsOverridden = true;
        Assert.True(vm.HasInheritedFromOtherScope, "The row shows no inherited value, so that part cannot be read.");

        PropertyEditorWrapper row = new() { DataContext = vm };
        Window window = new() { Width = 900, Height = 400, Content = row };
        LinkifiedTextBlock.SetEnvVarLinks(window, new FakeEnvVarLinks());
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (row, vm, window);
    }

    /// <summary>
    /// What each content control of the row that shows a <typeparamref name="T"/> shows for it, in the order they sit.
    /// </summary>
    private static Control[] Shown<T>(PropertyEditorWrapper row) =>
    [
        .. row.GetVisualDescendants()
              .OfType<ContentControl>()
              .Where(control => control.Content is T)
              .Select(control => control.Presenter?.Child ?? throw new InvalidOperationException($"The row shows nothing for its {typeof(T).Name}.")),
    ];

    private static TextBlock GlyphIn(Control shown) => TextOfClass(shown, EditorClasses.SeverityGlyph);

    private static TextBlock LabelIn(Control badge) => TextOfClass(badge, EditorClasses.ScopeBadgeLabel);

    private static TextBlock WordBesideTheValue(PropertyEditorWrapper row) => TextOfClass(Assert.Single(Shown<BooleanStatus>(row)), EditorClasses.BooleanStatus);

    private static Border LayerOfTheBanner(PropertyEditorWrapper row, int index) =>
        Assert.IsType<Border>(Assert.IsType<Panel>(Assert.Single(Shown<DangerAssessment>(row))).Children[index]);

    private static TextBlock TextOfClass(Control shown, string name) =>
        Assert.Single(shown.GetVisualDescendants().OfType<TextBlock>(), text => text.Classes.Contains(name));

    private static TextBlock Label(PropertyEditorWrapper row) =>
        row.FindControl<TextBlock>("PropertyNameLabel") ?? throw new InvalidOperationException("The row has no PropertyNameLabel.");

    private static TextBlock TextBlockShowing(PropertyEditorWrapper row, string text) =>
        Assert.Single(row.GetVisualDescendants().OfType<TextBlock>(), block => block.Text == text);

    private static Border NewBadge(PropertyEditorWrapper row) =>
        Assert.Single(row.GetVisualDescendants().OfType<Border>(), border => Equals(ToolTip.GetTip(border), WrapperStrings.TipNewSetting));

    private static LinkifiedTextBlock DescriptionOf(PropertyEditorWrapper row) =>
        Assert.Single(row.GetVisualDescendants().OfType<LinkifiedTextBlock>());

    /// <summary>The words of the description's one link that carries <paramref name="className"/>, which take its colour from it.</summary>
    private static TextBlock WordsOfTheLink(PropertyEditorWrapper row, string className) =>
        DescriptionLinks.WordsOf(DescriptionLinks.OfKind(DescriptionOf(row), className));
}
