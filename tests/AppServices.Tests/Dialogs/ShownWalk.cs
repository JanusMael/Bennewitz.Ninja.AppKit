using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Diagnostics;
using Avalonia.Headless;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Semi.Avalonia;

namespace AppServices.Tests.Dialogs;

/// <summary>A theme a host may use, under which the shown windows are walked.</summary>
public enum HostTheme
{
    /// <summary>Semi, ClaudeForge's.</summary>
    Semi,

    /// <summary>Fluent, Avalonia's own.</summary>
    Fluent,
}

/// <summary>An interactive control a walk of a shown window met, and what the walk read from it.</summary>
/// <param name="Control">The control.</param>
/// <param name="IsAPart">Whether a theme's template wrote it. What is left is the package's.</param>
/// <param name="Where">What a failure calls it.</param>
/// <param name="Id">The automation id set on it.</param>
/// <param name="Name">The name its peer reports, or null where that is only its content's type, given for want of one.</param>
/// <param name="Tip">Its tooltip, a text or the words of one that is a control, or null.</param>
internal sealed record Met(Control Control, bool IsAPart, string Where, string? Id, string? Name, string? Tip)
{
    /// <summary>Whether it is a scroll bar or a part of one, which shows no tooltip.</summary>
    internal bool IsOfAScrollBar => Control is ScrollBar || Control.TemplatedParent is ScrollBar;
}

/// <summary>What a walk of a shown window met.</summary>
/// <param name="All">Every control in reach.</param>
/// <param name="Interactive">Those a person acts on.</param>
/// <param name="WithAThemesMenu">Those a theme gave a context menu, which is passed over.</param>
/// <param name="Handles">The handles that select text by touch, which Avalonia adds with the focus of a text box, and which are passed over.</param>
internal sealed record ShownWalk(Control[] All, Met[] Interactive, Control[] WithAThemesMenu, TextSelectionHandle[] Handles);

