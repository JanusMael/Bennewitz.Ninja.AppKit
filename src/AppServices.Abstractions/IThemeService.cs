using System.ComponentModel;

namespace Bennewitz.Ninja.AppServices.Abstractions;

/// <summary>
/// The application's theme: the mode the host asks for, the theme in effect, and the switch between light and
/// dark.
/// </summary>
/// <remarks>
/// <para>
/// A host builds one service for its application, passing in the mode it stored, and stores <see cref="Mode"/>
/// again when <see cref="INotifyPropertyChanged.PropertyChanged"/> names it. <c>AvaloniaThemeService</c>, in
/// <c>Bennewitz.Ninja.AppServices.Avalonia</c>, implements it; a view model takes this interface, and a test
/// fakes it.
/// </para>
/// <para>
/// <see cref="INotifyPropertyChanged.PropertyChanged"/> is raised for each property whose value changes, and for
/// no other: <see cref="Mode"/> when it is set to another mode, <see cref="IsDark"/> and <see cref="Next"/> when
/// the theme in effect changes between light and dark, which in <see cref="ThemeMode.System"/> is when the
/// operating system's does.
/// </para>
/// </remarks>
public interface IThemeService : INotifyPropertyChanged
{
    /// <summary>The mode the application is asked to show. Setting it applies it.</summary>
    ThemeMode Mode { get; set; }

    /// <summary>Whether the theme in effect is dark.</summary>
    bool IsDark { get; }

    /// <summary>
    /// The theme a toggle switches to, which a button that toggles shows: <see cref="ThemeMode.Light"/> while
    /// the theme in effect is dark, and <see cref="ThemeMode.Dark"/> otherwise, never
    /// <see cref="ThemeMode.System"/>.
    /// </summary>
    ThemeMode Next { get; }

    /// <summary>
    /// Sets <see cref="Mode"/> to <see cref="Next"/>, so a toggle from <see cref="ThemeMode.System"/> leaves it.
    /// </summary>
    void Toggle();
}
