namespace Bennewitz.Ninja.AppServices.Abstractions;

/// <summary>
/// The theme an application is asked to show: the operating system's, followed as it changes, or light or
/// dark whatever the operating system's is.
/// </summary>
/// <remarks>
/// A host stores a mode by its name, which reads back through <see cref="Enum.Parse{TEnum}(string)"/>:
/// <c>System</c>, <c>Light</c> or <c>Dark</c>, the three strings ClaudeForge stores.
/// </remarks>
public enum ThemeMode
{
    /// <summary>The operating system's theme, followed as it changes.</summary>
    System = 0,

    /// <summary>The light theme, whatever the operating system's is.</summary>
    Light = 1,

    /// <summary>The dark theme, whatever the operating system's is.</summary>
    Dark = 2,
}
