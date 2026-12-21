using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.Threading;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Behaviors;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;
using Pointer = Avalonia.Input.Pointer;

namespace Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Tests.Logging;

/// <summary>
/// Each line the package writes, as Avalonia's logger is given it: one Warning, in the family's form, whose values are text
/// (<c>plans/00010</c>, decision 11).
/// </summary>
/// <remarks>
/// <para>
/// The package's tier forbids a logger of its own, so Avalonia's is its one way out, and CodeQuality's <c>BNCQ1012</c>, which
/// holds the other packages' templates to the form as they are built, reads no call to it. So each line is made to be written
/// here, and <see cref="Every_call_to_Avalonia_s_logger_in_the_package_writes_one_of_these_lines"/> finds one that is not.
/// </para>
/// <para>
/// The sink, the host's words and the opener of links are the process's, and <see cref="Dispose"/> puts each back.
/// </para>
/// </remarks>
public sealed partial class LogLineTests : IDisposable
{
    private const string Strings = "[Editor.Strings] key={Key} reason={Reason}";
    private const string LinkFailed = "[Editor.LinkFailed] reason={Reason}";
    private const string CopyFailed = "[Editor.CopyFailed] reason={Reason}";

    /// <summary>What makes the package write a line, the type of the control it is written for, its template and its values.</summary>
    private static readonly Dictionary<string, (Action Write, Type? For, string Template, object?[] Values)> Lines = new(StringComparer.Ordinal)
    {
        ["a word the host's resolver throws for"] =
            (() => ReadAWord(static _ => throw Failure<InvalidOperationException>()), null, Strings, ["TipOpenLink", "threw"]),
        ["a word it gives null for"] = (() => ReadAWord(static _ => null!), null, Strings, ["TipOpenLink", "gaveNull"]),
        ["a word it gives blank text for"] = (() => ReadAWord(static _ => " "), null, Strings, ["TipOpenLink", "gaveBlank"]),
        ["a word whose text has no place for the address"] = (() => ReadAWord(static _ => "Open {1}"), null, Strings, ["TipOpenLink", "badPlaceholder"]),
        ["a link whose opener throws"] = (PressALink, typeof(LinkifiedTextBlock), LinkFailed, ["InvalidOperationException"]),
        ["a cell whose text cannot be read"] = (CopyACellThatCannotBeRead, typeof(DataGrid), CopyFailed, ["InvalidOperationException"]),
        ["a clipboard that refuses the text"] = (CopyToAClipboardThatRefuses, typeof(DataGrid), CopyFailed, ["TimeoutException"]),
    };

    private readonly ILogSink? _sink = Logger.Sink;

    public LogLineTests()
    {
        WrapperStrings.ResetForTesting();
        LinkifiedTextBlock.ResetForTests();
    }

    public static TheoryData<string> Causes => [.. Lines.Keys];

    private static HeadlessUnitTestSession Session =>
        HeadlessUnitTestSession.GetOrStartForAssembly(Assembly.GetExecutingAssembly());

    public void Dispose()
    {
        Logger.Sink = _sink;
        WrapperStrings.ResetForTesting();
        LinkifiedTextBlock.ResetForTests();
    }

    /// <summary>
    /// Each cause writes one line, a Warning in the family's form that says what failed and nothing of a message, and no
    /// other at Warning or above, whatever it says.
    /// </summary>
    [Theory]
    [MemberData(nameof(Causes))]
    public Task Each_cause_writes_one_Warning_in_the_family_s_form(string cause) => Session.Dispatch(() =>
    {
        Palette.UseWithAGrid(Application.Current!, HostTheme.Semi);
        (Action write, Type? writtenFor, string template, object?[] values) = Lines[cause];
        CapturingSink sink = new();
        Logger.Sink = sink;

        write();

        CapturingSink.Line line = Assert.Single(sink.Lines(), static written => written.Level >= LogEventLevel.Warning);
        Assert.Equal((LogEventLevel.Warning, LogArea.Control, template), (line.Level, line.Area, line.Template));
        Assert.Equal(writtenFor, line.Source?.GetType());
        Assert.Equal(values, line.Values);
        LogLineForm.Holds(line.Level, line.Template, line.Values);
    }, CancellationToken.None);