/// <summary>
/// Walks a window as a person and a screen reader may meet it under a theme: shown, each part the theme hides made
/// visible, and each menu, flyout and tooltip reached (<c>plans/00012</c>, decision 6).
/// </summary>
/// <remarks>
/// <para>
/// <see cref="DialogAccessibilityTests"/> walks the same windows unshown, where no template has been applied: that
/// walk holds what the package builds under no theme at all, and this one what a theme adds to it.
/// </para>
/// <para>
/// ⚠ A control is told by who made it, never by what it lacks: a part a theme writes has a templated parent, and what
/// is left is the package's. So a part that loses its name fails, where a walk that knew a part by its name would pass
/// it over.
/// </para>
/// </remarks>
internal static class ShownWalker
{
    /// <summary>Runs <paramref name="test"/> on the UI thread of an application of its own under <paramref name="theme"/>.</summary>
    internal static Task Under(HostTheme theme, Action test) =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly()).Dispatch(() =>
        {
            Application.Current!.Styles.Add(theme == HostTheme.Semi ? new SemiTheme() : (IStyle)new FluentTheme());
            test();
        }, CancellationToken.None);

    /// <summary>Shows <paramref name="window"/>, walks it and leaves it open, for the test to read what it met.</summary>
    internal static ShownWalk Walk(Window window)
    {
        window.Show();
        Dispatcher.UIThread.RunJobs();

        List<Control> withAThemesMenu = [];
        HashSet<Control> met = [];
        Queue<Control> roots = new([window]);
        while (roots.TryDequeue(out Control? root))
        {
            ShowPartsOf(root);

            // A tooltip that is not open has no template applied: what it holds is in its logical tree alone.
            foreach (Control control in Below(root).Concat(root.GetLogicalDescendants().OfType<Control>()).ToArray())
            {
                if (!met.Add(control))
                {
                    continue;
                }

                foreach (Control held in HeldBeside(control, withAThemesMenu))
                {
                    roots.Enqueue(held);
                }
            }
        }

        TextSelectionHandle[] handles = [.. met.OfType<TextSelectionHandle>().Where(handle => handle.FindAncestorOfType<TextSelectorLayer>() is not null)];
        return new ShownWalk([.. met], [.. met.Except(handles).Where(DialogAccessibilityTests.IsInteractive).Select(Read)], [.. withAThemesMenu], handles);
    }

    /// <summary><paramref name="root"/> and every control in its visual tree, an open or closed popup's content included.</summary>
    private static IEnumerable<Control> Below(Control root)
    {
        return From(root).OfType<Control>().Distinct();

        static IEnumerable<Visual> From(Visual visual) =>
            (visual is Popup { Child: { } child } ? visual.GetVisualChildren().Append(child) : visual.GetVisualChildren())
            .SelectMany(From).Prepend(visual);
    }

    /// <summary>
    /// Makes each part a theme hides below <paramref name="root"/> visible, the bars of a view that has nothing to scroll
    /// among them. What is shown may hold parts of its own, as a bar its buttons, so once more until nothing is added.
    /// </summary>
    private static void ShowPartsOf(Control root)
    {
        int before, now = 0;
        do
        {
            before = now;
            foreach (Control part in Below(root).Where(control => control.TemplatedParent is not null).ToArray())
            {
                part.IsVisible = true;
            }

            Dispatcher.UIThread.RunJobs();
            now = Below(root).Count();
        }
        while (now != before);
    }

    /// <summary>
    /// What <paramref name="control"/> shows outside its own tree: its context menu, its flyouts and a tooltip that is a
    /// control. A context menu a theme gives it is noted and left to the theme (<c>plans/00012</c>, requirement c).
    /// </summary>
    private static List<Control> HeldBeside(Control control, List<Control> withAThemesMenu)
    {
        List<Control> held = [];
        if (control.ContextMenu is { } menu)
        {
            menu.Open(control);
            Dispatcher.UIThread.RunJobs();
            held.Add(menu);
        }

        if (control.ContextFlyout is { } context && IsAThemes(control, Control.ContextFlyoutProperty))
        {
            withAThemesMenu.Add(control);
        }
        else
        {
            Open(control.ContextFlyout);
        }

        Open(FlyoutBase.GetAttachedFlyout(control));
        Open((control as Button)?.Flyout);
        Open((control as SplitButton)?.Flyout);
        if (ToolTip.GetTip(control) is Control tip)
        {
            held.Add(tip);
        }

        return held;

        void Open(FlyoutBase? flyout)
        {
            if (flyout is not PopupFlyoutBase shown)
            {
                return;
            }

            shown.ShowAt(control);
            Dispatcher.UIThread.RunJobs();
            held.Add(Assert.IsAssignableFrom<Control>(shown.Popup.Child));
        }
    }

    /// <summary>
    /// Whether a theme gave <paramref name="control"/> its <paramref name="property"/>: it wrote the control, or it set the
    /// value through a style, where the package sets one on the control itself. ⚠ One the package gave through a style of
    /// its own would be taken for the theme's; it gives none.
    /// </summary>
    private static bool IsAThemes(Control control, AvaloniaProperty property) =>
        control.TemplatedParent is not null || control.GetDiagnostic(property).Priority != BindingPriority.LocalValue;

    private static Met Read(Control control)
    {
        string? id = AutomationProperties.GetAutomationId(control);
        string? name = ControlAutomationPeer.CreatePeerForElement(control).GetName();
        return new Met(
            control,
            control.TemplatedParent is not null,
            $"{control.GetType().Name} '{control.Name}' #{id} in {((object?)control.TemplatedParent ?? control.GetLogicalParent())?.GetType().Name}",
            id,
            control is ContentControl { Content: { } content } && content is not string && name == content.ToString() ? null : name,
            ToolTip.GetTip(control) switch
            {
                string text => text,
                Control shown => string.Join(' ', shown.GetSelfAndLogicalDescendants().OfType<TextBlock>().Select(block => block.Inlines?.Text ?? block.Text)),
                var _ => null,
            });
    }
}
