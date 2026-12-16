using Avalonia.Styling;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

/// <summary>
/// The root of <c>Themes/AccessibilityNames.axaml</c>: styles that hold none, and that start <see cref="EditorParts"/> as they
/// are built, which gives six parts of a theme's templates the names they ship without, wherever they are
/// (<c>plans/00010</c>, decision 9).
/// </summary>
/// <remarks>
/// A style of the package's would take the place of what a host's control theme, or a style before the include, gives such a
/// part; the helper gives a name only where nothing has. Internal, and named by a file with no <c>x:Class</c>, for the
/// reason <see cref="EditorsStyles"/> gives.
/// </remarks>
internal sealed class AccessibilityNamesStyles : Styles
{
    /// <summary>Builds the styles, and starts the helper where nothing has yet.</summary>
    public AccessibilityNamesStyles() => EditorParts.Register();
}
