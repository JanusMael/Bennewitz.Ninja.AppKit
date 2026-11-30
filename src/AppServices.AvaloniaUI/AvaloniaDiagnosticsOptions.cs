using Bennewitz.Ninja.AppServices.Logging;
using Serilog;
using Serilog.Events;

namespace Bennewitz.Ninja.AppServices.AvaloniaUI;

/// <summary>
/// Configuration for the one-line <see cref="AvaloniaDiagnostics"/> bootstrap.
/// Every property has a safe default — the minimum required input is
/// <see cref="AppName"/>. Pass instances to
/// <see cref="AvaloniaDiagnostics.ConfigureLogging"/>.
/// </summary>
/// <remarks>
/// <para>
/// The default pipeline wires up:
/// </para>
/// <list type="bullet">
///   <item>A <see cref="BucketedRollingFileSink"/> writing to
///         <see cref="LogsDirectory"/>.</item>
///   <item><c>Serilog.Sinks.Trace</c> so the debugger Output window keeps working.</item>
///   <item>A <see cref="SerilogAvaloniaSink"/> bridging Avalonia's internal
///         logger into the same pipeline (controlled by
///         <see cref="BridgeAvaloniaLogger"/> and <see cref="MutedAvaloniaAreas"/>).</item>
/// </list>
/// </remarks>
public sealed class AvaloniaDiagnosticsOptions
{
    /// <summary>
    /// Application name used in crash-dialog titles. Required — there is no
    /// sensible default, and every consumer needs a distinct value to avoid
    /// confusing dialogs.
    /// </summary>
    public required string AppName { get; init; }

    /// <summary>
    /// Directory where log files are written. Required. The directory is
    /// created on bootstrap if it does not already exist. Callers typically
    /// use a per-user OS-conventional location (LOCALAPPDATA / Library/Logs /
    /// XDG_STATE_HOME).
    /// </summary>
    public required string LogsDirectory { get; init; }

    /// <summary>
    /// Minimum Serilog level. Defaults to
    /// <see cref="LogEventLevel.Information"/>. Set lower for verbose
    /// diagnostic captures; set higher to reduce log volume in production.
    /// A source that needs a minimum of its own gets it through <see cref="ConfigureLogger"/>.
    /// </summary>
    public LogEventLevel MinimumLevel { get; init; } = LogEventLevel.Information;

    /// <summary>
    /// Rolling-bucket size (must be a whole number of hours that divides 24 —
    /// 1, 2, 3, 4, 6, 8, 12, 24). Defaults to
    /// <see cref="BucketedRollingFileSink.DefaultBucketSize"/> (8 hours).
    /// </summary>
    public TimeSpan BucketSize { get; init; } = BucketedRollingFileSink.DefaultBucketSize;

    /// <summary>
    /// How long old log files are retained. Defaults to
    /// <see cref="BucketedRollingFileSink.DefaultRetention"/> (3 days).
    /// </summary>
    public TimeSpan Retention { get; init; } = BucketedRollingFileSink.DefaultRetention;

    /// <summary>
    /// Filename prefix for rolling log files. Must not contain <c>-</c>,
    /// whitespace, or path separators. Defaults to
    /// <see cref="BucketedRollingFileSink.DefaultFileNamePrefix"/> (<c>"app"</c>).
    /// </summary>
    public string FileNamePrefix { get; init; } = BucketedRollingFileSink.DefaultFileNamePrefix;

    /// <summary>
    /// Include a <c>Serilog.Sinks.Trace</c> sink in the pipeline so log events
    /// are visible in the debugger's Output window. Defaults to <c>true</c>.
    /// </summary>
    public bool EnableTraceSink { get; init; } = true;

    /// <summary>
    /// Extends the application log pipeline <see cref="AvaloniaDiagnostics.ConfigureLogging"/>
    /// builds: add sinks, enrichers or filters of your own. Called once, after the built-in sinks are
    /// attached and before the logger is created. Defaults to <see langword="null"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>The extension point for any in-app view of the log</b> — a live log window, a status
    /// strip, a crash reporter. This package ships no such window and binds no key: a host that
    /// wants a viewer attaches its sink here and decides for itself how the viewer is shown.
    /// </para>
    /// <para>
    /// A minimum per source is set here too: <c>c =&gt; c.MinimumLevel.Override(source, level)</c>
    /// gives one source a minimum above or below <see cref="MinimumLevel"/>, and the file records each
    /// line at the level it was logged at. The source is the logger's <c>SourceContext</c>: the type's
    /// full name for <c>ForContext&lt;T&gt;()</c>, or the category name of a logger bridged from
    /// Microsoft.Extensions.Logging by Serilog.Extensions.Logging.
    /// </para>
    /// <para>
    /// ⚠ Runs inside <c>ConfigureLogging</c>, which runs before any logging exists, so an exception
    /// thrown here propagates to the caller instead of being logged. That is deliberate: a broken
    /// log pipeline is a start-up misconfiguration, not something to discover later.
    /// </para>
    /// </remarks>
    public Action<LoggerConfiguration>? ConfigureLogger { get; init; }

