using Bennewitz.Ninja.AppServices.Abstractions;

namespace AppServices.Tests.Theming;

/// <summary>
/// The theme contract's vocabulary (<c>plans/00006</c>, decisions 1 and 4): <see cref="ThemeMode"/>'s names,
/// which a host stores, and <see cref="ThemeModes.All"/>, which a selector lists.
/// </summary>
public sealed class ThemeModeTests
{
    /// <summary>The names and values are permanent once released: a host stores the name, and ClaudeForge stores these three.</summary>
    [Fact]
    public void Each_mode_is_named_as_a_host_stores_it_and_reads_back_from_its_name()
    {
        Assert.Equal(["System", "Light", "Dark"], Enum.GetNames<ThemeMode>());
        Assert.Equal([0, 1, 2], Enum.GetValues<ThemeMode>().Select(mode => (int)mode));
        foreach (ThemeMode mode in Enum.GetValues<ThemeMode>())
        {
            Assert.Equal(mode, Enum.Parse<ThemeMode>(mode.ToString()));
        }
    }

    [Fact]
    public void All_lists_System_Light_and_Dark_in_that_order_and_cannot_be_changed()
    {
        Assert.Equal([ThemeMode.System, ThemeMode.Light, ThemeMode.Dark], ThemeModes.All);
        Assert.False(ThemeModes.All is ThemeMode[], "ThemeModes.All is an array a caller could change.");
        IList<ThemeMode> list = Assert.IsAssignableFrom<IList<ThemeMode>>(ThemeModes.All);
        Assert.True(list.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => list[0] = ThemeMode.Dark);
        Assert.Equal(ThemeMode.System, ThemeModes.All[0]);
    }
}
