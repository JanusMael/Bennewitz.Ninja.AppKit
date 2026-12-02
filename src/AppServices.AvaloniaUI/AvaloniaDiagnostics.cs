using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using Bennewitz.Ninja.AppServices.AvaloniaUI.Binding;
using Bennewitz.Ninja.AppServices.AvaloniaUI.Dialogs;
using Bennewitz.Ninja.AppServices.AvaloniaUI.Localization;
using Bennewitz.Ninja.AppServices.Dialogs;
using Bennewitz.Ninja.AppServices.EntryPoint;
using Bennewitz.Ninja.AppServices.Logging;
using Serilog;
using AvaloniaLogger = Avalonia.Logging.Logger;

namespace Bennewitz.Ninja.AppServices.AvaloniaUI;

/// <summary>
/// One-stop bootstrap for the <c>Bennewitz.Ninja.AppServices.AvaloniaUI</c>
/// diagnostics pipeline.
/// <para>
/// Intended usage is three calls in total from a host Avalonia app:
/// </para>
/// <list type="number">
///   <item>
///     <description>
///       <see cref="ConfigureLogging"/> — called from <c>Program.Main</c>
///       <em>before</em> <c>BuildAvaloniaApp()</c>. Creates
///       <see cref="Log.Logger"/>, wires the rolling file sink + Trace sink,
///       and (if requested) redirects
///       <c>Avalonia.Logging.Logger.Sink</c> into Serilog.
///     </description>
///   </item>
///   <item>
///     <description>
///       <see cref="InstallAvaloniaHooks"/> — called from
///       <c>App.OnFrameworkInitializationCompleted</c> <em>after</em> the
///       framework has finished initialising (dispatchers, binding plugin list,
///       etc. are all live). Installs <see cref="BindingValidationErrorLogger"/> to capture
///       binding-coercion errors via the <c>DataValidationErrors.ErrorsProperty</c>
///       attached-property pipeline, and the handler for exceptions nothing on the UI
///       thread caught (<see cref="AvaloniaDiagnosticsOptions.HandleUiThreadExceptions"/>),
///       which also serves the dialogs for task exceptions nobody observed
///       (<see cref="AvaloniaDiagnosticsOptions.ShowUnobservedTaskExceptions"/>), and, for a
///       smoke run, the handler that makes one of those fail the run's exit code
///       (<see cref="AvaloniaDiagnosticsOptions.FailOnUnobservedTaskExceptions"/>).
///     </description>
///   </item>
/// </list>
/// <para>
/// Every step is individually toggleable via
/// <see cref="AvaloniaDiagnosticsOptions"/>, so a host that wants only, say,
/// the file sink + Trace (no binding plugin swap) can
/// disable the pieces it doesn't need.
/// </para>
/// </summary>
public static class AvaloniaDiagnostics
{
    private static BucketedRollingFileSink? _fileSink;
    private static AvaloniaDiagnosticsOptions? _options;

    // The host-event file, and the private logger that feeds it. Deliberately NOT Log.Logger:
    // these events are outside the Serilog pipeline by design, and routing them through the
    // shared logger would put them in the app log too - the separation this exists to keep.
    private static BucketedRollingFileSink? _eventFileSink;
    private static global::Serilog.Core.Logger? _eventLogger;

    // Every task exception nobody observed that the callback EntryPointOptions() returns found not benign,
    // from the start of the run (plans/00004, decision 2). Written on the finalizer thread, read at exit.
    private static long _unobservedFailures;

    // The lifetime whose Exit the handler FailOnUnobservedTaskExceptions installs is subscribed to, so that
    // it is subscribed once, and ResetForTests can take it off.
    private static IControlledApplicationLifetime? _exitHookedOn;

    // The family's tags for the entry point's two lines, which the callback EntryPointOptions() passes as
    // WriteLogLine reads (plans/00009, decision 3).
    private const string StartTag = "[App.Start]";
    private const string ExitTag = "[App.Exit]";

    // The entry point's start line, held until ConfigureLogging has made the log, and whether it has. One
    // lock for both, so that no line the callback writes at once comes before the held one.
    private static readonly Lock _entryLines = new();
    private static bool _logMade;
    private static HeldLine? _heldStartLine;

