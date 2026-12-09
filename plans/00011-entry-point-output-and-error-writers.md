# 00011 — The entry point's output and error writers

> Status: **approved 2026-12-08**. Amends [`00001`](00001-entry-point-helper.md)'s requirement c, the
> paragraph under it, which puts a usage error's usage and the fatal report on stderr, and its decisions 4, 5 and
> 6, and [`00009`](00009-log-lines-in-the-family-form.md)'s decision 1 and its Limit, that a callback's and a
> writer's throw are reported on stderr, each for `--version`'s answer and the reports a run makes on its own path;
> supersedes nothing. Asked for by Templates' `plans/00015`, decision 3, on 2026-12-07; the maintainer's word to
> draft it, the same day, and his choices of 2026-12-08: this plan's decision 3, and that the package flushes only a
> writer a run is given (decisions 1 and 4).

Templates' `plans/00015` runs a console app case after case in one process, each case through the app's
own entry code with streams of its own, so that its tests stop paying a process launch for each case.
`AppMain` writes `--version`'s answer to `Console.Out` and every report to `Console.Error`, so an
in-process run's answer and reports land on the test process's console, where its test cannot read
them. And runs side by side share the process's events: an exception on another thread reaches every
live run, so which run reports it is this plan's to settle (Templates' step 1).

## The requirement

