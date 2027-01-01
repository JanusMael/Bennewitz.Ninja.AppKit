using Avalonia;
using Avalonia.Controls;
using Bennewitz.Ninja.AppServices.Abstractions;
using Bennewitz.Ninja.AppServices.AvaloniaUI;

namespace AppServices.Tests.Dialogs;

/// <summary>
/// The table of controls: every control the Avalonia package declares, a window aside, with what builds it as a
/// host builds it, its style class and the automation id of every interactive control in it (<c>plans/00006</c>,
/// decisions 7 and 9).
/// </summary>
/// <remarks>
/// <para>
/// The walks over the table of windows walk each row here too, the control alone in a window of its own:
/// <see cref="DialogAccessibilityTests"/> holds every interactive control in it to a name its peer reports, a
/// tooltip and an automation id, and <see cref="DialogStringsTests"/> every word it shows to the host's. A control
/// class or a flyout class the package declares that is missing here fails
/// <see cref="DialogAccessibilityTests.Every_control_and_flyout_class_the_package_declares_is_in_the_table"/>, and one built
/// as another class or without its style class fails
/// <see cref="DialogAccessibilityTests.Each_control_in_the_table_is_built_as_its_class_and_carries_its_style_class"/>.
/// </para>
/// <para>
/// A row builds its control with what it needs to show something, as a host would: a control a service drives is
/// given one, built over the test's application, which each dispatch builds anew, so the service lives as long as
/// the test. The style class and the ids are spelt out, as the table of windows spells out its ids, so a constant
/// the package renames fails here as a host's selector or a harness would.
/// </para>
/// </remarks>
internal static class CommonControls
{
    /// <summary>The controls, each with what builds it, its style class and the ids its interactive controls carry.</summary>
    internal static IReadOnlyList<Entry> All { get; } =
    [
        new(typeof(ThemeToggleButton), ThemeToggle, "ThemeToggle", ["ThemeToggle"]),
    ];

    /// <summary>The name of every row of the table of windows and of this table, which the walks over both take.</summary>
    internal static IReadOnlyList<string> WalkedRows { get; } =
        [.. DialogWindows.All.Select(entry => entry.Type.Name), .. All.Select(entry => entry.Type.Name)];

    /// <summary>The entry for the control class named <paramref name="name"/>.</summary>
    internal static Entry Named(string name)
    {
        return All.Single(entry => entry.Type.Name == name);
    }

    /// <summary>
    /// The window the walks read for the row named <paramref name="row"/>, unshown, and the ids of the interactive
    /// controls in it: the window a row of the table of windows builds, or a window holding nothing but the control
    /// a row of this table builds, with an empty title, since a window's own is Avalonia's word and not the package's.
    /// </summary>
    internal static (Window Window, string[] Ids) Walked(string row)
    {
        if (All.SingleOrDefault(entry => entry.Type.Name == row) is { } control)
        {
            return (new Window { Title = string.Empty, Content = control.Build() }, control.Ids);
        }

        DialogWindows.Entry window = DialogWindows.Named(row);
        return (window.Build(), window.Ids);
    }

    /// <summary>A theme toggle given a theme service in Light, so that it shows Dark, the theme a click switches to.</summary>
    private static Control ThemeToggle()
    {
        return new ThemeToggleButton { Service = new AvaloniaThemeService(Application.Current!, ThemeMode.Light) };
    }

    /// <summary>A control class the package declares, what builds it, its style class, and the ids in it.</summary>
    /// <param name="Type">The control's class.</param>
    /// <param name="Build">Builds the control, unattached, as a host builds it.</param>
    /// <param name="StyleClass">The style class it carries, by which a host's style selects it.</param>
    /// <param name="Ids">
    /// The automation id of each interactive control in it, its own included, in no particular order.
    /// </param>
    internal sealed record Entry(Type Type, Func<Control> Build, string StyleClass, string[] Ids);
}
