using Avalonia.Styling;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

/// <summary>
/// The words <c>Themes/EditorControls.axaml</c> gives the parts a theme writes in the package's rows and controls, each read
/// from <see cref="WrapperStrings"/> as a part is styled (<c>plans/00010</c>, decisions 8 and 9).
/// </summary>
/// <remarks>
/// An <c>x:Static</c> of a word in a style reads it once, as the theme file is built, which may be before a host sets its
/// own words, and every part styled afterwards takes that one. A setter whose value is an <see cref="ITemplate"/> builds it
/// for each control it styles (<c>Setter.Instance</c>, Avalonia 12.1.3), so a part takes the word of the moment, as the rest
/// of its row does.
/// </remarks>
internal static class EditorPartWords
{
    /// <summary>A text box's clear button.</summary>
    public static readonly ITemplate ClearText = new Word(static () => WrapperStrings.TipClearText);

    /// <summary>A text box's reveal button.</summary>
    public static readonly ITemplate RevealText = new Word(static () => WrapperStrings.TipRevealText);

    /// <summary>A numeric box's button that raises the value.</summary>
    public static readonly ITemplate Increase = new Word(static () => WrapperStrings.TipIncrease);

    /// <summary>A numeric box's button that lowers the value.</summary>
    public static readonly ITemplate Decrease = new Word(static () => WrapperStrings.TipDecrease);

    /// <summary>A combo box's clear button.</summary>
    public static readonly ITemplate ClearSelection = new Word(static () => WrapperStrings.TipClearSelection);

    /// <summary>An auto-complete box's list.</summary>
    public static readonly ITemplate SuggestionList = new Word(static () => WrapperStrings.TipSuggestionList);

    /// <summary>A horizontal scroll bar.</summary>
    public static readonly ITemplate ScrollHorizontal = new Word(static () => WrapperStrings.NameScrollHorizontal);

    /// <summary>A horizontal scroll bar's button at its left end.</summary>
    public static readonly ITemplate ScrollColumnLeft = new Word(static () => WrapperStrings.NameScrollColumnLeft);

    /// <summary>A horizontal scroll bar's track to the left of its thumb.</summary>
    public static readonly ITemplate ScrollPageLeft = new Word(static () => WrapperStrings.NameScrollPageLeft);

    /// <summary>A horizontal scroll bar's track to the right of its thumb.</summary>
    public static readonly ITemplate ScrollPageRight = new Word(static () => WrapperStrings.NameScrollPageRight);

    /// <summary>A horizontal scroll bar's button at its right end.</summary>
    public static readonly ITemplate ScrollColumnRight = new Word(static () => WrapperStrings.NameScrollColumnRight);

    /// <summary>A vertical scroll bar.</summary>
    public static readonly ITemplate ScrollVertical = new Word(static () => WrapperStrings.NameScrollVertical);

    /// <summary>A vertical scroll bar's button at its top.</summary>
    public static readonly ITemplate ScrollLineUp = new Word(static () => WrapperStrings.NameScrollLineUp);

    /// <summary>A vertical scroll bar's track above its thumb.</summary>
    public static readonly ITemplate ScrollPageUp = new Word(static () => WrapperStrings.NameScrollPageUp);

    /// <summary>A vertical scroll bar's track below its thumb.</summary>
    public static readonly ITemplate ScrollPageDown = new Word(static () => WrapperStrings.NameScrollPageDown);

    /// <summary>A vertical scroll bar's button at its foot.</summary>
    public static readonly ITemplate ScrollLineDown = new Word(static () => WrapperStrings.NameScrollLineDown);

    /// <summary>A scroll bar's thumb.</summary>
    public static readonly ITemplate ScrollPosition = new Word(static () => WrapperStrings.NameScrollPosition);

    /// <summary>The button at the top of a menu taller than its window.</summary>
    public static readonly ITemplate ScrollMenuUp = new Word(static () => WrapperStrings.TipScrollMenuUp);

    /// <summary>The button at the foot of a menu taller than its window.</summary>
    public static readonly ITemplate ScrollMenuDown = new Word(static () => WrapperStrings.TipScrollMenuDown);

    private sealed class Word(Func<string> read) : ITemplate
    {
        public object Build() => read();
    }
}