    /// <summary>
    /// The package's sources call Avalonia's logger to write these lines and for nothing else: each call hands over a constant
    /// whose text is the template of a line above, and no two calls hand over the same. They name none of the framework's own
    /// ways to write a line, <c>Trace</c>, <c>Debug</c> and <c>Console</c>, nor a type whose name begins with one of the first
    /// two.
    /// </summary>
    /// <remarks>
    /// It reads templates, not values: what a second caller of the method that holds a call would have it write is that
    /// caller's to be given a row for.
    /// </remarks>
    [Fact]
    public void Every_call_to_Avalonia_s_logger_in_the_package_writes_one_of_these_lines()
    {
        Dictionary<string, string> constants = new(StringComparer.Ordinal)
        {
            [nameof(CopyValue.CopyFailedLine)] = CopyValue.CopyFailedLine,
            [nameof(LinkifiedTextBlock.LinkFailedLine)] = LinkifiedTextBlock.LinkFailedLine,
            [nameof(EditorsStyles.FallbackLine)] = EditorsStyles.FallbackLine,
        };
        string[] sources = [.. PackageSources.CSharp().Select(static source => source.Text)];
        string[] handed = [.. sources.SelectMany(static text => Call().Matches(text)).Select(static call => call.Groups["line"].Value)];

        // Every mention of the logger is one of those calls, so that one in another form is not passed over, a using
        // static's among them, and so is every mention of the others, of which there is none. A comment that names one
        // fails this too.
        Assert.Equal(6, Mention().Count("Logger Trace TraceSource Debug Debugger Console"));
        Assert.Equal(sources.Sum(static text => Mention().Count(text)), handed.Length);
        Assert.Equal(Lines.Values.Select(static line => line.Template).Distinct().Order(StringComparer.Ordinal),
            handed.Select(name => constants.GetValueOrDefault(name, $"no constant this test knows: {name}")).Order(StringComparer.Ordinal));
    }

    /// <summary>The sink these tests read gives each line it was handed, whole and in order.</summary>
    [Fact]
    public void The_sink_gives_every_line_it_was_handed()
    {
        CapturingSink sink = new();
        sink.Log(LogEventLevel.Debug, LogArea.Layout, null, "first");
        sink.Log(LogEventLevel.Error, LogArea.Control, this, "second {Value}", 2);

        Assert.Collection(sink.Lines(),
            line => Assert.Equal((LogEventLevel.Debug, LogArea.Layout, null, "first", 0), (line.Level, line.Area, line.Source, line.Template, line.Values.Length)),
            line =>
            {
                Assert.Equal((LogEventLevel.Error, LogArea.Control, this, "second {Value}"), (line.Level, line.Area, line.Source, line.Template));
                Assert.Equal([2], line.Values);
            });
    }

    // -----------------------------------------------------------------------
    // What makes the package write each
    // -----------------------------------------------------------------------

    /// <summary>What a cause throws: an exception with a message, and with another inside it, neither of which a line may say.</summary>
    private static T Failure<T>() where T : Exception =>
        (T)Activator.CreateInstance(typeof(T), "what failed, in words", new FormatException("why, in words"))!;

    /// <summary>Reads a word that has a place for an address, under a host's resolver that fails for it.</summary>
    private static void ReadAWord(Func<string, string> resolver)
    {
        WrapperStrings.Resolver = resolver;
        Assert.Equal("Open https://example.com", WrapperStrings.TipOpenLinkFor("https://example.com"));
    }

    /// <summary>Presses a description's link whose opener throws.</summary>
    private static void PressALink()
    {
        LinkifiedTextBlock.OpenLink = static (_, _) => throw Failure<InvalidOperationException>();
        LinkifiedTextBlock text = new() { SourceText = "See https://example.com" };
        ShownContent.WhileShown([text], window => DescriptionLinks.Press(window, Assert.Single(DescriptionLinks.In(text)), Pressing.Invoke));
    }

