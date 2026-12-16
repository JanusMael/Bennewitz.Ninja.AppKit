using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Controls;

/// <summary>
/// <c>TipCell</c>: a content control to Avalonia's styling, selected alone by its class (<c>plans/00010</c>, decision 7);
/// its tooltip, which its <c>Tip</c> gives it, or its host itself (decision 9); and its fill (decision 4), transparent
/// with no theme file included, so the pointer finds the whole cell and its tooltip covers it, read from
/// <c>EditorColors.NoFill</c>, and a default value, which any style of a host's replaces.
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

    /// <summary>
    /// <c>Tip</c> is the cell's tooltip through each change of it; and a name and a tooltip the host sets on the cell
    /// itself are the host's still once the cell is shown.
    /// </summary>
    [Fact]
    public Task Its_tooltip_is_Tip_and_a_name_and_a_tooltip_the_host_sets_on_the_cell_stand() => Session.Dispatch(() =>
    {
        TipCell tipped = new() { Tip = "the path in full", Content = "a path" };
        TipCell hosts = new() { Content = "a path" };
        AutomationProperties.SetName(hosts, "the host's name");
        ToolTip.SetTip(hosts, "the host's tooltip");

        ShownContent.WhileShown([tipped, hosts], _ =>
        {
            Assert.Equal("the path in full", ToolTip.GetTip(tipped));
            tipped.Tip = "another path in full";
            Assert.Equal("another path in full", ToolTip.GetTip(tipped));

            Assert.Equal("the host's name", AutomationProperties.GetName(hosts));
            Assert.Equal("the host's tooltip", ToolTip.GetTip(hosts));
        });
    }, CancellationToken.None);

    /// <summary>
    /// Its style key is a content control's, and it sets no template and no theme of its own: it shows its content through
    /// the template one beside it takes. A host's plain style for a content control reaches it and replaces its fill; one
    /// for its class reaches it alone, and a class the host gives it stands beside its own; and one naming its type,
    /// <c>:is()</c> included, selects nothing, since a selector reads the style key.
    /// </summary>
    [Fact]
    public Task It_takes_the_styles_for_a_content_control_one_replacing_its_fill_and_is_selected_alone_by_its_class_and_never_by_its_type() =>
        Session.Dispatch(() =>
        {
            Application application = Application.Current!;
            Thickness margin = new(7);
            application.Styles.Add(new Style(selector => selector.OfType<ContentControl>())
            {
                Setters = { new Setter(TemplatedControl.BackgroundProperty, Brushes.Khaki) },
            });
            application.Styles.Add(new Style(selector => selector.OfType<ContentControl>().Class("TipCell"))
            {
                Setters = { new Setter(Layoutable.MarginProperty, margin) },
            });
            application.Styles.Add(new Style(selector => selector.OfType<TipCell>())
            {
                Setters = { new Setter(Control.TagProperty, "selected by its type") },
            });
            application.Styles.Add(new Style(selector => selector.Is<TipCell>())
            {
                Setters = { new Setter(Layoutable.MinWidthProperty, 57.0) },
            });
            TextBlock shown = new() { Text = "what the cell shows" };
            TipCell cell = new() { Classes = { "Host" }, Content = shown };
            ContentControl plain = new() { Content = "what a content control shows" };
            Assert.Equal(typeof(ContentControl), cell.StyleKey);
            Assert.False(cell.IsSet(TemplatedControl.TemplateProperty), "It sets a control template of its own.");
            Assert.False(cell.IsSet(StyledElement.ThemeProperty), "It sets a control theme of its own.");

            ShownContent.WhileShown([cell, plain], _ =>
            {
                Assert.Equal(["TipCell", "Host"], cell.Classes.Where(name => !name.StartsWith(':')));
                Assert.Same(Brushes.Khaki, cell.Background);
                Assert.Same(Brushes.Khaki, plain.Background);
                Assert.Equal(margin, cell.Margin);
                Assert.NotEqual(margin, plain.Margin);
                Assert.Null(cell.Tag);
                Assert.Equal(0, cell.MinWidth);
                Assert.Same(plain.Template, cell.Template);
                Assert.Same(shown, cell.Presenter?.Child);
            });
        }, CancellationToken.None);
}
