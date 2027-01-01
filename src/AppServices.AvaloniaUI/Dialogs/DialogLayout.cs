using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Platform;

namespace Bennewitz.Ninja.AppServices.AvaloniaUI.Dialogs;

/// <summary>
/// What keeps a dialog's buttons in reach however long its message is: a body whose message scrolls and comes
/// before them, and a greatest height its screen has room for (<c>plans/00012</c>, decisions 7 and 9).
/// </summary>
internal static class DialogLayout
{
    /// <summary>The height a dialog that scrolls its message grows to, on a screen with the room.</summary>
    internal const double GreatestHeight = 720;

    /// <summary>The space between a question's message and its buttons.</summary>
    private const double Spacing = 12;

    /// <summary>
    /// The body of a question: what <paramref name="addHeader"/> adds, then <paramref name="message"/> in a
    /// scroll viewer that takes the room left, then <paramref name="buttons"/>.
    /// </summary>
    internal static Grid Question(Control message, Control buttons, Action<Panel>? addHeader = null)
    {
        Grid body = new() { Margin = new Thickness(16), RowSpacing = Spacing };
        addHeader?.Invoke(body);
        body.Children.Add(Scrolled(message));
        body.Children.Add(buttons);
        return InRows(body);
    }

    /// <summary>
    /// Puts each child of <paramref name="body"/> in a row of its own, in the order they were added, the scroll viewer
    /// among them in the one that takes the room left.
    /// </summary>
    /// <remarks>
    /// ⚠ A grid, whose children stay in the order they are read, which is the order Tab and a screen reader meet them in.
    /// A dock panel fills with its last child, so the buttons would come before the message, and the first of the
    /// unsaved-changes prompt's is Don't Save.
    /// </remarks>
    internal static Grid InRows(Grid body)
    {
        foreach (Control child in body.Children)
        {
            Grid.SetRow(child, body.RowDefinitions.Count);
            body.RowDefinitions.Add(new RowDefinition(child is ScrollViewer ? GridLength.Star : GridLength.Auto));
        }

        return body;
    }

    /// <summary>A view of <paramref name="message"/> that scrolls, whose bar shows only while the message does not fit.</summary>
    /// <remarks>
    /// ⚠ The message is in a panel, never the view's own content. A scroll arranges the content again, and a text
    /// block takes each control in its lines out of the window and puts it back whenever it is arranged (Avalonia
    /// 12.1.3, <c>TextBlock.cs</c>, 841 to 899). So a 📋 or a ↗ half in view lost its first click, which scrolled it
    /// into view. A panel that moves arranges nothing in it. What keeps the focus of one is
    /// <c>DialogMessageContent.KeepTheFocus</c>, since a resize arranges the text whatever holds it.
    /// </remarks>
    internal static ScrollViewer Scrolled(Control message) => DialogParts.Named(new ScrollViewer
    {
        Content = new Panel { Children = { message } },
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
    });

    /// <summary>
    /// Lets a person resize <paramref name="question"/>, no narrower than it opens, so that no button that is
    /// whole as it opens is cut off.
    /// </summary>
    internal static void LetResize(Window question)
    {
        question.MinWidth = question.Width;
        question.MaxHeight = GreatestHeight;
        question.SizeToContent = SizeToContent.Height;
        question.CanResize = true;
    }

    /// <summary>
    /// The greatest height of a dialog whose screen has <paramref name="room"/> for it:
    /// <see cref="GreatestHeight"/> or the room, whichever is less, and never less than
    /// <paramref name="least"/>, its least height.
    /// </summary>
    internal static double HeightWithin(double room, double least) => Math.Max(least, Math.Min(GreatestHeight, room));

    /// <summary>
    /// The room for the content of <paramref name="dialog"/> on the screen <paramref name="owner"/> is on, or
    /// infinity where the platform gives no screen.
    /// </summary>
    /// <remarks>
    /// Avalonia centres a dialog on its owner and moves it onto the screen only when the whole of it fits
    /// there (12.1.3, <c>Window.cs</c>, 1339 to 1370), so one with a long message on a small screen had its
    /// title above the screen and its buttons below it.
    /// </remarks>
    internal static double RoomFor(Window dialog, Window owner)
    {
        Screen? screen = owner.Screens.ScreenFromWindow(owner);

        // On Linux a window has a frame only once it is shown, so the owner's stands for the dialog's; an owner
        // that draws its own title bar has none to speak of, so the greater of the two is taken.
        return screen is null
            ? double.PositiveInfinity
            : RoomOn(screen.WorkingArea, screen.Scaling, Math.Max(FrameOf(dialog), FrameOf(owner)));
    }

    /// <summary>
    /// What a <paramref name="workingArea"/>, in pixels, holds at <paramref name="scaling"/> beside a window's
    /// <paramref name="frame"/>, less a pixel.
    /// </summary>
    /// <remarks>
    /// ⚠ The pixel is for Avalonia's rounding: it rounds a window's height up to whole pixels, so one that fills the
    /// area exactly can come out a pixel higher, as on 900 pixels at 175%, and is then not moved onto the screen.
    /// </remarks>
    internal static double RoomOn(PixelRect workingArea, double scaling, double frame) => (workingArea.Height - 1) / scaling - frame;

    private static double FrameOf(Window window) =>
        window.FrameSize is { } size ? Math.Max(0, size.Height - window.ClientSize.Height) : 0;
}
