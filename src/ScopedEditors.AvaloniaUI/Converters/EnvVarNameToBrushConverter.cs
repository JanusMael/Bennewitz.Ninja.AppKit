using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Converters;

/// <summary>
/// Colours an environment variable's name: every name the same, whatever its casing, in the colour of
/// <see cref="Brush"/>, so names stand out from the rest of a grid (<c>plans/00010</c>, decision 5).
/// </summary>
/// <remarks>
/// <para>
/// The palette declares one instance under <see cref="Themes.EditorColors.EnvVarNameToBrush"/>, outside its theme
/// dictionaries, its <see cref="Brush"/> a dynamic resource of <see cref="Themes.EditorColors.EnvVarBrush"/>, so a
/// host's key wins and the instance follows the application's theme. A host binds it as
/// <c>{StaticResource LE.EnvVarNameToBrush}</c>, or declares an instance of its own and gives it a brush.
/// </para>
/// <para>
/// ⭐ <b>It hands out one brush of its own</b>, made with no colour, which takes <see cref="Brush"/>'s colour and
/// opacity at each change of <see cref="Brush"/>. A binding never runs its converter again because the converter
/// changed, so a fresh brush at each change would reach only the names converted after it, and one screen would
/// show both themes' colours, the defect of 2026-09-14; a brush changed in place reaches every element holding it.
/// </para>
/// <para>
/// A <see cref="Brush"/> that is no solid colour is handed out as given, and keeps the theme it was given in; an
/// instance given no brush answers <see cref="AvaloniaProperty.UnsetValue"/>, so the text keeps the colour it has
/// without the binding.
/// </para>
/// </remarks>
public sealed class EnvVarNameToBrushConverter : AvaloniaObject, IValueConverter
{
    /// <summary>Identifies the <see cref="Brush"/> styled property.</summary>
    public static readonly StyledProperty<IBrush?> BrushProperty =
        AvaloniaProperty.Register<EnvVarNameToBrushConverter, IBrush?>(nameof(Brush));

    /// <summary>The one brush handed out for a solid <see cref="Brush"/>, made with no colour.</summary>
    private readonly SolidColorBrush _handedOut = new();

    /// <summary>The brush whose colour every name takes.</summary>
    public IBrush? Brush
    {
        get => GetValue(BrushProperty);
        set => SetValue(BrushProperty, value);
    }

    /// <inheritdoc/>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => Brush switch
    {
        null => AvaloniaProperty.UnsetValue,
        ISolidColorBrush => _handedOut,
        var other => other,
    };

    /// <inheritdoc/>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BrushProperty && change.NewValue is ISolidColorBrush solid)
        {
            _handedOut.Color = solid.Color;
            _handedOut.Opacity = solid.Opacity;
        }
    }
}
