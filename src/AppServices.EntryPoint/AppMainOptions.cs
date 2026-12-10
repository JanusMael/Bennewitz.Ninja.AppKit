namespace Bennewitz.Ninja.AppServices.EntryPoint;

/// <summary>
/// What an app hands <see cref="AppMain"/> beside its work: its usage text, the callbacks that
/// connect the entry point to the app's own logging and dialogs, its filter for exceptions it
/// knows to be harmless, and the writers a run answers and reports on.
/// </summary>
/// <remarks>
/// <para>
/// ⭐ <b>Every callback is optional, and none is needed for the report.</b> The fatal report is
/// written before any callback runs, on <see cref="Error"/>, or for an exception on another thread on
/// the process's stderr, so a failure before logging is configured, or a logger that fails itself,
/// still leaves the report behind.
/// </para>
/// <para>
/// ⚠ <b>A callback that throws is reported and changes nothing else</b>: not the exit code, and not
/// the callbacks after it. Its report goes on <see cref="Error"/>, or on the process's stderr when a
/// process-wide event ran the callback.
/// </para>
/// <para>
/// ⭐ <b>A record, so one member changes with <c>with</c></b>: <c>defaults with { FlushLog = … }</c>
/// keeps every other member of <c>defaults</c>. Two options are equal when all their members are.
/// </para>
/// </remarks>
public sealed record AppMainOptions
{
    /// <summary>
    /// The usage text a console app prints on <see cref="Error"/>, after a <see cref="UsageException"/>'s
    /// message, before exiting 2. Ignored by the web and desktop kinds, which own no command line.
    /// </summary>
    public string? Usage { get; init; }

    /// <summary>
    /// Writes the entry point's two lines to the app's log, at Information: <c>[App.Start]</c> just
    /// before the work runs, and <c>[App.Exit]</c> once the run's exit code is known, before
    /// <see cref="FlushLog"/>; once each per run. A run that answers <c>--version</c> writes neither.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>A logger's method, passed as it is</b>: <c>Log.Information</c> in a Serilog app,
    /// <c>logger.LogInformation</c> in one with an <c>ILogger</c> (<see cref="LogLineWriter"/>).
    /// </para>
    /// <para>
    /// The start line is <c>[App.Start] app="{App}" version={Version} pid={Pid}</c>: the program
    /// assembly's name, as the reports name it, quoted, since a project file named with a space
    /// gives it one; its <c>PublicVersion</c>, as <c>--version</c> prints it, or <c>unknown</c>; and the
    /// process's id. The exit line says how the run ended, then <c>elapsedMs</c>, the whole milliseconds
    /// since it started, a <see cref="long"/>:
    /// </para>
    /// <list type="bullet">
    /// <item><description><c>[App.Exit] code={Code} elapsedMs={ElapsedMs}</c> when the work returns or
    /// throws, with the code <see cref="AppMain"/> returns: 0 or the work's own, 1, 2 or 130. An exit that
    /// ends the process before the run ends, as <see cref="Environment.Exit"/> does, writes the same with
    /// <see cref="Environment.ExitCode"/>;</description></item>
    /// <item><description><c>[App.Exit] signal=SIGTERM elapsedMs={ElapsedMs}</c> on SIGTERM in a console
    /// or desktop run, which the signal then ends;</description></item>
    /// <item><description><c>[App.Exit] reason=unhandledException elapsedMs={ElapsedMs}</c> when the
    /// runtime is ending the process on an exception from another thread;</description></item>
    /// <item><description><c>[App.Exit] reason=hostAborted elapsedMs={ElapsedMs}</c> when a design-time
    /// tool stops the host, whose <c>HostAbortedException</c> passes through.</description></item>
    /// </list>
    /// <para>
    /// ⚠ <b>The start line needs a log that is set up when it is offered</b>, as it is in an app that sets
    /// its logger up before calling <see cref="AppMain"/>. A writer that writes at once to a log set up
    /// later, inside the work, loses the line.
    /// </para>
    /// <para>
    /// ⚠ <b>A web app's exit line needs a log that outlives its host.</b> It is written once the work has
    /// returned, so after the host the work built is disposed, and a log that host owned takes nothing
    /// more. Serilog's static logger outlives a host that <c>AddSerilog()</c> or <c>UseSerilog()</c>
    /// wired as they do by default.
    /// </para>
    /// </remarks>
    public LogLineWriter? WriteLogLine { get; init; }

    /// <summary>
    /// Flushes the app's log. Runs once per run: when the run ends however it ends, when the runtime
    /// is terminating on an exception from another thread, or when the process exits without the run
    /// ending, as on SIGTERM.
    /// </summary>
    /// <remarks>
    /// ⚠ <b>A run flushes once, and a console or desktop run does it the moment SIGTERM arrives</b>,
    /// then lets the signal end the process. An app that handles SIGTERM itself and goes on running,
    /// a generic host for one, logs its shutdown after that flush, and nothing flushes it again; after
    /// <c>Log.CloseAndFlush</c> those events are dropped. Such an app belongs in
    /// <see cref="AppMain.RunHostAsync"/>, whose host owns SIGTERM.
    /// </remarks>
    public Action? FlushLog { get; init; }