    /// <summary>
    /// Receives every line passed to <see cref="AvaloniaDiagnostics.EnqueueEvent"/>, whether or not
    /// <see cref="EnableEventLogFile"/> is set. Defaults to <see langword="null"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The live half of host-fed events, as <see cref="EnableEventLogFile"/> is the durable half:
    /// attach a view here to watch events as they happen. Like <see cref="ConfigureLogger"/>, it
    /// names no window and no key; how the view is shown is the host's business.
    /// </para>
    /// <para>
    /// ⚠ Called synchronously on whichever thread enqueued, possibly several at once, so it must be
    /// thread-safe and must not block. Anything it throws is swallowed: enqueuing an event is a
    /// diagnostic side channel, and a listener's bug must not break the code path that reported it.
    /// </para>
    /// </remarks>
    public Action<string>? EventListener { get; init; }

    /// <summary>
    /// Also persist host-fed events (<see cref="AvaloniaDiagnostics.EnqueueEvent"/>) to their own
    /// rolling file, separate from the main application log. Defaults to <c>false</c> (opt-in).
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>A separate FILE, not a separate level.</b> The event stream is deliberately outside
    /// the Serilog pipeline so host-domain chatter does not pollute the app log. A live-only view
    /// makes a question like "did the file watcher fire while I was editing?" unanswerable after the
    /// fact, and impossible to hand to anyone else. <see cref="EventListener"/> is the live half.
    /// </para>
    /// <para>
    /// ⚠ Nothing is written unless the host enqueues.
    /// </para>
    /// <para>
    /// Each event is written as the value of a line in the family's form,
    /// <c>[Avalonia.Event] text="…"</c>, after the file's timestamp and level; the
    /// <see cref="EventListener"/> gets the text as it was passed.
    /// </para>
    /// </remarks>
    public bool EnableEventLogFile { get; init; }

    /// <summary>
    /// File-name prefix for the <see cref="EnableEventLogFile"/> file. Defaults to
    /// <c>"events"</c>, so it sorts beside the main log rather than mixing with it.
    /// </summary>
    /// <remarks>
    /// MUST NOT CONTAIN A HYPHEN. The file name is <c>{prefix}-{yyyyMMdd}-{HH}.txt</c> and the
    /// hyphen is the field separator the retention sweep parses back, so
    /// <c>BucketedRollingFileSink</c> throws on one. That throw comes out of
    /// <c>ConfigureLogging</c>, which runs BEFORE any logging exists - so the app exits with no
    /// window and no log line anywhere. Measured the hard way with the prefix "config-events".
    /// </remarks>
    public string? EventLogFileNamePrefix { get; init; }

    /// <summary>
    /// Bridge Avalonia's internal logger (<c>Avalonia.Logging.Logger.Sink</c>)
    /// into Serilog so binding errors, layout warnings, etc. reach the same
    /// sinks. Defaults to <c>true</c>. Incompatible with
    /// <c>AppBuilder.LogToTrace()</c> — do not enable both, or Avalonia events
    /// will be double-emitted to Trace.
    /// </summary>
    public bool BridgeAvaloniaLogger { get; init; } = true;

    /// <summary>
    /// Avalonia logging areas whose below-<see cref="LogEventLevel.Warning"/>
    /// events are suppressed before reaching Serilog. Defaults to
    /// <see cref="SerilogAvaloniaSink.DefaultMutedAreas"/>
    /// (<c>Layout</c>, <c>Property</c>, <c>Visual</c>) — these saturate the
    /// log under normal UI activity. Pass an empty collection to disable
    /// muting entirely.
    /// </summary>
    public IReadOnlyCollection<string>? MutedAvaloniaAreas { get; init; }

    /// <summary>
    /// Install the attached-property class handler that logs every
    /// <see cref="global::Avalonia.Controls.DataValidationErrors.ErrorsProperty"/>
    /// change (catches binding coercion errors that bypass
    /// <see cref="global::Avalonia.Data.Core.Plugins.IDataValidationPlugin"/>).
    /// Defaults to <c>true</c>. Must be called after Avalonia framework init —
    /// handled by <see cref="AvaloniaDiagnostics.InstallAvaloniaHooks"/>.
    /// </summary>
    public bool EnableBindingValidationLogger { get; init; } = true;

