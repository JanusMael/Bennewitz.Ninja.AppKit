using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.Threading;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Behaviors;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Controls;
using Bennewitz.Ninja.ScopedEditors.AvaloniaUI.Themes;
using Bennewitz.Ninja.ScopedEditors.ViewModels.Localization;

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

    /// <summary>What makes the package write a line, the line's template, and its values.</summary>
    private static readonly Dictionary<string, (Action Write, string Template, object?[] Values)> Lines = new(StringComparer.Ordinal)
    {
        ["a word the host's resolver throws for"] = (() => ReadAWord(static _ => throw new InvalidOperationException("no words")), Strings, ["TipOpenLink", "threw"]),
        ["a word it gives null for"] = (() => ReadAWord(static _ => null!), Strings, ["TipOpenLink", "gaveNull"]),
        ["a word it gives blank text for"] = (() => ReadAWord(static _ => " "), Strings, ["TipOpenLink", "gaveBlank"]),
        ["a word whose text has no place for the address"] = (() => ReadAWord(static _ => "Open {1}"), Strings, ["TipOpenLink", "badPlaceholder"]),
        ["a link whose opener throws"] = (PressALink, LinkFailed, ["InvalidOperationException"]),
        ["a cell whose text cannot be read"] = (CopyACell, CopyFailed, ["InvalidOperationException"]),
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

    /// <summary>Each cause writes one line, a Warning in the family's form that says what failed and nothing of a message.</summary>
    [Theory]
    [MemberData(nameof(Causes))]
    public Task Each_cause_writes_one_Warning_in_the_family_s_form(string cause) => Session.Dispatch(() =>
    {
        Palette.UseWithAGrid(Application.Current!, HostTheme.Semi);
        (Action write, string template, object?[] values) = Lines[cause];
        CapturingSink sink = new();
        Logger.Sink = sink;

        write();

        CapturingSink.Line line = Assert.Single(sink.Lines("[Editor."));
        Assert.Equal((LogEventLevel.Warning, LogArea.Control, template), (line.Level, line.Area, line.Template));
        Assert.Equal(values, line.Values);
        LogLineForm.Holds(line.Level, line.Template, line.Values);
    }, CancellationToken.None);

    /// <summary>
    /// The package calls Avalonia's logger to write these lines and for nothing else: each call hands over a constant whose text
    /// is the template of a line above, and no line is written by two calls. It writes none past that logger, through
    /// <c>Trace</c>, <c>Debug</c> or <c>Console</c>.
    /// </summary>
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

        // Every mention of the logger, and of what else could write a line, is one of those calls, so that one in another
        // form is not passed over, a using static's among them. A comment that names one of the four fails this too.
        Assert.Equal(sources.Sum(static text => Mention().Count(text)), handed.Length);
        Assert.Equal(Lines.Values.Select(static line => line.Template).Distinct().Order(StringComparer.Ordinal),
            handed.Select(name => constants.GetValueOrDefault(name, $"no constant this test knows: {name}")).Order(StringComparer.Ordinal));
    }

    // -----------------------------------------------------------------------
    // What makes the package write each
    // -----------------------------------------------------------------------

    /// <summary>Reads a word that has a place for an address, under a host's resolver that fails for it.</summary>
    private static void ReadAWord(Func<string, string> resolver)
    {
        WrapperStrings.Resolver = resolver;
        Assert.Equal("Open https://example.com", WrapperStrings.TipOpenLinkFor("https://example.com"));
    }

    /// <summary>Presses a description's link whose opener throws.</summary>
    private static void PressALink()
    {
        LinkifiedTextBlock.OpenLink = static (_, _) => throw new InvalidOperationException("no browser is set");
        LinkifiedTextBlock text = new() { SourceText = "See https://example.com" };
        ShownContent.WhileShown([text], window => DescriptionLinks.Press(window, Assert.Single(DescriptionLinks.In(text)), Pressing.Invoke));
    }

    /// <summary>Copies a cell of a grid that shows no text, and whose content throws when it is asked for its own.</summary>
    private static void CopyACell()
    {
        Unreadable unreadable = new() { Background = Brushes.White };
        DataGrid grid = new()
        {
            Width = 200, Height = 100, AutoGenerateColumns = false, ItemsSource = (string[])["one"],
            Columns = { new DataGridTemplateColumn { Header = "Text", CellTemplate = new FuncDataTemplate<string>((_, _) => unreadable) } },
        };
        CopyValue.SetIsEnabled(grid, true);
        ShownContent.WhileShown([grid], window =>
        {
            Press(unreadable, MouseButton.Right);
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

    [GeneratedRegex(@"\b(?:Logger|Trace|Debug|Console)\b", RegexOptions.CultureInvariant)]
    private static partial Regex Mention();

    [GeneratedRegex(@"\bLogger\.TryGet\(LogEventLevel\.Warning, LogArea\.Control\)\?\s*\.Log\(\w+, (?<line>\w+), ", RegexOptions.CultureInvariant)]
    private static partial Regex Call();

    private sealed class Unreadable : Border
    {
        public override string ToString() => throw new InvalidOperationException("no text");
    }
}
