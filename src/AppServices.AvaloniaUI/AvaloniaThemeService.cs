using System.ComponentModel;
using Avalonia;
using Avalonia.Controls.Templates;
using Avalonia.Styling;
using Bennewitz.Ninja.AppServices.Abstractions;
using Serilog;

namespace Bennewitz.Ninja.AppServices.AvaloniaUI;

/// <summary>
/// The application's theme on Avalonia: <see cref="IThemeService"/> over the <see cref="Application"/> it is
/// given (<c>plans/00006</c>, decisions 2 and 3).
/// </summary>
/// <remarks>
/// <para>
/// It applies the mode it is built with, and each mode set after it. <see cref="ThemeMode.System"/> requests
/// <see cref="ThemeVariant.Default"/>, under which Avalonia follows the operating system itself, and
/// <see cref="ThemeMode.Light"/> and <see cref="ThemeMode.Dark"/> request their own variant. Requested of the
/// application, the theme reaches every window, a dialog shown modal or not included, and every popup opened
/// from them, tooltips, flyouts and menus among them, each following a change while it is open. A window or a
/// control that requests a theme of its own keeps it, and so does a popup opened from inside it.
/// </para>
/// <para>
/// <see cref="IsDark"/> and <see cref="Next"/> read the application's theme in effect each time they are read,
/// and a theme variant that inherits Dark counts as dark. Until it is disposed, the service listens to the
/// application's changes of theme and raises <see cref="PropertyChanged"/> for each of its properties whose
/// value changed. <see cref="Toggle"/> writes one line, <c>[Theme.Toggle] from=… to=…</c>, at Information.
/// </para>
/// <para>
/// Built, it adds a <see cref="ThemeModeTemplate"/> to the application's data templates, unless a template
/// there already matches a mode, so every control that presents a mode shows its glyph and its label. A host's
/// own template replaces it only when the host adds it to the application before the service is built, or to a
/// window or a control: Avalonia takes the first template that matches.
/// </para>
/// <para>
/// ⚠ It belongs to the UI thread, as the application does, and is built once the framework has initialised. It
/// is the one type in the package that requests a theme: a host that sets the application's
/// <see cref="Application.RequestedThemeVariant"/> itself, or builds a second service on one application,
/// leaves <see cref="Mode"/> stale, though setting <see cref="Mode"/> or toggling requests its theme again.
/// </para>
/// </remarks>
public sealed class AvaloniaThemeService : IThemeService, IDisposable
{
    private static readonly PropertyChangedEventArgs ModeChanged = new(nameof(Mode));
    private static readonly PropertyChangedEventArgs IsDarkChanged = new(nameof(IsDark));
    private static readonly PropertyChangedEventArgs NextChanged = new(nameof(Next));

    private readonly Application _application;
    private ThemeMode _mode;

    /// <summary>Whether the theme in effect was dark when the service last read it to raise a change.</summary>
    private bool _wasDark;

    private bool _disposed;

    /// <summary>
    /// Applies <paramref name="mode"/> to <paramref name="application"/>, adds a <see cref="ThemeModeTemplate"/>
    /// to its data templates unless one there matches a mode, and follows the application's theme in effect until
    /// disposed.
    /// </summary>
    /// <param name="application">The application whose theme the service requests and reads.</param>
    /// <param name="mode">The mode to apply, usually the one the host stored.</param>
    /// <exception cref="ArgumentNullException"><paramref name="application"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="mode"/> is none of <see cref="ThemeModes.All"/>. Nothing is requested, and no template
    /// added.
    /// </exception>
    public AvaloniaThemeService(Application application, ThemeMode mode)
    {
        ArgumentNullException.ThrowIfNull(application);
        ThrowIfUndefined(mode, nameof(mode));

        _application = application;
        _mode = mode;
        AddTemplateUnlessOneMatches(application);
        Request(mode);
        _wasDark = IsDark;
        _application.ActualThemeVariantChanged += OnActualThemeVariantChanged;
    }

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">The value is none of <see cref="ThemeModes.All"/>.</exception>
    /// <exception cref="ObjectDisposedException">The service has been disposed.</exception>
    public ThemeMode Mode
    {
        get => _mode;
        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ThrowIfUndefined(value, nameof(value));

            bool changed = value != _mode;
            _mode = value;
            Request(value);
            Refresh();
            if (changed)
            {
                PropertyChanged?.Invoke(this, ModeChanged);
            }
        }
    }

    /// <inheritdoc />
    public bool IsDark => IsDarkVariant(_application.ActualThemeVariant);

    /// <inheritdoc />
    public ThemeMode Next => IsDark ? ThemeMode.Light : ThemeMode.Dark;

    /// <inheritdoc />
    /// <exception cref="ObjectDisposedException">The service has been disposed.</exception>
    public void Toggle()
    {
        ThemeMode from = _mode;
        ThemeMode to = Next;
        Mode = to;
        Log.Information("[Theme.Toggle] from={From} to={To}", Name(from), Name(to));
    }

    /// <summary>Stops following the application's theme. The theme it requested stays requested.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _application.ActualThemeVariantChanged -= OnActualThemeVariantChanged;
    }

    /// <summary>
    /// Adds a <see cref="ThemeModeTemplate"/> to <paramref name="application"/>'s data templates, unless a
    /// template there already matches a mode: a host's, or a service's built before.
    /// </summary>
    private static void AddTemplateUnlessOneMatches(Application application)
    {
        foreach (IDataTemplate template in application.DataTemplates)
        {
            foreach (ThemeMode mode in ThemeModes.All)
            {
                if (template.Match(mode))
                {
                    return;
                }
            }
        }

        application.DataTemplates.Add(new ThemeModeTemplate());
    }

    private void Request(ThemeMode mode)
    {
        _application.RequestedThemeVariant = mode switch
        {
            ThemeMode.Light => ThemeVariant.Light,
            ThemeMode.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
    }

    private void OnActualThemeVariantChanged(object? sender, EventArgs e) => Refresh();

    /// <summary>Raises <see cref="IsDark"/> and <see cref="Next"/> when the theme in effect changed between light and dark.</summary>
    private void Refresh()
    {
        bool isDark = IsDark;
        if (isDark == _wasDark)
        {
            return;
        }

        _wasDark = isDark;
        PropertyChanged?.Invoke(this, IsDarkChanged);
        PropertyChanged?.Invoke(this, NextChanged);
    }

    /// <summary>Whether <paramref name="variant"/> is Dark or inherits it.</summary>
    private static bool IsDarkVariant(ThemeVariant? variant)
    {
        for (ThemeVariant? current = variant; current is not null; current = current.InheritVariant)
        {
            if (current.Equals(ThemeVariant.Dark))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A mode's name, as a host stores it and the toggle's line writes it.</summary>
    private static string Name(ThemeMode mode) => mode switch
    {
        ThemeMode.System => nameof(ThemeMode.System),
        ThemeMode.Light => nameof(ThemeMode.Light),
        ThemeMode.Dark => nameof(ThemeMode.Dark),
        _ => "unknown",
    };

    private static void ThrowIfUndefined(ThemeMode mode, string parameterName)
    {
        if (mode is not (ThemeMode.System or ThemeMode.Light or ThemeMode.Dark))
        {
            throw new ArgumentOutOfRangeException(parameterName, mode, "A theme mode is System, Light or Dark.");
        }
    }
}