    /// <summary>
    /// Installs, from <see cref="AvaloniaDiagnostics.InstallAvaloniaHooks"/>, a handler for every
    /// exception a job on the UI thread lets escape, so that it is logged, and shown, instead of ending
    /// the process. Defaults to <see langword="true"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The handler marks every exception handled, and the app keeps running. One that
    /// <see cref="IsBenignException"/> calls benign is logged at Debug and shows nothing. Any other is
    /// logged at Error and shown in a <see cref="Dialogs.FatalErrorDialog"/> titled with
    /// <see cref="AppName"/>, one dialog at a time: another exception while that dialog is open is
    /// logged and not shown then. An exception with the type, message and throw site of one already
    /// reported is a repeat: it is counted rather than logged, and no failure is shown twice; one first
    /// seen while another dialog was open is shown at its first repeat once that dialog has closed. A
    /// line gives a failure's count when the dialog shown for it closes and when the <c>FlushLog</c> of
    /// <see cref="AvaloniaDiagnostics.EntryPointOptions"/> runs at exit. An exception that a handler
    /// subscribed before this one has already handled is left alone.
    /// </para>
    /// <para>
    /// Avalonia raises every exception the UI thread lets escape a second time, later, as a task
    /// exception nobody observed. While this, <see cref="ShowUnobservedTaskExceptions"/> or
    /// <see cref="FailOnUnobservedTaskExceptions"/> is set, the handler is subscribed and remembers each
    /// exception, whoever handles it, and those options neither log, show, count nor write on stderr that
    /// second report. With this false the handler handles nothing, and with all three false nothing is
    /// installed.
    /// </para>
    /// <para>
    /// ⚠ <b>An app with a UI-thread handler of its own</b>, subscribed after <c>InstallAvaloniaHooks</c>,
    /// runs both, this one first. Until the app moves its classifier into <see cref="IsBenignException"/>
    /// and deletes its handler, what it calls benign is logged at Error and shown, and a real failure
    /// shows two dialogs. Subscribing its handler before <c>InstallAvaloniaHooks</c>, or setting this to
    /// <see langword="false"/>, avoids that as well.
    /// </para>
    /// <para>
    /// Set it to <see langword="false"/>, too, wherever an exception on the UI thread must still end the
    /// process: a smoke run that proves a build by its exit code, for one, which also sets
    /// <see cref="ShowUnobservedTaskExceptions"/> to <see langword="false"/> and
    /// <see cref="FailOnUnobservedTaskExceptions"/> to <see langword="true"/>.
    /// </para>
    /// </remarks>
    public bool HandleUiThreadExceptions { get; init; } = true;

    /// <summary>
    /// Shows a task exception nobody observed in a <see cref="Dialogs.FatalErrorDialog"/>, as the
    /// UI-thread handler shows a failure on the UI thread, unless it is benign. Read by the options
    /// <see cref="AvaloniaDiagnostics.EntryPointOptions"/> returns, when an exception arrives. Defaults to
    /// <see langword="true"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// With it set, those options' callback logs such an exception at Error and shows it through the
    /// UI-thread handler's gate and repeat counting: one dialog at a time, and one for each failure,
    /// whether it came on the UI thread or as a task exception nobody observed; a repeat is counted,
    /// never logged in full again. The failure is the exception the task failed with, when it failed with
    /// exactly one. The dialog opens on the UI thread, through the dispatcher
    /// <see cref="AvaloniaDiagnostics.InstallAvaloniaHooks"/> recorded; before that has run, and once the
    /// app has shut down, the exception is logged and not shown. With it unset, the exception is logged at
    /// Warning and not shown. Either way, a benign one is logged at Debug and shows nothing, and the
    /// exception still reaches stderr unless it is benign.
    /// </para>
    /// <para>
    /// On this path an exception that is nothing but cancellations, <see cref="OperationCanceledException"/>
    /// and <see cref="TaskCanceledException"/>, is benign, whatever this says: when a garbage collection
    /// finds it, it is abandoned work, not a failure anyone can act on. One beside a real failure is not.
    /// </para>
    /// <para>
    /// It is separate from <see cref="HandleUiThreadExceptions"/>, which decides whether an exception on
    /// the UI thread ends the process, and from <see cref="FailOnUnobservedTaskExceptions"/>, which decides
    /// whether an unobserved one changes the exit code: this decides only whether an unobserved one is
    /// shown, and an unobserved one never ends the process. Set it to <see langword="false"/> where no
    /// dialog may open, as in a smoke run that proves a build by its exit code, and in an app that shows a
    /// dialog of its own for these exceptions, which would otherwise show two.
    /// </para>
    /// </remarks>
    public bool ShowUnobservedTaskExceptions { get; init; } = true;

