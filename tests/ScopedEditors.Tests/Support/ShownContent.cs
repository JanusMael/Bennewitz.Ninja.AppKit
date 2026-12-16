using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>
/// What a control shows, and what a screen reader finds in it, each as a line a test compares whole and a failure
/// prints.
/// </summary>
internal static class ShownContent
{
    /// <summary>
    /// Shows <paramref name="controls"/> one below the other in a window of their own, runs its jobs and then
    /// <paramref name="check"/>, and closes the window whatever came of it.
    /// </summary>
    internal static void WhileShown(Control[] controls, Action<Window> check)
    {
        StackPanel below = new();
        below.Children.AddRange(controls);
        Window window = new() { Width = 900, Height = 900, Content = below };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            check(window);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// What <paramref name="content"/> is: a text block by its text, and anything else by its type and the automation
    /// name set on it, each with the style classes it carries, and then what it holds, in brackets.
    /// </summary>
    internal static string Describe(Control? content)
    {
        if (content is null)
        {
            return "nothing";
        }

        string classes = string.Concat(content.Classes.Where(name => !name.StartsWith(':')).Select(name => "." + name));
        string what = content is TextBlock text ? $"'{text.Text}'" : content.GetType().Name;
        string named = content is not TextBlock && AutomationProperties.GetName(content) is { } name ? $" named '{name}'" : "";
        string held = string.Join(", ", HeldBy(content).Select(Describe));
        return what + named + (classes.Length == 0 ? "" : " " + classes) + (held.Length == 0 ? "" : $" [ {held} ]");
    }

    /// <summary>
    /// What a screen reader stops at in <paramref name="control"/>, itself included: each element of its content view,
    /// in the order they sit, as <see cref="Describe(AutomationPeer)"/> gives it.
    /// </summary>
    /// <remarks>
    /// An element in no view is passed over, and what it holds is not, as a client that walks a view passes over it.
    /// UI Automation's content view holds an element that is both content and a control element. Avalonia calls the text
    /// in a control's template content alone, a box's placeholder and a menu item's shortcut among it, so that text is in
    /// neither view.
    /// </remarks>
    internal static string[] Read(Control control) =>
        [.. Peers(control).Where(peer => peer.IsContentElement() && peer.IsControlElement()).Select(Describe)];

    /// <summary>The same for the control view, which holds every element of the content view and may hold more.</summary>
    internal static string[] InTheControlView(Control control) =>
        [.. Peers(control).Where(peer => peer.IsControlElement()).Select(Describe)];

    /// <summary>An element's control type, its name, and its help text where it has one.</summary>
    internal static string Describe(AutomationPeer peer)
    {
        string help = string.IsNullOrEmpty(peer.GetHelpText()) ? "" : $" ({peer.GetHelpText()})";
        return $"{peer.GetAutomationControlType()} '{peer.GetName()}'{help}";
    }

    /// <summary>Every peer under <paramref name="control"/>'s, itself included, whatever views it is in.</summary>
    internal static IEnumerable<AutomationPeer> Peers(Control control)
    {
        return From(ControlAutomationPeer.CreatePeerForElement(control));

        static IEnumerable<AutomationPeer> From(AutomationPeer peer) => peer.GetChildren().SelectMany(From).Prepend(peer);
    }

    /// <summary>The name a screen reader gives <paramref name="control"/>.</summary>
    internal static string? PeerName(Control control) => ControlAutomationPeer.CreatePeerForElement(control).GetName();

    private static IEnumerable<Control> HeldBy(Control content) => content switch
    {
        Panel panel => panel.Children,
        Decorator { Child: { } child } => [child],
        var _ => [],
    };
}
