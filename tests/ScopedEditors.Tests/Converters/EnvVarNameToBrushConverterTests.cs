using System.Globalization;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Converters;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Converters;

/// <summary>
/// <c>EnvVarNameToBrushConverter</c> (<c>plans/00010</c>, decision 5): through the palette's instance a name takes
/// <c>LE.EnvVarBrush</c>'s colour in each theme, or a host's key's, and the brush it holds takes each new theme's colour
/// with nothing converted again; a host's own instance follows the brush it is given in a brush no other instance
/// hands out, hands out one that is no solid colour as given, and given none leaves the text the colour it has without
/// the binding.
/// </summary>
/// <remarks>
/// ⭐ <b>The assertions are on the brush a name already holds, and on the count of conversions.</b> A converter that
/// made a brush at each conversion would pass a test that converted again after each change of theme; what failed on
/// 2026-09-14 was the brush an element held while nothing converted again, which is what these hold on to and re-read.
/// </remarks>
public sealed class EnvVarNameToBrushConverterTests
{
    private const string Name = "EDITOR_HOME_DIR";

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    /// <summary>Each theme, with the host's key declared once and for each theme.</summary>
    public static TheoryData<HostTheme, bool> ThemesWithHostKeys => new()
    {
        { HostTheme.Semi, false },
        { HostTheme.Semi, true },
        { HostTheme.Fluent, false },
        { HostTheme.Fluent, true },
    };

