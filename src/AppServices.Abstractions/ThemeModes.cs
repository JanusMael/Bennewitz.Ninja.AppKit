namespace Bennewitz.Ninja.AppServices.Abstractions;

/// <summary>The theme modes, as a selector lists them.</summary>
public static class ThemeModes
{
    /// <summary>
    /// <see cref="ThemeMode.System"/>, <see cref="ThemeMode.Light"/> and <see cref="ThemeMode.Dark"/>, in that
    /// order: the items of a selector bound to <see cref="IThemeService.Mode"/>.
    /// </summary>
    public static IReadOnlyList<ThemeMode> All { get; } = [ThemeMode.System, ThemeMode.Light, ThemeMode.Dark];
}