| # | Requirement |
|---|---|
| a | `AppMainOptions` gains an output writer and an error writer, defaulting to `Console.Out` and `Console.Error` (Templates' decision 3) |
| b | `--version`'s answer and every report a run makes on its own path go through them. A report a process-wide event raises stays on the process's `Console.Error`, the maintainer's choice of 2026-12-08, which narrows Templates' "every report", and Templates is told so when this plan is approved (decision 3) |
| c | Which run reports an exception raised on another thread while runs share the process is settled here (Templates' step 1) |
| d | On its own path (decision 2), an in-process run writes the text a process writes for the same case, through the writer's `WriteLine`: Templates' process tests compare the two byte for byte (its decision 5); AppKit's part is the text (Limits) |

## What exists

Read on 2026-12-08 at `bd1e4d3`.

| Source | What it shows |
|---|---|
| `EntryRun.cs`, the reports | `AnswerVersion` writes the version with `Console.Out.WriteLine` (158), unguarded, so a throw there reaches `AppMain`'s catch and `Failed`, exit 1 (`AppMain.cs` 56 to 69); a missing version is a report (154). Every report goes through the static `Error` (414 to 442), which writes its text, the exception's `ToString()` after a first line when there is one, through `Console.Error.WriteLine`, and swallows a throw, since a report that threw would leave the run with no exit code (423 to 425). These are the only two writes to the console in `AppServices.EntryPoint`. It reports a failure the work lets escape (190 and 345 to 352), a usage error (198 to 200), Ctrl+C's cancellation failing, which is the run's own token source throwing, on the runtime's signal thread (239 to 245), an exception on another thread (259 to 270), a task exception nobody observed, unless its filter calls it benign, and the filter's throw, on the finalizer thread (354 to 374), and a callback's throw (402 to 412) |
| `EntryRun.cs`, the run's ends | A run ends once, at the first of its ends: its work's, in `AppMain`'s `finally`; SIGTERM's, on the runtime's signal thread; the runtime's, on an exception from another thread; or the process's exit (213 to 223, 255, 268 and 277). The end writes the exit line and flushes the log, through two callbacks. `ReportFatal` (345), `Invoke` (402) and `EndWith` (307) are reached both from `AppMain`'s own path and from the event handlers |
| `tests/EntryPointProbe/Program.cs` | The work itself starts the thread whose exception ends the process (46), and itself calls `Environment.Exit`, which ends the run from the process's exit (54) |
| `AppMain.cs` | Each run method catches the work's exception itself (66, 105 and 142), so an exception's trace runs from its throw to that catch. The two async ones await the work with `ConfigureAwait(false)` (64 and 102), so there `Failed` and `End` run on whichever thread finished the work |
| `AppMainOptions.cs` | A `sealed record` of six `init` members, kept binary compatible with `2026.4.1110` (the root `AGENTS.md`'s invariant), when it was a `sealed class` of four. It became a record, with `IsBenignException`, in `2026.4.1112`; `WriteLogLine` and `LogLineWriter` came in `2026.4.1130`; nothing in `AppServices.EntryPoint` changed in `2026.4.1203` |
| `plans/00001` | Its requirement c (18): diagnostics and the fatal report go to stderr, results to stdout; the paragraph under it (21 and 22): a usage error's usage on stderr, and the fatal report written to stderr directly. Decision 4 (47): a missing version is reported on stderr. Decision 5 (48): a usage error's message and `Usage` on stderr, and an exception after Ctrl+C still reported on stderr. Decision 6 (49): the fatal report is plain text on `Console.Error`, written before any callback, a callback's throw is reported on stderr, and a write to stderr that fails is dropped. Decision 8 (51): each run installs its own hooks, so two overlapping runs that see one process-wide crash both report it |
| `plans/00009` | Its decision 1: a callback that throws is reported on stderr, as any other is (51). Its Limit: a writer that formats its string throws on the named holes, and the throw is reported on stderr (141 and 142) |
| `AppMainTests` | Swaps `Console.Out` and `Console.Error` for writers it reads, safe because the assembly runs serially (`AppMainTests.cs`, 24 to 27 and 67 to 71); a broken stderr is a writer that throws from `Write` and `WriteLine` (333), whose `Flush` is `TextWriter`'s, which does nothing (908 to 917). A task exception nobody observed reaches a run through the real event, by a collection inside the run (`AbandonInARun`, 750 to 764) |
| `tests/AGENTS.md` | A task one test abandons is raised into whichever run is hooked in when a collection finds it: in CI's Windows order, the web probe's |
| Templates' `plans/00015` | Its `Main` calls the app's run method with the process's own streams, and its in-process tests with each case's (decision 1); its process tests compare a process's stdout and stderr with an in-process run's, byte for byte, and stop on a difference, a stack trace among them (decision 5, step 3); a test of a signal starts a process (decision 4) |
| Documents that name stdout or stderr | Of `--version`'s answer: the doc comment on `AnswerVersion` (`EntryRun.cs`, 143). Of a run's own reports: `docs/appservices.md` 49 and 50, in "Entry point"; the doc comments in `AppMain.cs` (14 and 15), `AppMainOptions.cs` (26) and `UsageException.cs` (5). Of both, a run's own and the process-wide ones: `docs/appservices.md` 54, in "Entry point", and 117 and 118, in "Log lines"; the doc comments in `AppMainOptions.cs` (11, 15, 43 and 89) and `LogLineWriter.cs` (21), and the comment in `EntryRun.cs`'s `Error` (440). Of the process-wide ones: `docs/appservices.md` 63 to 66; the doc comments in `AppMainOptions.cs` (96, 107 and 123) and on `EntryRun` (45), and the comment in its `OnUnobservedTaskException` (362 and 363). Of the default, in an overview: the package's `Description` (`AppServices.EntryPoint.csproj`, 9), its row in `docs/appservices.md` (14) and the root `README.md` (18). Of the Avalonia package, whose options set no writer (decision 6): `AvaloniaDiagnostics.cs` (435, 461, 478, 488, 506 and 533), `AvaloniaDiagnosticsOptions.cs` (207, 243, 278 and 311) and `docs/appservices.md` 238 to 258 and 279. Of past releases: the upgrade notes from `2026.4.1112` and `2026.4.1110` in `docs/appservices.md` (771 to 804). In the `AGENTS.md` files, of both: the root's invariant on the exit codes (192) and `tests/AGENTS.md`'s EntryPoint row (25). Of the process-wide ones: the root's rows on the benign filter (196 and 197) and `tests/AGENTS.md`'s rules on abandoned tasks (41 and 42). Of the Avalonia package's: the root's row on `EntryPointOptions()` (201), `src/AGENTS.md`'s (58 and 61) and `tests/AGENTS.md`'s `AvaloniaUI/` row (22). And test names, in the Guarded-by columns of the root's 194 to 196, 201 and 202, `src/AGENTS.md`'s 57 to 59 and `tests/AGENTS.md`'s 38 |
| `FatalErrorDialog.cs` (213 and 214) and `NativeErrorDialog.cs` (92 and 93) | Each dialog writes to `Console.Error` when it cannot show itself; neither is a report of the entry point's |

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | **`AppMainOptions.Out` and `AppMainOptions.Error`, each a `TextWriter?`, `init`.** Null, the default, is the process's `Console.Out` or `Console.Error`, read at each write and written as today, which the package never flushes; a writer given is used as given, never wrapped or disposed, and flushed after each write (decision 4) | Requirement a. Read at each write, the default follows a `Console.SetOut` or `SetError` made before a run or during it, as today, so `AppMainTests` and every host that redirects the console keep working; never flushed, it leaves a run given no writer as it was, by the maintainer's choice of 2026-12-08. `with` changes one writer and keeps the rest. Wrapped, a writer would lose its own type; disposed, it would close a stream the host still uses |
| 2 | **A report a run makes on its own path goes through its writers.** Its own path is what `AppMain` itself runs, `AnswerVersion`, `Begin`, `Failed` and `End`, on whichever thread: `--version`'s answer on `Out`; on `Error`, a missing version, a usage error, a failure the work lets escape and one after Ctrl+C, `OnFatal`'s throw after a failure, and a callback's throw while the run begins or in the end `End` brings: the start line's, the exit line's and the flush's | Requirement b. These are the run's answers, which an in-process test reads from the writers it gave the run. The path decides, not the thread: `Failed` runs on whichever thread finished the work. A helper both sides reach, `ReportFatal`, `Invoke` and `EndWith`, is handed by its caller which writer to use, unresolved: the run's own path hands its option, an event handler null, and null is the console, read at the write |
| 3 | **A report a process-wide event raises goes to the process's `Console.Error`, as today, by the maintainer's choice of 2026-12-08.** These are what the event handlers report: `OnUnhandledException`, an exception on another thread and `OnFatal`'s throw after it; `OnUnobservedTaskException`, a task exception nobody observed, its filter's throw and the callback's throw; `PressCtrlC`, Ctrl+C's cancellation failing; and, in the end `OnSigterm`, `OnProcessExit` or an exception on another thread brings, the exit line's throw and the flush's. Each live run that hooks such an event still handles it by its own options, as today and as `00001`'s decision 8 has it. This narrows Templates' "every report", and Templates is told so, in a text the maintainer approves, when this plan is approved | Requirement c. Such an event is the process's, raised by the runtime, on whatever thread, while a run's work may still be running. A writer the package does not wrap need not be safe across threads, and a `StringWriter` is not. A task one in-process case abandons is raised into whichever run is hooked in when a collection finds it (`tests/AGENTS.md`), so its report would land in another case's writer. In a process whose `Main` passes no writer, or `Console.Out` and `Console.Error` themselves, the two places are one. A host that wants a crash or an abandoned task's exception somewhere of its own gets it in `OnFatal` or in `OnUnobservedTaskException`; the rest, a filter's or a callback's throw and Ctrl+C's cancellation failing, reach the process's stderr alone |
| 4 | **The text is the same whichever writer**: what the console gets today, written through the writer's `WriteLine`, and then, in a writer the run is given, flushed. An error writer's throw, in its `WriteLine` or its `Flush`, is dropped inside the guard that holds both, as a broken stderr's is today: it changes neither the exit code nor any callback after it, and the next report still tries the writer. An output writer that throws in either fails the run, as a stdout whose write throws does today: neither is guarded, so the throw reaches `AppMain`'s catch, exit 1, its report on the error writer | Requirement d. AppKit writes the same characters for the same exception; whether a process and a test host give one exception the same trace is the runtime's, unmeasured here, and no frame of the caller's is in it, since each run method catches the work's exception itself. Flushed, a report is out of a writer the run is given before any callback runs, as it is out of the console's own writer, which flushes each write, today; a buffering writer a host gives a run would otherwise hold the fatal report while `OnFatal` runs, and lose it if the callback ends the process. A throw from the flush is a throw from the write, delayed by the writer's buffer: an error writer's must cost no exit code, since a report that threw would leave the run with none (`EntryRun.cs`, 423 to 425), and `--version`'s exit code is a script's answer, which an output writer that throws must not turn into success. The console is left unflushed, as today (decision 1), so a host that sets a buffering writer of its own as the console keeps today's behaviour, and `--version`'s exit code stays as it is wherever that writer's flush would throw |
| 5 | **`AppServices.EntryPoint` stays binary compatible with `2026.4.1110` and with `2026.4.1203`**: two `init` members added to the record, nothing removed or changed | The root `AGENTS.md`'s invariant names `2026.4.1110`, when the options were a class of four members; `2026.4.1203`, the last release, holds all six and `LogLineWriter`, and a consumer compiled against either keeps binding |
| 6 | **`AvaloniaDiagnostics.EntryPointOptions()` sets neither writer** | A desktop app has no console of its own to hand a run; its reports reach its log and its dialog through its callbacks |

### The API

```csharp
namespace Bennewitz.Ninja.AppServices.EntryPoint;

public sealed record AppMainOptions
{
    // …
    public TextWriter? Out { get; init; }     // --version's answer; null: Console.Out, read at each write
    public TextWriter? Error { get; init; }   // the run's own reports; null: Console.Error, read at each write
}
```

A run method that is handed its streams passes them on:

```csharp
return await AppMain.RunConsoleAsync(typeof(Program).Assembly, args, work, new()
{
    Usage = Usage,
    Out = output,
    Error = error,
});
```

### Dismissed

- **Every report through the run's writers**, a process-wide event's included, as Templates' decision 3, and AppKit's
  reply to it of 2026-12-07, word it. Dismissed by the maintainer's choice of 2026-12-08: every live run that hooks
  such an event sees it, so its report would be written into each of their writers from whatever thread the runtime
  raises it on, and a task one case abandons would land in another case's.
- **The process-ending report into each live run's writer too, flushed, beside the console.** The same choice: it
  writes, from whatever thread the runtime raises the event on, into a writer the work may be using, a copy into
  every live run's, for a host that `OnFatal` already serves.
- **Each process-wide report through the writers of the run the raising thread's context carries.** A thread started
  where no run was current, and the finalizer thread, carry none, so a report would reach a run's writers one time
  and the console the next.
- **The writers as parameters of `RunConsoleAsync` and its siblings.** A new overload of each, where the
  record already carries what a run is given, and `with` changes one member of it.
- **The writers read once, when the run starts.** A redirection of the console during a run, as a test
  makes, would be missed.
- **A writer a run is given never flushed**, its buffering left to the host. The fatal report's invariant holds it out
  of the run's writer before any callback runs.
- **The console's writers flushed too, when a run is given none, or its error writer alone.** Dismissed by the
  maintainer's choice of 2026-12-08, so that a run given no writer behaves as before. Either would change only a host
  that sets a writer of its own as the console, which no consumer does (ClaudeForge, OpenForge2k and Templates, read on
  2026-12-08): its reports would leave that writer's buffer before any callback, and, with the output writer flushed,
  a `Flush` that throws would turn `--version`'s 0 into 1.
- **A process-wide report written once however many runs see it.** It needs a record of reported
  exceptions shared between runs, against `00001`'s decision 8, to save a line that only overlapping
  runs, in a test host, cost.
- **The caller redirecting the console with `Console.SetOut` and `SetError`.** The console is the
  process's, so runs could not overlap; Templates dismissed it (its `plans/00015`, Dismissed).
- **`OutputWriter` and `ErrorWriter`.** `Console` names its two `Out` and `Error`, which are the
  defaults.

## Limits

- A process-wide report (decision 3) reaches the process's stderr, so neither a test that runs cases in-process nor a
  host that gives a run a writer of its own, over a file say, finds it in that run's writers.
- A host that sets a buffering writer of its own as the console and gives a run none keeps today's behaviour: the
  package does not flush that writer, so a report may wait in its buffer while `OnFatal` runs, and be lost if the
  process ends first (decisions 1 and 4).
- The same text, not the same bytes: a writer's encoding decides its bytes, and a process's console uses its own;
  the line breaks AppKit puts inside a report are `Environment.NewLine`, as are `Exception.ToString`'s, while a
  usage text or an exception's message keeps its own, and only the last is the writer's `NewLine`; and a run's own
  reports and the process-wide ones share a writer only where `Main` passes none, or `Console.Out` and
  `Console.Error` themselves, not writers of its own over the standard streams.
- Whether a process and a test host give one exception the same stack trace is the runtime's (decision 4).
- The package writes to a run's writers only on the run's own path, before its work runs or once the work has
  returned or thrown; a writer the work hands to threads that outlive it is the host's to synchronise, as
  `Console`'s writers already are.
- Two overlapping runs that see one process-wide exception both handle it, each by its own options, so an exception
  on another thread is reported twice, as today (`00001`, decision 8).

## Scope

**In:** decisions 1 to 6 and their tests; the comments that name stdout or stderr (What exists): those of
`--version`'s answer and of a run's own reports, which then name its writers, those of the process-wide ones, which
then name the process's stderr, and those of both, which then name each place, the run's error writer on its own
path and the process's stderr for a process-wide event; `docs/appservices.md`: in "Entry point", a paragraph on `Out`
and `Error`, with The API's example, and the lines of a run's own reports (49 and 50), of both (54) and of the
process-wide ones (63 to 66); in "Log lines", those of both (117 and 118); and a note, "Upgrading from 2026.4.1203",
which says that nothing breaks, that a run given no writer behaves as before, and that the record's `ToString`, as a
record's does, prints the writers it holds, a `StringWriter`'s whole text among them; `src/AGENTS.md`'s and
`tests/AGENTS.md`'s EntryPoint rows; in the root `AGENTS.md`, the invariant on the exit codes, whose fatal report then
goes "on the run's error writer, flushed when the run was given one, or, for an exception on another thread, on the
process's `Console.Error`, before any callback", the invariant on `AppMainOptions`, naming `2026.4.1203` beside
`2026.4.1110`, and an invariant of its own for decisions 2 and 3; `PROGRESS.md`; telling Templates of decision 3 when
this plan is approved, and its version after the release, each in a text the maintainer approves; and a release of
the AppServices family, on his word.

**Out:** Templates' run method, tests and rule (its `plans/00015`); Inspections' CodeQuality rule (its
`plans/00017`); the package's `Description`, its row in `docs/appservices.md` and the root `README.md`, which name
stderr, the default, and stay; the Avalonia package's comments and its sections of `docs/appservices.md`, which name
the entry point's stderr and stay true by decisions 3 and 6; the other `AGENTS.md` lines that name stderr, of the
process-wide reports and of the Avalonia package's, and the test names in the Guarded-by columns (What exists),
which stay true by decisions 1, 3 and 6; the upgrade notes of past releases; the dialogs' own
writes to `Console.Error`; ScopedEditors; and `tests/EntryPointProbe`'s writes to the console, which are on purpose,
and which CodeQuality's BNCQ1013 will report once AppKit raises its pin to the release that brings the rule, to be
suppressed then with that reason.

## Steps

| # | Step | Verified by |
|---|---|---|
| 1 | This plan, committed on its own once approved; Templates told of decision 3, in a text the maintainer approves; `PROGRESS.md` records both | CI green; the message sent as approved |
| 2 | `Out` and `Error` on `AppMainOptions`; `EntryRun` writing what its own path reports through them, each write to a writer the run is given flushed, and what its event handlers report to `Console.Error`, each helper handed by its caller which writer to use, unresolved (decisions 1 to 4 and 6) | `AppMainTests`, each but the `with` test seen red with the line it guards broken: in each kind that has it, `--version`'s answer on the given `Out`; a missing version, a usage error, a failure, one after Ctrl+C, `OnFatal`'s throw after a failure, and a callback's throw at the run's start and in the end `End` brings, each on the given `Error`, the same text the console gets in a run given no writer, and nothing on the console; each flushed out of a given writer that holds what it is given until its `Flush`, so that `OnFatal` finds the fatal report already written; with no writer, each on the console as today, a redirection made during the run followed, and the console's writer never flushed by the run; an exception on another thread, with `OnFatal`'s throw and a callback's throw in the end it brings, a task exception nobody observed, its filter's throw and the `OnUnobservedTaskException` callback's throw, Ctrl+C's cancellation failing, and a callback's throw at SIGTERM and at the process's exit, each on the console and nothing on the given writers, reached through the run's seams, a task's exception through the real event and a collection; a given `Error` that throws from its `WriteLine`, and one that throws from its `Flush` alone, each costing neither the exit code nor a callback after it, and one that throws on its first write alone still getting the report after it, `OnFatal`'s throw after a failure; a given `Out` that throws on `--version` from its `WriteLine`, and one from its `Flush` alone, each failing the run, exit 1, its report on the given `Error`; `with` changing one writer and keeping every other member. `AvaloniaDiagnosticsEntryPointTests`: `EntryPointOptions()` sets neither writer. The console probe's process tests, and its native AOT binary's on CI, unchanged and green |
| 3 | Package validation | A pack with `EnablePackageValidation` against `2026.4.1110` and one against `2026.4.1203`, run by hand, each reporting no break |
| 4 | `docs/appservices.md`, the comments, the `AGENTS.md` rows, `PROGRESS.md` | `repo-conventions check` conforms; CI green |
| 5 | Release the AppServices family at the day's version, on the maintainer's word, through `docs/publishing.md` | Every id in the nuget.org flat container and restored from nuget.org alone, then `PROGRESS.md`'s Published row |
| 6 | Tell Templates the version, for its `plans/00015` step 2, in a text the maintainer approves | Told |
