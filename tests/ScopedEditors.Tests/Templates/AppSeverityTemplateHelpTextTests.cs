using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Threading;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Templates;

/// <summary>
/// What a screen reader reads of a severity wherever a control shows one (<c>plans/00010</c>, decision 6): its word,
/// with the help text of the control whose template presents it, following a change of that; and the word alone where
/// that control has none, or where no control's template presents it.
/// </summary>
/// <remarks>
/// <para>
/// Each is read from the whole window's content view, so what the control showing the severity is read as is there
/// beside it: a button and a list item are named by the severity and hold it, so it is heard twice there
/// (<c>plans/00010</c>, Limits).
/// </para>
/// <para>
/// ⚠ A control's own peer falls back to its tooltip for its help text, and a button's to its content's. The template
/// reads the control's help text alone, so the tests set that, and one shows that a tooltip is no help text here.
/// </para>
/// </remarks>
public sealed class AppSeverityTemplateHelpTextTests
{
    private const string First = "Approves every tool.";
    private const string Second = "Reads every file.";

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public static TheoryData<HostTheme> Themes => [HostTheme.Semi, HostTheme.Fluent];

    /// <summary>
    /// What shows a severity, which element's help text the severity reads, and what else a screen reader stops at
    /// there before it, given that help text's reading.
    /// </summary>
    private sealed record Host(string What, Func<(Control Shown, Func<Control> ShowsIt)> Build, Func<string, string[]> ReadBefore);

    private static readonly Host[] Hosts =
    [
        new("a content control", () => Itself(new ContentControl { Content = AppSeverity.Critical }), _ => []),
        new("a TipCell", () => Itself(new TipCell { Content = AppSeverity.Critical }), _ => []),
        new("a button", () => Itself(new Button { Content = AppSeverity.Critical }), help => [$"Button 'Critical'{help}"]),
        new("a list box's item",
            () =>
            {
                ListBox list = new() { ItemsSource = new[] { AppSeverity.Critical } };
                return (list, () => list.ContainerFromIndex(0) ?? throw new InvalidOperationException("The list shows no item."));
            },
            help => ["List ''", $"ListItem 'Critical'{help}"]),
    ];

    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_severity_is_read_by_its_word_and_the_help_text_of_the_control_that_shows_it_following_a_change_of_it(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);

            foreach (Host host in Hosts)
            {
                (Control shown, Func<Control> showsIt) = host.Build();
                ShownContent.WhileShown([shown], _ =>
                {
                    AssertRead("with no help text set", null);

                    foreach (string? help in (string?[])[First, Second, null, First])
                    {
                        AutomationProperties.SetHelpText(showsIt(), help);
                        Dispatcher.UIThread.RunJobs();
                        AssertRead($"once its help text is {(help is null ? "none" : $"\"{help}\"")}", help);
                    }
                });

                void AssertRead(string when, string? help)
                {
                    string heard = help is null ? "" : $" ({help})";
                    string[] expected = [.. host.ReadBefore(heard), $"Text 'Critical'{heard}"];
                    string[] read = ShownContent.Read(shown);
                    Assert.True(
                        expected.SequenceEqual(read),
                        $"Under {theme}, {host.What} that shows a severity is read, {when}, as\n  {string.Join(", ", read)},\nnot\n  "
                        + string.Join(", ", expected));
                }
            }
        }, CancellationToken.None);

    /// <summary>
    /// The tooltip of the control that shows a severity is not its help text: a severity whose control has the first
    /// alone is read by its word alone, so a host that shows one sets both, as the property row does.
    /// </summary>
    [Fact]
    public Task A_severity_is_read_with_no_help_text_where_the_control_that_shows_it_has_a_tooltip_alone() => Session.Dispatch(() =>
    {
        TipCell cell = new() { Content = AppSeverity.Critical, Tip = First };

        ShownContent.WhileShown([cell], _ =>
        {
            Assert.Equal(First, ToolTip.GetTip(cell));
            Assert.Equal(["Text 'Critical'"], ShownContent.Read(cell));
        });
    }, CancellationToken.None);

    /// <summary>
    /// An items control's own item is a presenter no control's template built, so a severity there is read by its word
    /// and with no help text, though the items control is inside a content control that has one.
    /// </summary>
    [Theory]
    [MemberData(nameof(Themes))]
    public Task A_severity_an_items_control_shows_is_read_by_its_word_alone_even_inside_a_control_with_help_text(HostTheme theme) =>
        Session.Dispatch(() =>
        {
            Palette.Use(Application.Current!, theme);
            ItemsControl items = new() { ItemsSource = new[] { AppSeverity.Critical, AppSeverity.Info } };
            ContentControl around = new() { Content = items };
            AutomationProperties.SetHelpText(around, First);

            ShownContent.WhileShown([around], _ =>
            {
                Assert.NotNull(items.ContainerFromIndex(0));
                Assert.Equal(["Text 'Critical'", "Text 'Info'"], ShownContent.Read(items).Where(read => read.StartsWith("Text", StringComparison.Ordinal)));
            });
        }, CancellationToken.None);

    /// <summary>
    /// A popup shows the same content each time it opens, and a severity in it reads the help text its control has by
    /// then, following it while the popup is open. While it is not shown it follows nothing, nor does content its
    /// control has replaced, so the control keeps neither alive.
    /// </summary>
    [Fact]
    public Task A_severity_in_a_popup_follows_the_help_text_each_time_it_opens_and_nothing_follows_it_once_not_shown() => Session.Dispatch(() =>
    {
        ContentControl content = new() { Content = AppSeverity.Critical };
        AutomationProperties.SetHelpText(content, First);
        Popup popup = new() { Child = content };

        ShownContent.WhileShown([popup], _ =>
        {
            Open(true);
            Control root = content.Presenter!.Child!;
            Assert.Equal(First, AutomationProperties.GetHelpText(root));

            Open(false);
            Assert.Null(AutomationProperties.GetHelpText(root));
            AutomationProperties.SetHelpText(content, Second);
            Assert.Null(AutomationProperties.GetHelpText(root));

            Open(true);
            Assert.Same(root, content.Presenter!.Child);
            Assert.Equal(Second, AutomationProperties.GetHelpText(root));
            AutomationProperties.SetHelpText(content, First);
            Assert.Equal(First, AutomationProperties.GetHelpText(root));

            content.Content = AppSeverity.Info;
            Dispatcher.UIThread.RunJobs();
            Assert.NotSame(root, content.Presenter!.Child);
            Assert.Null(AutomationProperties.GetHelpText(root));
            Assert.Equal([$"Text 'Info' ({First})"], ShownContent.Read(content));
        });

        void Open(bool open)
        {
            popup.IsOpen = open;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(open, popup.IsOpen);
        }
    }, CancellationToken.None);

    private static (Control Shown, Func<Control> ShowsIt) Itself(Control control) => (control, () => control);
}