    /// <summary>
    /// The template the package gives Serilog's Trace sink: Serilog.Sinks.Trace 4.0.0's own, with its message
    /// rendered <c>{Message:lj}</c>, as every sink the package configures renders it (<c>plans/00009</c>,
    /// decision 7). Its default renders <c>{Message}</c>, which doubles the quotes of a value quoted by hand.
    /// </summary>
    internal const string TraceOutputTemplate =
        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level}] {Message:lj}{NewLine}{Exception}";

    /// <summary>
    /// Application name supplied via
    /// <see cref="AvaloniaDiagnosticsOptions.AppName"/>. Exposed so host code
    /// (e.g. a crash handler) can build user-facing strings like
    /// <c>"Application Error — {AppName}"</c> without re-threading the options
    /// instance through the call stack.
    /// <para>
    /// Returns <c>null</c> before <see cref="ConfigureLogging"/> has been
    /// called.
    /// </para>
    /// </summary>
    public static string? AppName => _options?.AppName;

    /// <summary>
    /// Logs directory supplied via
    /// <see cref="AvaloniaDiagnosticsOptions.LogsDirectory"/>. Returns
    /// <c>null</c> before <see cref="ConfigureLogging"/> has been called.
    /// </summary>
    public static string? LogsDirectory => _options?.LogsDirectory;

    /// <summary>
    /// Full path of the file the rolling sink is currently writing to, or
    /// <c>null</c> if <see cref="ConfigureLogging"/> has not been called or no
    /// event has been emitted yet. Convenient for an "Open current log" menu
    /// item, or for a log viewer attached through
    /// <see cref="AvaloniaDiagnosticsOptions.ConfigureLogger"/>.
    /// </summary>
    public static string? CurrentLogFilePath => _fileSink?.CurrentFilePath;

    /// <summary>
    /// Full path of the host-event file, or <see langword="null"/> when
    /// <see cref="AvaloniaDiagnosticsOptions.EnableEventLogFile"/> was not set.
    /// </summary>
    public static string? CurrentEventLogFilePath => _eventFileSink?.CurrentFilePath;

    /// <summary>
    /// The title every <see cref="FatalErrorDialog"/> this package opens takes:
    /// <see cref="DialogStrings.TitleFatalError"/> with <see cref="AppName"/>, or
    /// <see cref="DialogStrings.TitleFatalErrorNoApp"/> before <see cref="ConfigureLogging"/> has run.
    /// </summary>
    internal static string FatalErrorDialogTitle =>
        string.IsNullOrWhiteSpace(AppName) ? DialogStrings.TitleFatalErrorNoApp : DialogStrings.TitleFatalErrorFor(AppName);

    /// <summary>
    /// The host's <see cref="AvaloniaDiagnosticsOptions.IsBenignException"/>, read when an exception
    /// arrives: <see langword="null"/>, so nothing is benign, before <see cref="ConfigureLogging"/> has run.
    /// </summary>
    internal static Func<Exception, bool>? BenignExceptionFilter => _options?.IsBenignException;

    /// <summary>
    /// The host's <see cref="AvaloniaDiagnosticsOptions.ShowUnobservedTaskExceptions"/>, read when an
    /// exception arrives: its default, <see langword="true"/>, before <see cref="ConfigureLogging"/> has run.
    /// </summary>
    internal static bool ShowsUnobservedTaskExceptions => _options?.ShowUnobservedTaskExceptions ?? true;

    /// <summary>
    /// The host's <see cref="AvaloniaDiagnosticsOptions.FailOnUnobservedTaskExceptions"/>, read at exit: its
    /// default, <see langword="false"/>, before <see cref="ConfigureLogging"/> has run.
    /// </summary>
    internal static bool FailsOnUnobservedTaskExceptions => _options?.FailOnUnobservedTaskExceptions ?? false;

    /// <summary>
    /// Configures <see cref="Log.Logger"/> and (optionally) redirects
    /// Avalonia's internal logger into it. Safe to call only once per process;
    /// subsequent calls are ignored.
    /// <para>
    /// <strong>Must be called before <c>BuildAvaloniaApp()</c>.</strong> The
    /// Serilog pipeline needs to exist before any Avalonia type touches the
    /// logger, and <c>AvaloniaLogger.Sink</c> is a static that any later
    /// framework code may read once and cache.
    /// </para>
    /// <para>
    /// ⭐ The first line of the log it makes is the entry point's start line, when the run that called it
    /// passed <see cref="EntryPointOptions"/>: until the log is made, their <c>WriteLogLine</c> holds that
    /// line (<c>plans/00009</c>, decision 3).
    /// </para>
    /// </summary>
    /// <param name="options">Configuration. At minimum
    /// <see cref="AvaloniaDiagnosticsOptions.AppName"/> and
    /// <see cref="AvaloniaDiagnosticsOptions.LogsDirectory"/> must be
    /// supplied; everything else has a safe default.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="options"/> is <c>null</c>.
    /// </exception>
    public static void ConfigureLogging(AvaloniaDiagnosticsOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (_options is not null)
        {
            return; // idempotent
        }

        _options = options;

        Directory.CreateDirectory(options.LogsDirectory);

        _fileSink = new BucketedRollingFileSink(
            options.LogsDirectory,
            options.BucketSize,
            options.Retention,
            options.FileNamePrefix);

        if (options.EnableEventLogFile)
        {
            _eventFileSink = new BucketedRollingFileSink(
                options.LogsDirectory,
                options.BucketSize,
                options.Retention,
                options.EventLogFileNamePrefix ?? "events");

            // Verbose minimum: the host decides what is worth enqueuing, not a level filter.
            _eventLogger = new LoggerConfiguration()
                           .MinimumLevel.Verbose()
                           .WriteTo.Sink(_eventFileSink)
                           .CreateLogger();
        }

        LoggerConfiguration config = new LoggerConfiguration()
                                     .MinimumLevel.Is(options.MinimumLevel)
                                     .Enrich.FromLogContext()
                                     .WriteTo.Sink(_fileSink);

        if (options.EnableTraceSink)
        {
            config = config.WriteTo.Trace(outputTemplate: TraceOutputTemplate);
        }

        // The consumer's extension point: after the built-in sinks, before the logger exists.
        // WriteTo/Enrich mutate this same configuration, so the callback's return is not needed.
        options.ConfigureLogger?.Invoke(config);

        Log.Logger = config.CreateLogger();

        // Before Avalonia's bridge, so that the held start line is the log's first.
        WriteHeldStartLine();

        if (options.BridgeAvaloniaLogger)
        {
            AvaloniaLogger.Sink = new SerilogAvaloniaSink(options.MutedAvaloniaAreas);
        }
    }

    /// <summary>
    /// Performs the post-framework-init half of the bootstrap:
    /// <list type="bullet">
    ///   <item>Installs <see cref="BindingValidationErrorLogger"/> (when
    ///         <see cref="AvaloniaDiagnosticsOptions.EnableBindingValidationLogger"/>
    ///         is set) to catch binding-coercion errors via the
    ///         <c>DataValidationErrors.ErrorsProperty</c> attached-property
    ///         pipeline.</item>
    ///   <item>Subscribes the handler for exceptions nothing on the UI thread caught
    ///         to <see cref="Dispatcher.UIThread"/>'s
    ///         <see cref="Dispatcher.UnhandledException"/>, and records that dispatcher (when
    ///         <see cref="AvaloniaDiagnosticsOptions.HandleUiThreadExceptions"/>,
    ///         <see cref="AvaloniaDiagnosticsOptions.ShowUnobservedTaskExceptions"/> or
    ///         <see cref="AvaloniaDiagnosticsOptions.FailOnUnobservedTaskExceptions"/> is set,
    ///         as the first two are by default). With the first set, each exception is logged, and
    ///         shown unless it is benign, and the app keeps running. Either way, each is
    ///         remembered, so that Avalonia's second report of it is known, and the dialog
    ///         for a task exception nobody observed opens on that dispatcher.</item>
    ///   <item>Subscribes, when
    ///         <see cref="AvaloniaDiagnosticsOptions.FailOnUnobservedTaskExceptions"/> is set, the
    ///         handler that forces a full collection when the app exits and makes an exit code of
    ///         0 a 1 if a task exception nobody observed, not benign, was reported during the run,
    ///         to <see cref="Application.ApplicationLifetime"/>'s
    ///         <see cref="IControlledApplicationLifetime.Exit"/>; a lifetime that raises no
    ///         <c>Exit</c> gets a Warning in the log instead.</item>
    /// </list>
    /// <para>
    /// <strong>Must be called from <c>App.OnFrameworkInitializationCompleted</c></strong>
    /// (or equivalent) <em>after</em> the framework has initialised, so the
    /// binding plugin list is in place before it is modified, and the UI thread's
    /// dispatcher is the app's.
    /// </para>
    /// <para>
    /// Must be preceded by a call to <see cref="ConfigureLogging"/>. When the
    /// options instance from that call is not available, this method is a
    /// no-op. Each hook is installed once, however often this is called.
    /// </para>
    /// <para>
    /// ⚠ An app's own UI-thread handler subscribed after this call runs after the
    /// package's, and finds every exception already handled;
    /// <see cref="AvaloniaDiagnosticsOptions.HandleUiThreadExceptions"/> says what
    /// that costs and the ways out.
    /// </para>
    /// </summary>
    public static void InstallAvaloniaHooks()
    {
        if (_options is null)
        {
            return;
        }

        AvaloniaDiagnosticsOptions options = _options;

        if (options.EnableBindingValidationLogger)
        {
            BindingValidationErrorLogger.Install();
        }

        // ⛔ One subscription whenever any switch that needs it is on (plans/00003, decision 4): the second
        // report of an exception an app's own handler dealt with is known only to a handler that saw it. A
        // smoke run turns the other two off, and its count must still leave that second report out
        // (plans/00004, decision 2), so FailOnUnobservedTaskExceptions subscribes it too, handling nothing.
        if (options.HandleUiThreadExceptions || options.ShowUnobservedTaskExceptions
            || options.FailOnUnobservedTaskExceptions)
        {
            UiThreadExceptions.Install(Dispatcher.UIThread, handle: options.HandleUiThreadExceptions);
        }

        // Only when asked: the handler forces a full collection at exit, a pause no other app should pay.
        if (options.FailOnUnobservedTaskExceptions)
        {
            HookExit(Application.Current?.ApplicationLifetime);
        }
    }

    /// <summary>
    /// Appends one line to the host-fed event log (enabled via
    /// <see cref="AvaloniaDiagnosticsOptions.EnableEventLogFile"/>). Thread-safe,
    /// non-blocking, and a no-op when the file was not enabled. Independent of the
    /// Serilog pipeline — use it for host-domain events (e.g. file-watcher hits) that
    /// should be recorded without polluting the log.
    /// </summary>
    /// <remarks>
    /// The file writes <paramref name="line"/> as the value of a line in the family's form,
    /// <c>[Avalonia.Event] text="…"</c>, as it is: a quote inside it is not escaped. The
    /// <see cref="AvaloniaDiagnosticsOptions.EventListener"/> receives it as it was passed.
    /// </remarks>
    public static void EnqueueEvent(string line)
    {
        // The durable half: the file survives the session and can be handed to someone else. The host's
        // text is the value of a line in the form, as Inspections' plans/00014 decision 8 has it (the
        // maintainer's choice of 2026-11-30), so the file is searched by its tag as the app's log is.
        _eventLogger?.Information("[Avalonia.Event] text=\"{Text}\"", line);

        // The live half, if the host attached one. Independent of the file: either, both or
        // neither. A listener's exception is swallowed -- see EventListener's remarks.
        if (_options?.EventListener is { } listener)
        {
            try
            {
                listener(line);
            }
            catch
            {
                // Deliberately swallowed: this call is a diagnostic side channel.
            }
        }
    }

    /// <summary>
    /// Returns this static bootstrap to its unconfigured state, so a test can call
    /// <see cref="ConfigureLogging"/> again. Disposes the file sinks it created, takes the
    /// UI-thread handler off the dispatcher it was installed on, with its gate and counts reset, takes
    /// the exit handler off the lifetime it was subscribed to, takes the binding validation logger's
    /// class handler off, forgets the task exceptions counted, and drops the entry point's start line
    /// held for a log not yet made.
    /// </summary>
    /// <remarks>
    /// ⚠ Test-only. It does not restore <see cref="Log.Logger"/> or Avalonia's logger sink, which
    /// the caller owns; a test that configures logging must put those back itself.
    /// </remarks>
    internal static void ResetForTests()
    {
        UiThreadExceptions.ResetForTests();
        BindingValidationErrorLogger.ResetForTests();
        if (Interlocked.Exchange(ref _exitHookedOn, null) is { } lifetime)
        {
            lifetime.Exit -= OnLifetimeExit;
        }

        lock (_entryLines)
        {
            _heldStartLine = null;
            _logMade = false;
        }

        Interlocked.Exchange(ref _unobservedFailures, 0);
        _eventLogger?.Dispose();
        _eventLogger = null;
        _eventFileSink?.Dispose();
        _eventFileSink = null;
        _fileSink?.Dispose();
        _fileSink = null;
        _options = null;
    }

    /// <summary>
    /// Shows a <see cref="FatalErrorDialog"/> using <see cref="AppName"/> for
    /// the window title. Convenience wrapper for host crash handlers;
    /// identical to calling <see cref="FatalErrorDialog.ShowSafe"/> with a
    /// caller-built title. Safe to call at any time — if
    /// <see cref="ConfigureLogging"/> has not run the title falls back to
    /// <see cref="DialogStrings.TitleFatalErrorNoApp"/>.
    /// </summary>
    /// <param name="message">User-facing header shown above the exception
    /// details. <c>null</c> uses
    /// <see cref="DialogStrings.TextFatalError"/>.</param>
    /// <param name="exception">The exception whose
    /// <see cref="Exception.ToString"/> output is displayed.</param>
    public static void ShowFatalErrorDialog(string? message, Exception exception)
    {
        FatalErrorDialog.ShowSafe(FatalErrorDialogTitle, message ?? DialogStrings.TextFatalError, exception);
    }

    /// <summary>
    /// Shows a modeless, NON-fatal <see cref="NonFatalNoticeDialog"/> with a
    /// copyable body. Convenience wrapper for host informational notices (e.g.
    /// "these settings have no structured editor"); identical to calling
    /// <see cref="NonFatalNoticeDialog.ShowSafe"/>. Safe to call at any time and
    /// from any thread.
    /// </summary>
    /// <param name="title">Window title.</param>
    /// <param name="message">User-facing header shown above the body.</param>
    /// <param name="bodyText">Copyable body (e.g. a newline-separated list).</param>
    public static void ShowNonFatalNotice(string title, string message, string bodyText)
    {
        NonFatalNoticeDialog.ShowSafe(title, message, bodyText);
    }

    /// <summary>
    /// Shows a native OS error dialog (last-resort crash surface for the case
    /// where the Avalonia runtime is dead). Convenience wrapper for host
    /// crash handlers; identical to calling
    /// <see cref="NativeErrorDialog.ShowFatalError"/> with a caller-built title.
    /// </summary>
    /// <param name="message">Text to display in the dialog body.</param>
    public static void ShowNativeFatalError(string message)
    {
        // Read on whichever thread failed, which is why DialogStrings.Resolver must never wait on the UI thread.
        string title = string.IsNullOrWhiteSpace(AppName)
            ? DialogStrings.TitleFatalErrorNoApp
            : DialogStrings.TitleNativeFatalErrorFor(AppName);
        NativeErrorDialog.ShowFatalError(title, message);
    }

    /// <summary>
    /// The options <see cref="AppMain.RunDesktop"/> takes in an Avalonia app: a failure is logged as
    /// fatal and shown in the native fatal-error dialog; a task exception nobody observed is logged at
    /// Debug when it is benign, and otherwise at Error and shown in a <see cref="FatalErrorDialog"/>, or
    /// at Warning and not shown when <see cref="AvaloniaDiagnosticsOptions.ShowUnobservedTaskExceptions"/>
    /// is off, unless it is Avalonia's second report of an exception the UI thread let escape, which is
    /// neither logged, shown nor written on stderr; the entry point's start and exit lines are written to
    /// the log; and on every exit the pending repeat counts are written, then the log is closed and flushed.
    /// Each task exception nobody observed that is not benign is counted, for
    /// <see cref="AvaloniaDiagnosticsOptions.FailOnUnobservedTaskExceptions"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐ <b>The wiring lives here so that a package bump fixes it in every app.</b> Written into each
    /// app's <c>Program.cs</c> instead, it would be copied from the template once and never updated.
    /// </para>
    /// <para>
    /// ⭐ <b>The entry point's two lines reach the log the app makes in its run</b> (<c>plans/00009</c>,
    /// decision 3). The options' <c>WriteLogLine</c> writes each at Information once
    /// <see cref="ConfigureLogging"/> has run. Until then it holds the start line, which
    /// <see cref="ConfigureLogging"/> writes as the log's first line, and drops it when the run's exit line
    /// comes first, so that a run that never made its log leaves nothing for a later one. Before an
    /// <c>[App.Exit]</c> line it writes the repeat counts still pending, which the flush after the line would
    /// otherwise write after it. An app that makes its log before <see cref="AppMain"/> without
    /// <see cref="ConfigureLogging"/> passes <c>Log.Information</c> itself, with <c>with</c>, since the
    /// options would hold its start line to the end.
    /// </para>
    /// <para>
    /// ⭐ <b>The host's one filter is passed on.</b> The options' <c>IsBenignException</c> reads
    /// <see cref="AvaloniaDiagnosticsOptions.IsBenignException"/> when an exception arrives, not when the
    /// options are built: they are built in <c>Main</c>, before <see cref="ConfigureLogging"/> has run,
    /// and until it has, the host's filter calls nothing benign. The entry point keeps a benign task
    /// exception nobody observed off stderr, and the callback logs it at Debug and shows nothing.
    /// </para>
    /// <para>
    /// ⭐ <b>A task exception nobody observed is shown as a UI-thread failure is</b> (<c>plans/00003</c>):
    /// a background save, backup or fetch that fails unobserved is otherwise silent in a desktop app.
    /// With <see cref="AvaloniaDiagnosticsOptions.ShowUnobservedTaskExceptions"/> on, the callback logs
    /// one that is not benign at Error and shows it through the UI-thread handler's gate and repeat
    /// counting: one dialog at a time, and one for each failure, whichever path reports it. The failure
    /// is the exception the task failed with, when it failed with exactly one. The callback runs on the
    /// finalizer thread and posts the dialog to the dispatcher <see cref="InstallAvaloniaHooks"/>
    /// recorded, never waiting for it; before that has run, and once the app has shut down, the
    /// exception is logged and not shown. With the switch off, it is logged at Warning and not shown.
    /// </para>
    /// <para>
    /// ⚠ <b>On this path a cancellation is benign.</b> The filter the options pass on also calls an
    /// <see cref="OperationCanceledException"/> benign, <see cref="TaskCanceledException"/> included, so a
    /// task exception nobody observed that is nothing but cancellations is logged at Debug, shown nothing
    /// and kept off stderr, whatever the switch says: by the time a garbage collection finds it, it is
    /// abandoned work, not a failure anyone can act on. One beside a real failure is not benign. The
    /// UI-thread handler does not read this rule, so a cancellation that escapes on the UI thread is the
    /// host's filter's alone to call benign.
    /// </para>
    /// <para>
    /// ⚠ <b>Avalonia reports a UI-thread exception twice.</b> Avalonia 12.1.3 also puts every exception a
    /// posted job throws in that job's task, which nothing reads, so the runtime raises it again, at a
    /// later garbage collection, as a task exception nobody observed. The options know that second report
    /// of whatever the UI thread let escape, whoever handled it, while either switch is on: the filter
    /// they pass on calls it benign, which keeps it off stderr, and their callback neither logs nor shows
    /// it, so the report on the UI thread is the only one. An empty aggregate thrown on the UI thread
    /// flattens to nothing, so the entry point reports its second report before any filter runs.
    /// </para>
    /// <para>
    /// ⭐ <b>A smoke run fails on a task exception nobody observed</b> (<c>plans/00004</c>). The callback
    /// counts every one it finds not benign, from the start of the run and whatever
    /// <see cref="AvaloniaDiagnosticsOptions.ShowUnobservedTaskExceptions"/> says, and Avalonia's second
    /// report is not counted. With <see cref="AvaloniaDiagnosticsOptions.FailOnUnobservedTaskExceptions"/>
    /// set, the handler <see cref="InstallAvaloniaHooks"/> subscribes to the lifetime's <c>Exit</c> forces a
    /// full collection and turns an exit code of 0 into 1 when the count is above zero. The code reaches
    /// the entry point as the work's return, so a host that replaces this callback with <c>with</c> loses
    /// the count with it.
    /// </para>
    /// <para>
    /// ⚠ The fatal event is logged before the dialog opens, since the dialog blocks until it is
    /// dismissed and the log is the record that survives. Before <see cref="ConfigureLogging"/> has run,
    /// <see cref="Log.Logger"/> discards the event, and the dialog and the entry point's own report on
    /// stderr are what remain.
    /// </para>
    /// </remarks>
    /// <returns>New options on every call: a record, so a host changes one member with <c>with</c>.</returns>
    public static AppMainOptions EntryPointOptions() => new()
    {
        OnFatal = exception =>
        {
            Log.Fatal(exception, "[App.Fatal] reason=unhandledException");
            ShowNativeFatalError(exception.ToString());
        },
        OnUnobservedTaskException = LogUnobservedTaskException,
        WriteLogLine = WriteEntryPointLine,
        FlushLog = () =>
        {
            try
            {
                UiThreadExceptions.WritePendingRepeats();
            }
            finally
            {
                Log.CloseAndFlush();
            }
        },
        IsBenignException = IsBenignUnobserved,
    };

    // The filter the options pass on, which decides what reaches stderr: whatever the UI thread let
    // escape, whose second report Avalonia raises as a task exception nobody observed and which is no new
    // failure; a cancellation, which on this path is abandoned work (plans/00003, decision 7); and what
    // the host's filter calls benign.
    private static bool IsBenignUnobserved(Exception exception) =>
        UiThreadExceptions.WasSeen(exception)
        || exception is OperationCanceledException
        || (BenignExceptionFilter is { } filter && filter(exception));

    // The writer the options pass on (plans/00009, decision 3): at once, after ConfigureLogging; before it,
    // the start line is held for it to write, and dropped by an exit line, whose run has ended. An exit line
    // follows the repeat counts pending then, which the flush after it would otherwise write after it. Any
    // other line is written at once, so that a line a later entry point adds is never held as a start line.
    private static void WriteEntryPointLine(string messageTemplate, params object?[] propertyValues)
    {
        bool exitLine = messageTemplate.StartsWith(ExitTag, StringComparison.Ordinal);
        lock (_entryLines)
        {
            if (!_logMade)
            {
                if (messageTemplate.StartsWith(StartTag, StringComparison.Ordinal))
                {
                    _heldStartLine = new HeldLine(messageTemplate, propertyValues);
                    return;
                }

                if (exitLine)
                {
                    // ⛔ Held any longer, the line of a run that has ended would open a later run's log.
                    _heldStartLine = null;
                }
            }
        }

        if (exitLine)
        {
            UiThreadExceptions.WritePendingRepeats();
        }

        // BNCQ1012: passes on the lines AppMain hands it, constants in EntryRun that
        // AppMainTests.Each_of_the_entry_point_s_lines_holds_the_family_s_form holds to the form.
#pragma warning disable BNCQ1012
        Log.Information(messageTemplate, propertyValues);
#pragma warning restore BNCQ1012
    }

    // ConfigureLogging's, once Log.Logger is the log it made: the held start line is that log's first.
    // Written inside the lock, so that an exit line waiting on it follows the start line.
    private static void WriteHeldStartLine()
    {
        lock (_entryLines)
        {
            _logMade = true;
            if (_heldStartLine is { } held)
            {
                _heldStartLine = null;
                // BNCQ1012: passes on the entry point's start line, held as WriteEntryPointLine took it.
#pragma warning disable BNCQ1012
                Log.Information(held.MessageTemplate, held.PropertyValues);
#pragma warning restore BNCQ1012
            }
        }
    }

    // The callback is given the exception without the entry point's verdict, so it applies the rule
    // again, with the same filter, to choose what to do. Avalonia's second report of an exception the UI
    // thread let escape is neither logged nor shown: the report on the UI thread was the only one due.
    private static void LogUnobservedTaskException(Exception exception)
    {
        if (IsSecondReport(exception))
        {
            return;
        }

        bool benign = BenignExceptionRule.IsBenign(IsBenignUnobserved, exception, out Exception? filterFailure);
        if (benign)
        {
            Log.Debug(exception, "[Task.Unobserved] benign=true");
            return;
        }

        // Counted before it is logged or shown, whatever the switches say: the exit handler reads the count
        // (plans/00004, decision 2).
        Interlocked.Increment(ref _unobservedFailures);

        if (ShowsUnobservedTaskExceptions)
        {
            UiThreadExceptions.ReportUnobserved(exception, filterFailure);
            return;
        }

        Log.Warning(exception, "[Task.Unobserved] reason=notObserved benign=false");
        if (filterFailure is not null)
        {
            Log.Warning(filterFailure, "[Task.BenignFilter] reason=threw");
        }
    }

    // A task exception nobody observed arrives wrapped, and Avalonia's second report wraps exactly the
    // exception the dispatcher reported; an aggregate it reported is known itself, empty or not.
    private static bool IsSecondReport(Exception exception) =>
        UiThreadExceptions.WasSeen(exception)
        || (exception is AggregateException { InnerExceptions.Count: > 0 } aggregate
            && aggregate.InnerExceptions.All(UiThreadExceptions.WasSeen));

    // Subscribes the exit handler once, however often InstallAvaloniaHooks runs (plans/00004, decisions 3
    // and 6). A lifetime that raises no Exit, such as a single view's, has nothing to hook, and the log says
    // why the switch did nothing.
    private static void HookExit(IApplicationLifetime? lifetime)
    {
        if (lifetime is not IControlledApplicationLifetime controlled)
        {
            // FailOnUnobservedTaskExceptions is set, and a task exception nobody observed leaves the exit
            // code alone: the lifetime, a single view's or none, raises no Exit.
            Log.Warning("[App.Smoke] reason=noExitEvent lifetime={Lifetime}", lifetime?.GetType().Name ?? "none");
            return;
        }

        if (Interlocked.CompareExchange(ref _exitHookedOn, controlled, null) is null)
        {
            controlled.Exit += OnLifetimeExit;
        }
    }

    /// <summary>
    /// The handler <see cref="InstallAvaloniaHooks"/> subscribes to the lifetime's <c>Exit</c> while
    /// <see cref="AvaloniaDiagnosticsOptions.FailOnUnobservedTaskExceptions"/> is set (<c>plans/00004</c>,
    /// decisions 3 to 5): it forces a full collection, so that a task that failed and that nothing references
    /// any longer is reported now, and then, when a task exception nobody observed that is not benign was
    /// reported during the run and the exit code is 0, makes the code 1.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Avalonia raises <c>Exit</c> on the UI thread, after it has closed the windows and before it ends the
    /// main loop, and takes the args' <see cref="ControlledApplicationLifetimeExitEventArgs.ApplicationExitCode"/>
    /// back as the code its lifetime returns; the work returns it to the entry point.
    /// </para>
    /// <para>
    /// ⛔ Nothing the package runs on the finalizer thread waits on the UI thread: the callback posts its
    /// dialog and never waits for it. So waiting for the finalizers here cannot deadlock, unless the host's
    /// filter waits on the UI thread, which <see cref="AvaloniaDiagnosticsOptions.FailOnUnobservedTaskExceptions"/>
    /// warns against.
    /// </para>
    /// </remarks>
    internal static void OnLifetimeExit(object? sender, ControlledApplicationLifetimeExitEventArgs e)
    {
        if (!FailsOnUnobservedTaskExceptions)
        {
            return;
        }

        // ⛔ Two rounds, not one. The first collection finds each faulted task nothing references, and the
        // wait runs the finalizers that raise their exceptions, through the entry point's hook to the callback
        // that counts them. A finalizer the second collection queues, for what the first round's finalizers
        // let go, would otherwise raise its exception after the check.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        GC.WaitForPendingFinalizers();

        long reported = Interlocked.Read(ref _unobservedFailures);

        // A code the app set says more than 1, and is kept (decision 4).
        if (reported == 0 || e.ApplicationExitCode != 0)
        {
            return;
        }

        e.ApplicationExitCode = 1;
        try
        {
            // The task exceptions nobody observed that were reported during the run, which
            // FailOnUnobservedTaskExceptions makes the reason its exit code is 1.
            Log.Error("[App.Smoke] reason=unobservedTaskExceptions count={Count} code=1", reported);
        }
        catch (Exception)
        {
            // ⛔ Raised inside Avalonia's shutdown: a logger's throw must not take the exit code with it.
        }
    }

    /// <summary>A line the entry point offered, held until the log is made: its template and its values.</summary>
    private sealed record HeldLine(string MessageTemplate, object?[] PropertyValues);
}