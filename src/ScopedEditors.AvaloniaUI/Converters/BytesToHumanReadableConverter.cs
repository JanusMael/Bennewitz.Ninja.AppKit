using System.Globalization;
using Avalonia.Data.Converters;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Converters;

/// <summary>
/// Formats a byte count as a short human-readable string: "512 B", "4.3 KB", "1.2 MB", "1.7 GB".
/// Accepts <see cref="long"/>, <see cref="int"/>, or <see cref="double"/>; anything else → empty string.
/// </summary>
/// <remarks>
/// Each unit is the host's word, with the number put in, in the current culture: <see cref="WrapperStrings.LabelBytes"/>,
/// <see cref="WrapperStrings.LabelKilobytes"/>, <see cref="WrapperStrings.LabelMegabytes"/> and
/// <see cref="WrapperStrings.LabelGigabytes"/>, through <see cref="Format"/> and the conversion alike.
/// </remarks>
public sealed class BytesToHumanReadableConverter : IValueConverter
{
    /// <summary>Shared singleton for XAML lookups.</summary>
    public static readonly BytesToHumanReadableConverter Instance = new();

    /// <inheritdoc/>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        long bytes = value switch
        {
            long l => l,
            int i => i,
            double d => (long)d,
            var _ => -1,
        };
        if (bytes < 0)
        {
            return string.Empty;
        }

        return Format(bytes);
    }

    /// <summary>Public static entrypoint so ViewModels can format directly.</summary>
    public static string Format(long bytes)
    {
        const double KB = 1024;
        const double MB = 1024 * 1024;
        const double GB = 1024 * 1024 * 1024;

        return bytes switch
        {
            < (long)KB => WrapperStrings.LabelBytesFor(bytes),
            < (long)MB => WrapperStrings.LabelKilobytesFor(bytes / KB),
            < (long)GB => WrapperStrings.LabelMegabytesFor(bytes / MB),
            var _ => WrapperStrings.LabelGigabytesFor(bytes / GB),
        };
    }

    /// <inheritdoc/>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}