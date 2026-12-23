using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Markup.Xaml.Converters;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Markup.Xaml.Templates;
using Avalonia.Media;
using Avalonia.Styling;

namespace ScopedEditors.Tests.Architecture;

/// <summary>
/// A use of each member a sweep of <see cref="AssemblyQualityTests"/> confines that a test can name, read from this
/// assembly's IL by
/// <see cref="AssemblyQualityTests.BNAQ1010_each_sweep_reports_every_member_it_confines_where_its_canary_uses_it"/> and never
/// run.
/// </summary>
/// <remarks>
/// <para>
/// The package uses few of what its sweeps confine, and of a window, a theme, the application and a flyout nothing at all.
/// A rule that had stopped matching one of those members would read the package clean whatever it did, so each sweep's
/// confinements are run here too, where every method makes one use of something they confine (<c>plans/00010</c>, decision 14,
/// the maintainer's choice of 2026-12-03 for AppServices' sweeps).
/// </para>
/// <para>
/// ⚠ One method, one use: the test takes every method of a class here for a use its sweep has to report, and every
/// confinement of the sweep for one a method here has to match. Avalonia's <c>KnownColors</c> is internal, so no test names
/// it.
/// </para>
/// </remarks>
internal static class ConfinedUseCanary
{
    /// <summary>A key as code would write one that gives its helper none.</summary>
    private const string Key = "LE.Any";

    internal static class Colours
    {
        internal static Color MakesAColour() => new(255, 0, 0, 0);

        internal static Color MakesTheDefaultColour() => default;

        internal static Color ReadsANamedColour() => Colors.Red;

        internal static Color ParsesAColour(string text) => Color.Parse(text);

        internal static bool TriesToParseAColour(string text, out Color colour) => Color.TryParse(text, out colour);

        internal static Color MixesAColour() => Color.FromRgb(0, 0, 0);

        internal static Color MixesAColourWithAnOpacity() => Color.FromArgb(255, 0, 0, 0);

        internal static Color TakesAColourFromItsNumber() => Color.FromUInt32(0xFF000000);

        internal static Color TakesAColourFromItsHueAndValue(HsvColor colour) => colour.ToRgb();

        internal static Color TakesAColourFromItsHueAndLightness(HslColor colour) => colour.ToRgb();

        internal static IBrush MakesABrush() => new SolidColorBrush();

        internal static IBrush MakesAnotherKindOfBrush() => new LinearGradientBrush();

        internal static IBrush ReadsANamedBrush() => Brushes.Red;

        internal static IBrush ParsesABrush(string text) => Brush.Parse(text);

        internal static IBrush ParsesABrushOfItsOwnType(string text) => SolidColorBrush.Parse(text);

        internal static Color CastsAColourFromItsHueAndValue(HsvColor colour) => (Color)colour;

        internal static Color CastsAColourFromItsHueAndLightness(HslColor colour) => (Color)colour;

        internal static object MakesAPen() => new Pen(0xFF000000);

        internal static object MakesAnEffect() => new DropShadowEffect();

        internal static object ParsesAnEffect(string text) => Effect.Parse(text);

        internal static BoxShadow ParsesAShadow(string text) => BoxShadow.Parse(text);

        internal static BoxShadows ParsesShadows(string text) => BoxShadows.Parse(text);

        internal static object MakesABrushsConverter() => new BrushConverter();

        internal static object MakesAnEffectsConverter() => new EffectConverter();

        internal static object MakesAConverterOfColours() => new ColorToBrushConverter();

        internal static object? ConvertsAColour(object colour) => ColorToBrushConverter.Convert(colour, typeof(IBrush));
    }

    internal static class Lookups
    {
        internal static object MakesADynamicResource() => new DynamicResourceExtension(Key);

        internal static object MakesAStaticResource() => new StaticResourceExtension(Key);

        internal static object? FindsAResource(Control control) => control.FindResource(Key);

        internal static object? FindsAResourceOfATheme(Control control) => control.FindResource(ThemeVariant.Dark, Key);

        internal static bool TriesToFindAResource(Control control, out object? found) => control.TryFindResource(Key, out found);

        internal static bool TriesToFindAResourceOfATheme(Control control, out object? found) =>
            control.TryFindResource(Key, ThemeVariant.Dark, out found);

        internal static bool GetsAResourceOfAnyNode(IResourceNode node, out object? found) => node.TryGetResource(Key, null, out found);

        internal static bool GetsAResourceOfTheApplication(Application application, out object? found) =>
            application.TryGetResource(Key, null, out found);

        internal static bool GetsAResourceByTheExtension(IResourceHost host, out object? found) =>
            ResourceNodeExtensions.TryGetResource(host, Key, out found);

        internal static object FollowsAResource(Control control) => control.GetResourceObservable(Key);

        internal static object FollowsAResourceOfAProvider(IResourceProvider provider) => provider.GetResourceObservable(Key);
    }

    internal static class Windows
    {
        internal static object BuildsAWindow() => new Window();

        internal static object BuildsAWindowOfItsOwn() => new OwnWindow();
    }

    internal static class Themes
    {
        internal static void SetsTheApplicationsTheme(Application application) =>
            application.RequestedThemeVariant = ThemeVariant.Dark;

        internal static void SetsTheApplicationsThemeThroughItsField(Application application) =>
            application.SetValue(Application.RequestedThemeVariantProperty, ThemeVariant.Dark);

        internal static void SetsAScopesTheme(ThemeVariantScope scope) =>
            scope.RequestedThemeVariant = ThemeVariant.Dark;

        internal static void SetsAScopesThemeThroughItsField(ThemeVariantScope scope) =>
            scope.SetValue(ThemeVariantScope.RequestedThemeVariantProperty, ThemeVariant.Dark);

        internal static void SetsAWindowsTheme(Window window) =>
            window.RequestedThemeVariant = ThemeVariant.Dark;

        internal static void SetsAWindowsThemeThroughItsField(Window window) =>
            window.SetValue(TopLevel.RequestedThemeVariantProperty, ThemeVariant.Dark);
    }

    internal static class TheApplication
    {
        internal static object? ReadsTheApplication() => Application.Current;
    }

    internal static class DataTemplates
    {
        internal static object BuildsATemplateInCode() => new FuncDataTemplate(typeof(string), (_, _) => null);

        internal static object BuildsATypedTemplateInCode() => new FuncDataTemplate<string>((_, _) => null);

        internal static object BuildsTheTemplateOfMarkup() => new DataTemplate();
    }

    internal static class Flyouts
    {
        internal static object BuildsAFlyout() => new Flyout();

        internal static object BuildsAMenuFlyout() => new MenuFlyout();
    }

    internal static class Controls
    {
        internal static object BuildsAControl() => new Border();

        internal static object BuildsAControlWithATheme() => new Button();

        internal static object BuildsAPanel() => new StackPanel();
    }

    /// <summary>A window class of this assembly's, which no sweep leaves out: the package opens no window, its own or another's.</summary>
    private sealed class OwnWindow : Window;
}