    /// <summary>
    /// Makes a run that would exit with 0 exit with 1 when a task exception nobody observed, not benign, was
    /// reported during it: for a smoke run, which proves a build by its exit code. Defaults to
    /// <see langword="false"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The options <see cref="AvaloniaDiagnostics.EntryPointOptions"/> returns count, from the start of the
    /// run, every task exception nobody observed that their callback finds not benign, whatever
    /// <see cref="ShowUnobservedTaskExceptions"/> says; Avalonia's second report of an exception the UI
    /// thread let escape is not counted, whoever handled it, since this subscribes the UI-thread handler,
    /// which remembers each one, even with the other two switches off. With this set,
    /// <see cref="AvaloniaDiagnostics.InstallAvaloniaHooks"/> subscribes to the application lifetime's
    /// <c>Exit</c>. There a full collection runs, two rounds of
    /// <see cref="GC.Collect()"/> and <see cref="GC.WaitForPendingFinalizers"/>, so that a task that failed
    /// and that nothing references any longer is reported before the run ends. Then, when the count is
    /// above zero and the exit code is 0, the code becomes 1, and a line at Error gives the count. A code
    /// the app set itself is kept: only 0 becomes 1. Each exception counted is on stderr already, as the
    /// entry point wrote it when it arrived.
    /// </para>
    /// <para>
    /// A lifetime that raises no <c>Exit</c>, one that is not an
    /// <see cref="global::Avalonia.Controls.ApplicationLifetimes.IControlledApplicationLifetime"/> such as a
    /// single view's, gets a Warning in the log at install, and the exit code is left alone.
    /// </para>
    /// <para>
    /// ⚠ <b>What it cannot catch.</b> A task still running at exit, or still referenced, is not collected, so
    /// its exception is not caught; nor is one reported after the check, while the process ends. A run that
    /// an exception ends exits with 1 already. The collection adds a pause at exit, as long as a full
    /// collection of the app's heap takes. With <see cref="ShowUnobservedTaskExceptions"/> on as well, a
    /// failure that collection finds is logged at Error and not shown, since the dispatcher is shutting
    /// down.
    /// </para>
    /// <para>
    /// ⚠ <b>The filter must never wait on the UI thread.</b> <see cref="IsBenignException"/> runs on the
    /// finalizer thread while the UI thread waits for that collection to end, so a filter that waited on the
    /// UI thread would hang the exit.
    /// </para>
    /// <para>
    /// A smoke run sets it beside the other two: <c>HandleUiThreadExceptions = !smoke</c>,
    /// <c>ShowUnobservedTaskExceptions = !smoke</c> and <c>FailOnUnobservedTaskExceptions = smoke</c>.
    /// </para>
    /// </remarks>
    public bool FailOnUnobservedTaskExceptions { get; init; }

    /// <summary>
    /// Marks the exceptions the host knows to be harmless, such as the Linux D-Bus portal ones, so that
    /// they are logged at Debug and never shown. Read by the UI-thread handler
    /// (<see cref="HandleUiThreadExceptions"/>), and by the options
    /// <see cref="AvaloniaDiagnostics.EntryPointOptions"/> returns, which keep a benign task exception
    /// nobody observed off stderr and log it at Debug. Defaults to <see langword="null"/>: nothing is
    /// benign.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An <see cref="AggregateException"/> is benign when it flattens to at least one exception and the
    /// filter matches every one of them; the aggregate itself is never passed to the filter. A task
    /// exception nobody observed always arrives as an aggregate, so the filter is written for the
    /// exceptions inside it. A filter that throws counts as not benign, and its throw is logged beside
    /// the exception.
    /// </para>
    /// <para>
    /// The options also call a task exception nobody observed benign when it is nothing but
    /// cancellations (<see cref="ShowUnobservedTaskExceptions"/>), without asking this filter about them.
    /// The UI-thread handler asks this filter alone.
    /// </para>
    /// <para>
    /// ⚠ <b>It runs on whichever thread raised the exception</b>: the UI thread, or the finalizer thread
    /// for a task exception nobody observed. So it must be quick and thread-safe.
    /// </para>
    /// </remarks>
    public Func<Exception, bool>? IsBenignException { get; init; }
}