using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>A way a person, or UI Automation, presses a link.</summary>
public enum Pressing
{
    /// <summary>The mouse, at the link's centre.</summary>
    Click,

    /// <summary>Enter, with the keyboard's focus on the link.</summary>
    Enter,

    /// <summary>Space, with the keyboard's focus on the link.</summary>
    Space,

    /// <summary>UI Automation's invoke, through the link's peer.</summary>
    Invoke,
}

/// <summary>
/// The links in a <see cref="LinkifiedTextBlock"/>'s line, what each shows, and what a person, or UI Automation, does to
/// one in a window that is shown.
/// </summary>
/// <remarks>
/// ⚠ The headless platform's mouse finds only what paints a fill or a border, and text paints neither: it finds a link
/// by the transparent fill the package gives it, and under Semi would pass through one whose fill is null.
/// </remarks>
internal static class DescriptionLinks
{
    /// <summary>The links of <paramref name="text"/>'s line, in the order they stand.</summary>
    internal static HyperlinkButton[] In(LinkifiedTextBlock text) =>
        [.. text.Inlines?.OfType<InlineUIContainer>().Select(container => container.Child).OfType<HyperlinkButton>() ?? []];

    /// <summary>The one link of <paramref name="text"/>'s line that carries the style class <paramref name="ofKind"/>.</summary>
    internal static HyperlinkButton OfKind(LinkifiedTextBlock text, string ofKind) =>
        Assert.Single(In(text), link => link.Classes.Contains(ofKind));

    /// <summary>The words of <paramref name="link"/>: a plain text block, which draws each underscore it holds.</summary>
    internal static TextBlock WordsOf(HyperlinkButton link) => Assert.IsType<TextBlock>(link.Content);

    /// <summary>Presses <paramref name="button"/>, a link or another, in <paramref name="window"/>, and runs what that set off.</summary>
    internal static void Press(Window window, Button button, Pressing pressing)
    {
        switch (pressing)
        {
            case Pressing.Click:
                Point centre = CentreOf(window, button);
                window.MouseMove(centre, RawInputModifiers.None);
                window.MouseDown(centre, MouseButton.Left, RawInputModifiers.None);
                window.MouseUp(centre, MouseButton.Left, RawInputModifiers.None);
                break;
            case Pressing.Enter:
                Assert.True(button.Focus(NavigationMethod.Tab), "The button took no focus, so no key would reach it.");
                PressKey(window, PhysicalKey.Enter);
                break;
            case Pressing.Space:
                Assert.True(button.Focus(NavigationMethod.Tab), "The button took no focus, so no key would reach it.");
                PressKey(window, PhysicalKey.Space);
                break;
            case Pressing.Invoke:
                Assert.IsAssignableFrom<IInvokeProvider>(ControlAutomationPeer.CreatePeerForElement(button)).Invoke();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(pressing), pressing, null);
        }

        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Presses and lets go <paramref name="key"/> on <paramref name="window"/>, and runs what that set off.</summary>
    internal static void PressKey(Window window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPressQwerty(key, modifiers);
        window.KeyReleaseQwerty(key, modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>The centre of <paramref name="control"/>, as a point of <paramref name="window"/>.</summary>
    internal static Point CentreOf(Window window, Control control) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)
        ?? throw new InvalidOperationException("The control is not in the window.");
}
