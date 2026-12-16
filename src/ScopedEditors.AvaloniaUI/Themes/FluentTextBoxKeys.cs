namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

/// <summary>
/// The keys under which Fluent keeps the control themes of the two buttons its styles put in a text box
/// (<c>TextBox.xaml</c>, Avalonia.Themes.Fluent 12.1.3), by which alone <see cref="EditorRowPass"/> tells them from a
/// button of the host's.
/// </summary>
internal static class FluentTextBoxKeys
{
    /// <summary>The button that empties the box, in one of the class <c>clearButton</c>.</summary>
    internal const string ClearButton = "FluentTextBoxButton";

    /// <summary>The button that shows or hides what the box holds, in one of the class <c>revealPasswordButton</c>.</summary>
    internal const string RevealButton = "FluentTextBoxToggleButton";
}
