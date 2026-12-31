using System.Globalization;

namespace Bennewitz.Ninja.AppServices.AvaloniaUI.Dialogs;

/// <summary>
/// The automation id of each interactive control in the windows the package builds: <c>Dialog</c> and the
/// control's role (<c>plans/00007</c>, decision 4). A harness finds a control by its id, whatever label a
/// caller passed.
/// </summary>
/// <remarks>
/// A role a window repeats is numbered from its second control, <c>DialogCopyPath2</c>, by one
/// <see cref="Sequence"/> for the window's message. A part the host's theme writes in a control has the control's
/// id and then its role, and <see cref="DialogParts"/> gives it.
/// </remarks>
internal static class DialogAutomationIds
{
    /// <summary>The button that closes an alert, or accepts the input.</summary>
    internal const string Ok = "DialogOk";

    /// <summary>A confirmation's confirm button, whatever its label.</summary>
    internal const string Confirm = "DialogConfirm";

    /// <summary>The button that closes a dialog without its action.</summary>
    internal const string Cancel = "DialogCancel";

    /// <summary>The unsaved-changes prompt's Save.</summary>
    internal const string Save = "DialogSave";

    /// <summary>The unsaved-changes prompt's Don't Save.</summary>
    internal const string DontSave = "DialogDontSave";

    /// <summary>The input's text box.</summary>
    internal const string Input = "DialogInput";

    /// <summary>A block of a message's text, or an alert's message.</summary>
    internal const string Text = "DialogText";

    /// <summary>The text of a message's code pane.</summary>
    internal const string Code = "DialogCode";

    /// <summary>The 📋 after a path.</summary>
    internal const string CopyPath = "DialogCopyPath";

    /// <summary>The ↗ after a link.</summary>
    internal const string OpenLink = "DialogOpenLink";

    /// <summary>A fatal error's or a notice's read-only details box.</summary>
    internal const string Details = "DialogDetails";

    /// <summary>The button that copies those details.</summary>
    internal const string Copy = "DialogCopy";

    /// <summary>The button that closes a fatal error or a notice.</summary>
    internal const string Close = "DialogClose";

    /// <summary>The view that scrolls a dialog's message or details.</summary>
    internal const string Scroll = "DialogScroll";

    // The roles of the parts a theme writes in a control, each after the id of what it is in: DialogScroll#vscroll#up
    // (plans/00012, decision 2). They are ScopedEditors' roles, so that a harness finds a part the same way in both.

    /// <summary>A horizontal scroll bar.</summary>
    internal const string HorizontalBar = "#hscroll";

    /// <summary>A vertical scroll bar.</summary>
    internal const string VerticalBar = "#vscroll";

    /// <summary>A horizontal bar's button to the left.</summary>
    internal const string Left = "#left";

    /// <summary>A horizontal bar's button to the right.</summary>
    internal const string Right = "#right";

    /// <summary>The track to the left of its thumb.</summary>
    internal const string PageLeft = "#page-left";

    /// <summary>The track to the right of its thumb.</summary>
    internal const string PageRight = "#page-right";

    /// <summary>A vertical bar's button up.</summary>
    internal const string Up = "#up";

    /// <summary>A vertical bar's button down.</summary>
    internal const string Down = "#down";

    /// <summary>The track above its thumb.</summary>
    internal const string PageUp = "#page-up";

    /// <summary>The track below its thumb.</summary>
    internal const string PageDown = "#page-down";

    /// <summary>A bar's thumb.</summary>
    internal const string Thumb = "#thumb";

    /// <summary>A text box's clear button.</summary>
    internal const string Clear = "#clear";

    /// <summary>A text box's reveal button.</summary>
    internal const string Reveal = "#reveal";

    /// <summary>
    /// Numbers the roles a window repeats, so that each id stays unique in it: a role's first control takes
    /// the role's id, and each after it the id and its ordinal, from 2.
    /// </summary>
    internal sealed class Sequence
    {
        private readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);

        /// <summary>The id of the next control in <paramref name="role"/>.</summary>
        internal string Next(string role)
        {
            int ordinal = _counts.TryGetValue(role, out int count) ? count + 1 : 1;
            _counts[role] = ordinal;
            return ordinal == 1 ? role : role + ordinal.ToString(CultureInfo.InvariantCulture);
        }
    }
}