    /// <summary>Copies a cell whose text can be read, in a window whose clipboard takes nothing.</summary>
    /// <remarks>Its two presses are raised here, since the headless platform's pointer refuses such a window.</remarks>
    private static void CopyToAClipboardThatRefuses()
    {
        TextBlock shown = new() { Text = "one" };
        DataGrid grid = GridShowing(shown);
        Window window = ServingPlatform.NewWindow(DispatchProxy.Create<IClipboard, RefusingClipboard>());
        window.Content = grid;
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            Pointer mouse = new(Pointer.GetNextFreeId(), PointerType.Mouse, isPrimary: true);
            PointerPointProperties right = new(RawInputModifiers.RightMouseButton, PointerUpdateKind.RightButtonPressed);
            shown.RaiseEvent(new PointerPressedEventArgs(shown, mouse, window, default, 0, right, KeyModifiers.None));
            ContextMenu menu = Assert.IsType<ContextMenu>(grid.ContextMenu);
            Assert.IsType<MenuItem>(Assert.Single(menu.Items)).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>Copies a cell that shows no text, and whose content throws when it is asked for its own.</summary>
    private static void CopyACellThatCannotBeRead()
    {
        Unreadable shown = new() { Background = Brushes.White };
        DataGrid grid = GridShowing(shown);
        ShownContent.WhileShown([grid], window =>
        {
            Press(shown, MouseButton.Right);
            ContextMenu menu = Assert.IsType<ContextMenu>(grid.ContextMenu);
            Assert.True(menu.IsOpen, "No menu opened over the cell.");
            Press(Assert.IsType<MenuItem>(Assert.Single(menu.Items)), MouseButton.Left);
            Assert.False(menu.IsOpen, "The menu stayed open, so its item was not pressed.");

            void Press(Control control, MouseButton button)
            {
                Point centre = DescriptionLinks.CentreOf(window, control);
                window.MouseMove(centre, RawInputModifiers.None);
                window.MouseDown(centre, button, RawInputModifiers.None);
                window.MouseUp(centre, button, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
            }
        });
    }

    /// <summary>A grid of one cell, which shows <paramref name="shown"/>, with the item that copies it in its menu.</summary>
    private static DataGrid GridShowing(Control shown)
    {
        DataGrid grid = new()
        {
            Width = 200, Height = 100, AutoGenerateColumns = false, ItemsSource = (string[])["one"],
            Columns = { new DataGridTemplateColumn { Header = "Text", CellTemplate = new FuncDataTemplate<string>((_, _) => shown) } },
        };
        CopyValue.SetIsEnabled(grid, true);
        return grid;
    }

    [GeneratedRegex(@"\b(?:Logger|Trace\w*|Debug\w*|Console)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Mention();

    [GeneratedRegex(@"\bLogger\.TryGet\(LogEventLevel\.Warning, LogArea\.Control\)\?\s*\.Log\(\w+, (?<line>\w+), ", RegexOptions.CultureInvariant)]
    private static partial Regex Call();

    /// <summary>A cell's content that shows no text, and throws when it is asked for its own.</summary>
    private sealed class Unreadable : Border
    {
        public override string ToString() => throw Failure<InvalidOperationException>();
    }

    /// <summary>
    /// A clipboard that takes nothing, as one another program holds open does: what it is handed gives a task that has
    /// failed, which only who waits for it learns.
    /// </summary>
    /// <remarks>
    /// A proxy, since Avalonia lets no other assembly's class implement <see cref="IClipboard"/>. ⚠ Not sealed and no less
    /// visible than this: <see cref="DispatchProxy"/> derives the proxy from it.
    /// </remarks>
    internal class RefusingClipboard : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            targetMethod?.Name == nameof(IClipboard.SetDataAsync)
                ? Task.FromException(Failure<TimeoutException>())
                : throw new NotSupportedException($"A copy calls {targetMethod?.Name}, which this clipboard does not answer.");
    }
}
