using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests;

/// <summary>The tooltips a person sees who points at a place in a window.</summary>
internal static class OpenTooltips
{
    /// <summary>Has every tooltip in <paramref name="application"/> open as it is pointed at, with no wait.</summary>
    internal static void WithoutDelay(Application application) =>
        application.Styles.Add(new Style(selector => selector.Is<Control>()) { Setters = { new Setter(ToolTip.ShowDelayProperty, 0) } });

    /// <summary>
    /// Points at <paramref name="at"/> in <paramref name="window"/> and says which tooltips are open then, each by the
    /// control it is of and its text.
    /// </summary>
    internal static string[] At(Window window, Point at)
    {
        window.MouseMove(at);
        Dispatcher.UIThread.RunJobs();
        return
        [
            .. window.GetVisualDescendants()
                     .OfType<Control>()
                     .Where(ToolTip.GetIsOpen)
                     .Select(control => $"{control.GetType().Name}: {ToolTip.GetTip(control)}"),
        ];
    }
}
