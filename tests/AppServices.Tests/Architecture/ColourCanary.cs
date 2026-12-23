using Avalonia.Markup.Xaml.Converters;
using Avalonia.Media;

namespace AppServices.Tests.Architecture;

/// <summary>
/// A use of each member the colour sweep confines that a test can name, read from this assembly's IL by
/// <see cref="AssemblyQualityTests.BNAQ1010_the_colour_sweep_s_rule_reports_each_member_it_confines_where_ColourCanary_uses_it"/>
/// and never run.
/// </summary>
/// <remarks>
/// ⚠ One method, one use: the test takes every method here for a use the sweep has to report, and every confinement of the
/// sweep for one a method here has to match. The Avalonia package uses three of the members, in <c>DialogColors</c>, so these
/// are the only uses of the others that a test counts. Avalonia's <c>KnownColors</c> is internal, so no test names it.
/// </remarks>
internal static class ColourCanary
{
    internal static Color MakesAColour() => new(255, 0, 0, 0);

    internal static Color ReadsANamedColour() => Colors.Red;

    internal static Color ParsesAColour(string text) => Color.Parse(text);

    internal static bool TriesToParseAColour(string text, out Color colour) => Color.TryParse(text, out colour);

    internal static Color MixesAColour() => Color.FromRgb(0, 0, 0);

    internal static Color MixesAColourWithAnOpacity() => Color.FromArgb(255, 0, 0, 0);

    internal static Color TakesAColourFromItsNumber() => Color.FromUInt32(0xFF000000);

    internal static Color TakesAColourFromItsHueAndValue(HsvColor colour) => colour.ToRgb();

    internal static Color CastsAColourFromItsHueAndValue(HsvColor colour) => (Color)colour;

    internal static Color TakesAColourFromItsHueAndLightness(HslColor colour) => colour.ToRgb();

    internal static Color CastsAColourFromItsHueAndLightness(HslColor colour) => (Color)colour;

    internal static IBrush MakesABrush() => new LinearGradientBrush();

    internal static IBrush ReadsANamedBrush() => Brushes.Red;

    internal static IBrush ParsesABrush(string text) => Brush.Parse(text);

    internal static IBrush ParsesABrushOfItsOwnType(string text) => SolidColorBrush.Parse(text);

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