    [Theory]
    [MemberData(nameof(Themes))]
    public Task Through_the_palette_s_instance_a_name_takes_EnvVarBrush_in_each_theme_with_nothing_converted_again(
        HostTheme theme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        ResourceDictionary palette = Palette.Dictionary();

        FollowEachChange(application, Palette.Changes, variant => Palette.ColourIn(palette, variant, EditorColors.EnvVarBrush));
    }, CancellationToken.None);

    [Theory]
    [MemberData(nameof(ThemesWithHostKeys))]
    public Task Through_the_palette_s_instance_a_name_takes_the_host_s_key_where_the_host_declares_one(
        HostTheme theme, bool forEachTheme) => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        Palette.Use(application, theme);
        if (forEachTheme)
        {
            foreach (ThemeVariant variant in (ThemeVariant[])[ThemeVariant.Light, ThemeVariant.Dark])
            {
                application.Resources.ThemeDictionaries[variant] = new ResourceDictionary
                {
                    [EditorColors.EnvVarBrush] = new SolidColorBrush(Palette.HostColour(EditorColors.EnvVarBrush, variant)),
                };
            }

            FollowEachChange(
                application,
                [ThemeVariant.Light, ThemeVariant.Dark, ThemeVariant.Light],
                variant => Palette.HostColour(EditorColors.EnvVarBrush, variant));
        }
        else
        {
            Color host = Palette.HostColour(EditorColors.EnvVarBrush, ThemeVariant.Light);
            application.Resources[EditorColors.EnvVarBrush] = new SolidColorBrush(host);

            FollowEachChange(application, Palette.Changes, _ => host);
        }
    }, CancellationToken.None);

    [Fact]
    public Task A_host_s_instance_takes_the_colour_and_opacity_of_each_brush_it_is_given_in_the_brush_it_handed_out() =>
        Session.Dispatch(() =>
        {
            EnvVarNameToBrushConverter converter = new() { Brush = new SolidColorBrush(Colors.Teal) { Opacity = 0.8 } };

            ISolidColorBrush handedOut = Assert.IsAssignableFrom<ISolidColorBrush>(Convert(converter));
            Assert.Equal(Colors.Teal, handedOut.Color);
            Assert.Equal(0.8, handedOut.Opacity);

            converter.Brush = new SolidColorBrush(Colors.DarkOrange) { Opacity = 0.6 };

            Assert.Equal(Colors.DarkOrange, handedOut.Color);
            Assert.Equal(0.6, handedOut.Opacity);
            Assert.Same(handedOut, Convert(converter));

            converter.Brush = Brushes.Olive;

            Assert.Equal(Colors.Olive, handedOut.Color);
            Assert.Equal(1.0, handedOut.Opacity);
            Assert.Same(handedOut, Convert(converter));
        }, CancellationToken.None);

    /// <summary>
    /// Two instances hand out two brushes, so a host's instance given a brush leaves the names the palette's instance
    /// coloured in their colour, and the other way round.
    /// </summary>
    [Fact]
    public Task Each_instance_hands_out_a_brush_of_its_own_which_a_change_of_another_s_Brush_leaves_alone() =>
        Session.Dispatch(() =>
        {
            EnvVarNameToBrushConverter first = new() { Brush = new SolidColorBrush(Colors.Teal) };
            EnvVarNameToBrushConverter second = new() { Brush = new SolidColorBrush(Colors.DarkOrange) };

            ISolidColorBrush firstHandedOut = Assert.IsAssignableFrom<ISolidColorBrush>(Convert(first));
            ISolidColorBrush secondHandedOut = Assert.IsAssignableFrom<ISolidColorBrush>(Convert(second));
            Assert.NotSame(firstHandedOut, secondHandedOut);
            Assert.Equal(Colors.Teal, firstHandedOut.Color);
            Assert.Equal(Colors.DarkOrange, secondHandedOut.Color);

            second.Brush = Brushes.Olive;

            Assert.Equal(Colors.Teal, firstHandedOut.Color);
            Assert.Equal(Colors.Olive, secondHandedOut.Color);
        }, CancellationToken.None);

    [Fact]
    public Task A_host_s_instance_given_a_brush_that_is_no_solid_colour_hands_it_out_as_given() => Session.Dispatch(() =>
    {
        LinearGradientBrush gradient = new();
        EnvVarNameToBrushConverter converter = new() { Brush = gradient };

        Assert.Same(gradient, Convert(converter));
    }, CancellationToken.None);

    /// <summary>
    /// An instance given no brush answers <see cref="AvaloniaProperty.UnsetValue"/>, so a name bound through it is drawn
    /// in the colour a name beside it, bound to nothing, is drawn in.
    /// </summary>
    [Fact]
    public Task A_host_s_instance_given_no_brush_leaves_the_text_the_colour_it_has_without_the_binding() =>
        Session.Dispatch(() =>
        {
            EnvVarNameToBrushConverter converter = new();
            Assert.Same(AvaloniaProperty.UnsetValue, Convert(converter));

            Counting counting = new(converter);
            TextBlock bound = new() { Text = Name };
            bound.Bind(TextBlock.ForegroundProperty, new Binding { Source = Name, Converter = counting });
            TextBlock unbound = new() { Text = Name };
            StackPanel panel = new() { Children = { bound, unbound } };
            TextElement.SetForeground(panel, Brushes.DarkSlateGray);
            Window window = new() { Width = 300, Height = 100, Content = panel };
            window.Show();
            Dispatcher.UIThread.RunJobs();

            try
            {
                Assert.Equal(1, counting.Converted);
                Assert.NotNull(unbound.Foreground);
                Assert.Same(unbound.Foreground, bound.Foreground);
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);

    [Fact]
    public Task It_converts_nothing_back() => Session.Dispatch(() =>
    {
        EnvVarNameToBrushConverter converter = new() { Brush = Brushes.Teal };

        Assert.Throws<NotSupportedException>(
            () => converter.ConvertBack(Brushes.Teal, typeof(string), null, CultureInfo.InvariantCulture));
    }, CancellationToken.None);

    private static object? Convert(IValueConverter converter) =>
        converter.Convert(Name, typeof(IBrush), null, CultureInfo.InvariantCulture);

    /// <summary>
    /// Shows a name bound through the palette's instance, takes the application through <paramref name="changes"/>, and
    /// asserts after each that the name holds the brush it was handed first, in <paramref name="expected"/>'s colour, and
    /// that nothing was converted again.
    /// </summary>
    private static void FollowEachChange(Application application, ThemeVariant[] changes, Func<ThemeVariant, Color> expected)
    {
        application.RequestedThemeVariant = ThemeVariant.Light;
        Assert.True(
            application.TryFindResource(EditorColors.EnvVarNameToBrush, out object? found),
            $"The application finds no {EditorColors.EnvVarNameToBrush}, so the palette declares no converter for a host to bind.");
        Counting counting = new(Assert.IsType<EnvVarNameToBrushConverter>(found));
        TextBlock name = new() { Text = Name };
        name.Bind(TextBlock.ForegroundProperty, new Binding { Source = Name, Converter = counting });
        Window window = new() { Width = 300, Height = 100, Content = name };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            IBrush held = Assert.IsAssignableFrom<ISolidColorBrush>(name.Foreground);
            foreach (ThemeVariant variant in changes)
            {
                application.RequestedThemeVariant = variant;
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(variant, window.ActualThemeVariant);

                Assert.Same(held, name.Foreground);
                Color wanted = expected(variant);
                Color drawn = ((ISolidColorBrush)held).Color;
                Assert.True(drawn == wanted, $"In {variant} the name is drawn in {drawn}, where {wanted} was expected.");
            }

            Assert.Equal(1, counting.Converted);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Passes every conversion to the converter it wraps, counting them.</summary>
    private sealed class Counting(IValueConverter inner) : IValueConverter
    {
        public int Converted { get; private set; }

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            Converted++;
            return inner.Convert(value, targetType, parameter, culture);
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            inner.ConvertBack(value, targetType, parameter, culture);
    }
}
