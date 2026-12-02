using System.Diagnostics;
using System.Text;
using AppServices.Tests.Logging;
using Bennewitz.Ninja.AppServices.AvaloniaUI;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace AppServices.Tests.AvaloniaUI;

/// <summary>
/// The two extension points that replace the in-package log windows: <c>ConfigureLogger</c> for the
/// application log and <c>EventListener</c> for host-fed events.
/// </summary>
/// <remarks>
/// <para>
/// ⛔ They exist because severing the held-back windows from <c>AvaloniaDiagnostics</c> left a host
/// with no way to feed a viewer of its own — the first consumer's viewer would have shipped empty.
/// Neither names a window or a key; how a viewer is shown is the host's business.
/// </para>
/// <para>
/// ⚠ <c>AvaloniaDiagnostics</c> is a static, configure-once bootstrap, so every test starts from
/// <c>ResetForTests</c> and puts the global <see cref="Log.Logger"/> back afterwards. This assembly
/// runs serially (see Parallelization.cs), which is what makes that safe.
/// </para>
/// </remarks>
public sealed class AvaloniaDiagnosticsHookTests : IDisposable
{
    private readonly ILogger _originalLogger = Log.Logger;
    private readonly string _logs =
        Path.Combine(Path.GetTempPath(), "bb-appservices-hooks-" + Guid.NewGuid().ToString("N"));

    public AvaloniaDiagnosticsHookTests() => AvaloniaDiagnostics.ResetForTests();

    public void Dispose()
    {
        Log.Logger = _originalLogger;
        AvaloniaDiagnostics.ResetForTests();
        try
        {
            Directory.Delete(_logs, recursive: true);
        }
        catch
        {
            // best-effort
        }
    }

    [Fact]
    public void A_sink_attached_through_ConfigureLogger_receives_the_application_log()
    {
        CollectingSink sink = new();
        AvaloniaDiagnostics.ConfigureLogging(Options(configure: c => c.WriteTo.Sink(sink)));

        Log.Information("[Host.Hello] who={Who}", "hook");

        LogEvent logged = Assert.Single(sink.Events);
        Assert.Equal("[Host.Hello] who={Who}", logged.MessageTemplate.Text);
    }

    [Fact]
    public void ConfigureLogger_extends_the_pipeline_rather_than_replacing_it()
    {
        // The built-in file sink must still receive events when the host adds its own; a hook that
        // silently displaced the file would lose the one log that survives a crash.
        CollectingSink sink = new();
        AvaloniaDiagnostics.ConfigureLogging(Options(configure: c => c.WriteTo.Sink(sink)));

        Log.Information("[Host.Line] sinks=both");

        Assert.Single(sink.Events);
        Assert.NotNull(AvaloniaDiagnostics.CurrentLogFilePath);
    }

    [Fact]
    public void ConfigureLogger_can_lower_one_source_below_MinimumLevel()
    {
        // A minimum per source needs no option of this package's own: Serilog's override, applied
        // here, lets one category through at Debug while the rest of the log keeps Information, and
        // the file records each line at the level it was logged at. A library's interaction lines at
        // Debug, in an app whose log keeps Information, are the case that asked.
        AvaloniaDiagnostics.ConfigureLogging(Options(configure: c =>
            c.MinimumLevel.Override("Host.Interaction", LogEventLevel.Debug)));

        Log.Information("[Host.Line] source=app");
        Log.ForContext(Constants.SourceContextPropertyName, "Host.Interaction").Debug("[Host.Interaction] action=click");
        Log.ForContext(Constants.SourceContextPropertyName, "Host.Other").Debug("[Host.Other] action=click");
        Log.Debug("[Host.Debug] source=app");

        string? path = AvaloniaDiagnostics.CurrentLogFilePath;
        AvaloniaDiagnostics.ResetForTests(); // disposes the file sink, which flushes it
        Assert.NotNull(path);
        string written = File.ReadAllText(path);

        Assert.Contains("[INF] [Host.Line] source=app", written);
        Assert.Contains("[DBG] [Host.Interaction] action=click", written);
        Assert.DoesNotContain("[Host.Other]", written);
        Assert.DoesNotContain("[Host.Debug]", written);
    }