    /// <summary>
    /// Called with an exception that ends the run as a failure, after its report is on <see cref="Error"/>:
    /// to log it, or to show a dialog. Also called for an exception on another thread that is terminating
    /// the process, after its report is on the process's stderr.
    /// </summary>
    public Action<Exception>? OnFatal { get; init; }

    /// <summary>
    /// Called with every task exception nobody observed: after its report is on the process's stderr,
    /// or, when <see cref="IsBenignException"/> calls it benign, with no report at all. It does not end
    /// the run.
    /// </summary>
    /// <remarks>
    /// The exception arrives as the runtime raised it, an <see cref="AggregateException"/>, and without
    /// the filter's verdict: a callback that logs a benign one at a lower level classifies it again.
    /// </remarks>
    public Action<Exception>? OnUnobservedTaskException { get; init; }

    /// <summary>
    /// Marks the exceptions the app knows to be harmless, so that a task exception nobody observed is
    /// not reported on the process's stderr when it is one of them. It is still passed to
    /// <see cref="OnUnobservedTaskException"/>. Without a filter, nothing is benign.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An <see cref="AggregateException"/> is benign when it flattens to at least one exception and
    /// the filter matches every one of them; the aggregate itself is never passed to the filter. A task
    /// exception nobody observed always arrives as an aggregate, so the filter is written for the
    /// exceptions inside it.
    /// </para>
    /// <para>
    /// ⛔ <b>It has no say over a failure that ends the run</b>, which is reported whatever it returns.
    /// </para>
    /// <para>
    /// ⚠ <b>It runs on the thread that found the exception</b>: for a task exception nobody observed,
    /// the finalizer thread. So it must be quick and thread-safe. A filter that throws counts as not
    /// benign, and its throw is reported on the process's stderr beside the exception.
    /// </para>
    /// </remarks>
    public Func<Exception, bool>? IsBenignException { get; init; }

    /// <summary>
    /// The writer <c>--version</c>'s answer goes to, flushed after the write. Null, the default, is the
    /// process's <see cref="Console.Out"/>, read at the write and never flushed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>For a run handed streams of its own</b>, as a test that runs an app's cases in its own process
    /// hands each case its own. In a process, null and <see cref="Console.Out"/> itself are the same place.
    /// </para>
    /// <para>
    /// ⚠ <b>A write or a flush that throws fails the run</b>, exit 1, its report on <see cref="Error"/>, as a
    /// stdout whose write throws does, so that a script never reads 0 from an answer it did not get. The
    /// writer is used as given: never wrapped, and never disposed.
    /// </para>
    /// </remarks>
    public TextWriter? Out { get; init; }

    /// <summary>
    /// The writer a run's own reports go to, each flushed after it is written. Null, the default, is the
    /// process's <see cref="Console.Error"/>, read at each write and never flushed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A run's own reports are those <see cref="AppMain"/> makes on its own path: a missing version; a usage
    /// error and its usage; a failure the work lets escape, after Ctrl+C too; and a callback's throw when the
    /// start line is offered, when <see cref="OnFatal"/> runs after such a failure, and when the run ends once
    /// its work has returned or thrown, the exit line's and the flush's. Flushed, the fatal report is written
    /// before <see cref="OnFatal"/> runs, as it is on the console.
    /// </para>
    /// <para>
    /// ⛔ <b>A report a process-wide event raises goes on the process's <see cref="Console.Error"/>, whatever
    /// this holds</b>: an exception on another thread, <see cref="OnFatal"/>'s throw after it and a callback's
    /// throw in the end it brings; a task exception nobody observed, the filter's throw and the
    /// <see cref="OnUnobservedTaskException"/> callback's; Ctrl+C's cancellation failing; and a callback's
    /// throw at SIGTERM or at the process's exit. The runtime raises such an event in every live run, on
    /// whatever thread, while a run's work may still be writing. A host that wants the exception gets it in
    /// <see cref="OnFatal"/> or <see cref="OnUnobservedTaskException"/>.
    /// </para>
    /// <para>
    /// ⚠ <b>A write or a flush that throws is dropped</b>: it changes neither the exit code nor any callback
    /// after it, and the next report still tries the writer. The writer is used as given, never wrapped and
    /// never disposed, and written only before the work runs or once it has returned or thrown, so a writer
    /// the work also hands to threads that outlive it is the host's to synchronise.
    /// </para>
    /// </remarks>
    public TextWriter? Error { get; init; }
}
