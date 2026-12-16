namespace Bennewitz.Ninja.ScopedEditors.Abstractions;

/// <summary>
/// What a host knows of the environment variables its settings' descriptions name: what each is for, and the place in
/// the application that shows it.
/// </summary>
/// <remarks>
/// <para>
/// A host gives one to the descriptions of a window or a view through the Avalonia package's
/// <c>LinkifiedTextBlock.EnvVarLinks</c>, which then shows each variable's name as a link: its tooltip holds what
/// <see cref="Describe"/> gives, and a press calls <see cref="Navigate"/>. With none, a name is plain text.
/// </para>
/// <para>
/// It raises no change, since it holds nothing a control shows: a description asks <see cref="Describe"/> as it is
/// built, and a host whose answers change gives another instance. Both are called on the UI thread.
/// </para>
/// </remarks>
public interface IEnvVarLinks
{
    /// <summary>What the variable <paramref name="name"/> is for.</summary>
    /// <param name="name">The variable's name, as the description writes it.</param>
    /// <returns>Its description, or null where the host has none.</returns>
    string? Describe(string name);

    /// <summary>Shows the variable <paramref name="name"/>, as whoever pressed its link asked.</summary>
    /// <param name="name">The variable's name, as the description writes it.</param>
    /// <remarks>What it throws escapes the press, as what any click's handler of the host's throws does.</remarks>
    void Navigate(string name);
}
