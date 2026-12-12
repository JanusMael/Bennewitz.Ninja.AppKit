using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// <c>TipCell</c>'s fill (<c>plans/00010</c>, decision 4): transparent with no theme file included, so the pointer finds
/// the whole cell and its tooltip covers it, read from <c>EditorColors.NoFill</c>; and a default value, which any style
/// of a host's replaces.
/// </summary>
/// <remarks>
/// ⚠ The pointer finds only what a frame has drawn: Avalonia 12.1.3 hit-tests a visual through the draw list its render
/// recorded, and a visual with none is never hit. The headless platform renders only at the ticks of its timer, a
/// frame's length apart, so a test that hit-tests before the first tick after its window is shown finds nothing, which
/// a fast run of this one did; it renders a frame first, as the platform's own pointer methods do.
/// </remarks>
public sealed class TipCellTests
{
    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    [Fact]
    public Task Its_fill_is_transparent_with_no_theme_file_included_and_the_pointer_finds_the_cell() => Session.Dispatch(() =>
    {
        Palette.TakeOutEveryTheme(Application.Current!);
        TipCell cell = new() { Width = 120, Height = 40 };
        Window window = new() { Width = 300, Height = 100, Content = new StackPanel { Children = { cell } } };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            Assert.Same(EditorColors.NoFill, cell.Background);
            Assert.Equal(Colors.Transparent, Palette.ColourOf(cell.Background, "TipCell's fill"));

            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            Point centre = cell.TranslatePoint(new Point(60, 20), window)
                           ?? throw new InvalidOperationException("The cell is not in the window.");
            IInputElement? found = window.InputHitTest(centre);
            Assert.True(
                found is Visual visual && (visual == cell || cell.IsVisualAncestorOf(visual)),
                $"The pointer at the cell's centre finds {found?.ToString() ?? "nothing"}, not the cell, so its tooltip "
                + "would not show there.");
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);

    [Fact]
    public Task A_host_s_style_replaces_its_fill() => Session.Dispatch(() =>
    {
        Application application = Application.Current!;
        application.Styles.Add(new Style(selector => selector.OfType<TipCell>())
        {
            Setters = { new Setter(TemplatedControl.BackgroundProperty, Brushes.Khaki) },
        });
        TipCell cell = new() { Width = 120, Height = 40 };
        Window window = new() { Width = 300, Height = 100, Content = cell };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            Assert.Same(Brushes.Khaki, cell.Background);
        }
        finally
        {
            window.Close();
        }
    }, CancellationToken.None);
}