    [Fact]
    public void The_Trace_sink_writes_a_value_quoted_by_hand_with_one_pair_of_quotes_as_the_rolling_file_does()
    {
        // plans/00009, decision 7: Serilog.Sinks.Trace 4.0.0's default renders {Message}, which quotes a string
        // itself, so the package gives the sink a template that renders {Message:lj}, as the rolling file's.
        RecordingListener listener = new();
        Trace.Listeners.Add(listener);
        try
        {
            AvaloniaDiagnostics.ConfigureLogging(Options(trace: true));
            Log.Warning("[Dialog.Copy] reason=clipboardFailed path=\"{Path}\"", @"C:\logs\a b.txt");
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }

        string line = Assert.Single(listener.Lines(), each => each.Contains("[Dialog.Copy]", StringComparison.Ordinal));
        Assert.EndsWith(@"[Warning] [Dialog.Copy] reason=clipboardFailed path=""C:\logs\a b.txt""", line, StringComparison.Ordinal);
        Assert.Equal(AvaloniaDiagnostics.TraceOutputTemplate.Replace("{Message:lj}", "{Message}", StringComparison.Ordinal),
            TraceDefaultOutputTemplate());
    }

    [Fact]
    public void The_listener_receives_every_enqueued_event_even_without_the_event_file()
    {
        List<string> seen = [];
        AvaloniaDiagnostics.ConfigureLogging(Options(listener: seen.Add));

        AvaloniaDiagnostics.EnqueueEvent("one");
        AvaloniaDiagnostics.EnqueueEvent("two");

        Assert.Equal(["one", "two"], seen);
    }

    [Fact]
    public void A_throwing_listener_does_not_escape_EnqueueEvent()
    {
        AvaloniaDiagnostics.ConfigureLogging(
            Options(listener: _ => throw new InvalidOperationException("the listener's own bug")));

        Assert.Null(Record.Exception(() => AvaloniaDiagnostics.EnqueueEvent("still fine")));
    }

    [Fact]
    public void Without_a_listener_EnqueueEvent_is_a_quiet_no_op()
    {
        AvaloniaDiagnostics.ConfigureLogging(Options());

        Assert.Null(Record.Exception(() => AvaloniaDiagnostics.EnqueueEvent("nobody is listening")));
    }

    [Fact]
    public void The_event_file_quotes_the_host_s_text_in_an_Avalonia_Event_line_and_the_listener_gets_it_as_it_came()
    {
        // The host's text is the value of a line in the family's form (the maintainer's choice of 2026-11-30),
        // quoted by hand, so the file's {Message:lj} writes it with one pair of quotes; the listener is the
        // host's own view, and gets the text as it was passed.
        const string text = @"14:02:11.481  [scope=User]  C:\logs\a b.json  - external change";
        List<string> seen = [];
        AvaloniaDiagnostics.ConfigureLogging(Options(listener: seen.Add, eventFile: true));

        AvaloniaDiagnostics.EnqueueEvent(text);

        string? path = AvaloniaDiagnostics.CurrentEventLogFilePath;
        AvaloniaDiagnostics.ResetForTests(); // disposes the event file's sink, which flushes it
        Assert.NotNull(path);
        string line = Assert.Single(File.ReadAllLines(path));
        Assert.EndsWith("[INF] " + PackageLogLines.AvaloniaEvent.Replace("{Text}", text, StringComparison.Ordinal),
            line, StringComparison.Ordinal);
        Assert.Equal([text], seen);
    }

    private AvaloniaDiagnosticsOptions Options(
        Action<LoggerConfiguration>? configure = null,
        Action<string>? listener = null,
        bool trace = false,
        bool eventFile = false) =>
        new()
        {
            AppName = "hook-tests",
            LogsDirectory = _logs,
            EnableTraceSink = trace,
            EnableEventLogFile = eventFile,
            // Avalonia's logger sink is process-wide and not the subject here.
            BridgeAvaloniaLogger = false,
            ConfigureLogger = configure,
            EventListener = listener,
        };

    /// <summary>
    /// The output template Serilog.Sinks.Trace gives its sink by default, read from the pinned package, so
    /// that the package's own differs from it in the message alone.
    /// </summary>
    private static string TraceDefaultOutputTemplate() =>
        (string)typeof(TraceLoggerConfigurationExtensions)
            .GetMethods()
            .Single(method => method.Name == nameof(TraceLoggerConfigurationExtensions.Trace)
                              && method.GetParameters().Any(parameter => parameter.Name == "outputTemplate"))
            .GetParameters()
            .Single(parameter => parameter.Name == "outputTemplate")
            .DefaultValue!;

    private sealed class CollectingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }

    /// <summary>Keeps everything written to <see cref="Trace"/> while it is listening.</summary>
    private sealed class RecordingListener : TraceListener
    {
        private readonly StringBuilder _written = new();

        public string[] Lines() => _written.ToString().Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        public override void Write(string? message) => _written.Append(message);

        public override void WriteLine(string? message) => _written.Append(message).Append('\n');
    }
}
