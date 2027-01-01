# Progress

Work state for Bennewitz.Ninja.AppKit, updated in the same change as the work it describes. What has
stopped changing moves out rather than piling up.

## Resume

The repository grew from Bennewitz.Ninja.AppServices under `plans/00009` step 8 in
Bennewitz.Ninja.Templates: ScopedEditors' history was imported whole, and the two families now share
one solution, one set of pins and one CI. Both families first released from here on 2026-11-10, at
`2026.4.1110`, on the maintainer's word (see Published).

DiffView does not live here. The plan brought it too, and the maintainer took it out on 2026-11-06:
development stays in Bennewitz.Ninja.DiffView, which is not archived.

**Synced to Bennewitz.Ninja.Templates `2026.4.1227`** on 2026-12-30, on the maintainer's word of 2026-12-28, its scope
their choices of 2026-12-24 to 2026-12-26.

- **The shared files are that release's.** `scripts/release-target.cs` and `scripts/repo-conventions.cs` are copied from
  its `templates/bbpkg`. `scripts/assert-packages.cs`, `reference/fetch-reference.cs` and the kit's three MSBuild shields
  already matched, each compared by its git hash, and `reference/README.md` takes the one line that changed.
- **Nothing tied to .NET 11 comes.** Templates is on it; this repository stays on `net10.0` with a .NET 10 SDK (Next, item
  2), for which `check` gives a NOTE naming its 13 projects. Avalonia stays at `12.1.3` and Semi at `12.1.0`.
- **Three pins move**: `Bennewitz.Ninja.CodeQuality` from `2026.4.1126` to `2026.4.1224`, `Bennewitz.Ninja.XamlQuality`
  from `2026.4.1111` to `2026.4.1224`, and `Bennewitz.Ninja.AutoVersioning` from `2026.4.1031` to `2026.4.1202`.
  AssemblyQuality `2026.4.1126` and xunit.v3 `4.0.3` are Templates' already.
  - CodeQuality runs every rule at its default, `BNCQ1011`, `BNCQ1013` to `BNCQ1019` and `BNCQ3003` to `BNCQ3008` for the
    first time. They reported nine findings, all in test projects and none in a package. One `BNCQ3004`:
    `AppServices.Tests` stated no isolation, and states `AvaloniaTestIsolationLevel.PerTest` now, the level it had. Eight
    `BNCQ1013`, on `tests/EntryPointProbe`'s writes to the process's console, which are on purpose, as `plans/00011`
    expected (its Scope): each is suppressed where it stands, with that reason.
  - **XamlQuality's later rules, `BNXQ1012` to `BNXQ1022`, are not run.** No test here names them, and adopting them is a
    change of its own.
- **Central transitive pinning is off**, as Templates' `bbpkg` has it for a repository that publishes. On, a pack lists
  every package pinned here that a project only reaches through another. Of the eight packages one was touched:
  `Bennewitz.Ninja.AppServices.Avalonia` listed `Serilog.Sinks.File` `7.0.0`, which reaches it through
  `Bennewitz.Ninja.AppServices.Logging` and still does. It stopped listing it at AppServices `2026.4.1231`.
  - Off, a headless platform or a Fluent theme pinned above Avalonia raises Avalonia in silence. So
    `tests/AppServices.Tests`, `tests/DesktopProbe` and `tests/ScopedEditors.Tests` reference `Avalonia` themselves. With
    `Avalonia.Headless` alone at `12.2.2` the restore of each fails with `NU1605`, and so does `ScopedEditors.Tests`' with
    `Avalonia.Themes.Fluent` alone there; without the three references each restores, on Avalonia `12.2.2`. Only the
    comments keep the reference in a project: no test fails when one is removed, or when a project added later takes the
    headless platform without it.
- **A lesson another repository could use goes to the Templates session**, which passes it on to its list. The root
  `AGENTS.md` says so in Templates' words, where it sent Avalonia's to the XamlQuality session; `src/AGENTS.md` and
  `tests/AGENTS.md` say which lists to open before a change, and how to list their entries.
- **`check` holds what a session loads from each folder to 40 KB**, and three are larger, so `.github/repository.json`
  records their sizes, each with its reason: 55 for the root, 83 for `src` and 44 for `tests`. Only the maintainer raises
  one after this. `src/AGENTS.md` was divided the same day, in a change of its own (below).
- **Kept on purpose**: `docs/publishing.md` stays in this repository's words and with its own measurements, which now say
  what Templates' text says too, that a restore lists versions from the flat container; it gains the indexing times of
  AppServices `2026.4.1210`, 33 to 57 minutes. The four `BNCQ1012` suppressions in the packages, the one in
  `LogLineFormTests` and the two `BNCQ1009` in the tests stand, each with its reason beside it.
- **Verified on Windows**:
  - the Release build, not incremental, with warnings as errors, 0 warnings;
  - 2529 tests, 2513 passed and 16 skipped, the same 16 by name as before;
  - `check` conforms;
  - the trimmed publish matches its baseline, 3 expected warnings and none new;
  - the eight packages packed before and after and their nuspecs compared, where the one dependency above is the only
    difference, and every project under `src` and `tests` resolves the same packages but for the three pins.

No package changed in what it does, so the sync released nothing.

**`reference/` holds read-only checkouts of the upstream sources at the pinned versions** from
2026-11-16, by the maintainer's choice: every repository that reads upstream library sources keeps
them pinned there, so an agent greps the exact version the build uses instead of fetching single files
through `gh api`. `reference/fetch-reference.cs` merges DiffView's and XamlQuality's scripts of that
name, and fetches each source at the commit its packages' nuspecs record for the pinned version,
ClaudeForge's idea. `reference/sources.json` lists Avalonia 12.1.3 (`src` and `tests`),
Avalonia.Controls.DataGrid 12.1.2 and Semi.Avalonia 12.1.0 (`src`). The script, its manifest, the
README, `AGENTS.md` and three MSBuild shields are tracked; `.gitignore` ignores the checkouts, through
`/reference/*/` then and `/reference/src` since 2026-11-23 (below), and the script fetches nothing until
git ignores each one. It builds under the shields with
the settings its `#:property` lines state, so it builds alike in any repository that keeps it.
Verified on Windows:

- a fresh fetch of all three in 43 s, each HEAD the commit its nuspecs record, every text file LF,
  and each checkout's own `git status` clean;
- `off-pin` for an edited pin record and for a moved HEAD, each fetched again by `--update`;
- exit 2 for each usage error, a `dir` outside `reference/`, a tag without `{version}`, a package
  nothing pins, packages that disagree on version or on commit, a `url` the nuspecs contradict, and
  `.gitignore` without the line;
- the same pins with the global packages folder empty, read from nuget.org;
- a commit pin, a tag, a `local` sibling, and a sibling that lacks the pin, which falls back to the
  url;
- in a throwaway repository without central package management, Semi.Avalonia 12.1.0.1 from a csproj,
  fetched at the commit its nuspec records, and refused once a second csproj pins 12.1.0;
- a warning planted in the script fails its build under the shields, and this repository's analyzers
  never reach it;
- the solution's build with warnings as errors, and `check`, which conforms.

Nothing ships, and neither family's packages changed.

**Templates is the reference kit's canonical home** from 2026-11-17, by the maintainer's word
(JanusMael/Bennewitz.Ninja.Templates#108). There the checkouts live under `reference/src/<name>`,
ignored by the one line `/reference/src`, and on Windows the script refuses to fetch until long paths
are enabled. JanusMael/Bennewitz.Ninja.Templates#109, merged on 2026-11-19, makes
`repo-conventions check --repo` require that line of a repository that keeps the kit, and Templates
released it in its `2026.4.1119` the same day.

**This repository took that layout on 2026-11-23**, by the maintainer's choice of 2026-11-17, in a pull
request of its own and one change, JanusMael/Bennewitz.Ninja.AppKit#51. Before it, Templates'
`check --repo` reported three findings here: `drift` on `scripts/repo-conventions.cs` and on
`reference/fetch-reference.cs`, and `reference` for the missing line.
- `reference/fetch-reference.cs`, its three shields and `scripts/repo-conventions.cs` are Templates'
  `v2026.4.1119` copies, byte for byte. This repository's own `check` fails without the last.
- `.gitignore` holds `/reference/src` in place of `/reference/*/`, each `dir` in `sources.json` is under
  `reference/src/`, and the three checkouts moved there. The script reports each `present` at its pin.
- `reference/README.md` and `reference/AGENTS.md` take Templates' account of the layout, the long paths
  and the shields, beside this repository's own sources, and the root `AGENTS.md` names the folder.
- **Verified on Windows.** `check` conforms. It fails on `reference` with the ignore line removed, and
  takes `/reference/*/` in a checkout, where git is asked and ignores the folder: only an API read, as
  `check --repo` makes, needs the line itself. `LongPathsEnabled` was already 1 here. Once the change
  merged, `check --repo JanusMael/Bennewitz.Ninja.AppKit`, which reads GitHub, conformed, and Templates
  was told.

Three repositories took the script from here before Templates became its home:
- DiffView (JanusMael/Bennewitz.Ninja.DiffView#59), whose CI ran it on Linux, macOS and Windows, where
  this repository had measured it on Windows alone;
- Inspections (JanusMael/Bennewitz.Ninja.Inspections#145), where `--update` migrated its old one-line
  records;
- ClaudeForge (JanusMael/ClaudeForge#166), with Semi.Avalonia 12.1.0.1.

A checkout reached through a symbolic link was never accepted under `/reference/*/`, whatever its form:
git refuses a pathspec beyond a link, and the script exited 2. The `reference/src` layout, which
Templates tests, accepts one.

**XamlX joined `reference/` on 2026-12-11**, by the maintainer's word that day. It is Avalonia's XAML
compiler, which Avalonia keeps as its submodule `external/XamlX` and builds into the Avalonia package's
build task and source generator, so the Avalonia checkout held none of it, and `plans/00010` could not
read from source whether a host's compiled include builds a theme file whose root is an internal type
of the package's own. No package pins it, so its entry names a `ref`, as Templates' kit provides for
such a source: the commit the submodule records at Avalonia 12.1.3, `d7e37ca`, fetched with `src` and
`tests`. The script is unchanged, Templates' copy. It cannot see a raise of Avalonia leave XamlX
behind, so `reference/README.md`, the manifest's comment and the root `AGENTS.md`'s checklist for a
dependency's version each say to set the `ref` by hand. Verified on Windows:
- `--status` reported XamlX `missing` and exited 1 before the fetch, and the fetch took 3 s;
- the checkout's HEAD, its pin record and the commit Avalonia's `ls-tree` prints are each `d7e37ca`,
  and its own `git status` is clean;
- its 178 files are as upstream committed them, 7 of them CRLF, none converted;
- all four sources then report `present`, and `check` conforms.

**ScopedEditors runs `BNXQ1009` and `BNXQ1010`** from 2026-11-09, by the owner's choice, in
`tests/ScopedEditors.Tests/Accessibility/GeneratedRowRuleTests.cs`: the rows a list generates are
named by what they show and draw a background of their own. Each reads the strict enum's `ComboBox`,
the one such list, with the package's assembly loaded, and requires something inspected and nothing
skipped. Canaried: the row's `TextBlock` wrapped in a `Border` fails `BNXQ1009` alone, and the rows'
`Background` set to `{x:Null}` fails `BNXQ1010` alone. XamlQuality's other unadopted rules,
`BNXQ1003` to `BNXQ1006` and `BNXQ1008`, were measured the same day and inspect nothing here: no
control themes or templates, no key bindings, no fixed or zero-size grid slots. Tests only; no
package changes.

**`plans/00005`, a tooltip on every input control, shipped in ScopedEditors and AppServices
`2026.4.1116`** (approved 2026-11-16; its steps 2 to 6, see Published). XamlQuality rises to
`2026.4.1111`, test-only, and ScopedEditors runs its
`BNXQ1011` in `tests/ScopedEditors.Tests/Accessibility/AxamlTooltipCoverageTests.cs`: 12 input controls
inspected, nothing skipped, nothing found, where ten had no tooltip. Each of
`PropertyEditorWrapper.axaml`'s six value inputs shows the property's `Description`, or its
`DisplayName` when that is missing or blank, through `FirstNonBlankConverter`, new and public in the
Avalonia package, and sets `ToolTip.ShowOnDisabled`, so a locked row shows it too.
`Controls/PropertyEditorWrapperTooltipTests` reads it off a rendered row of each editor, editable and
locked, with a description, without one and with a blank one. Browse, a string array's ×, its new-item
box and Add take four new `WrapperStrings` keys: `TipBrowse`, `TipRemoveItem`, `TipNewItem` and
`TipAddItem`. AppServices has no markup for the rule to read: there, `FatalErrorDialog` and
`NonFatalNoticeDialog` give Close, Copy to Clipboard and the details box a tooltip each, and
`DialogAccessibilityTests` requires one of every control its walker requires a name of. Each guard was
seen red with its defect planted, and green once it was removed:

- a value input's tooltip removed fails `BNXQ1011` and the rendered row;
- a fixed control's removed fails `BNXQ1011` alone;
- the first again, with a `CheckBox` style's tooltip setter planted, fails `BNXQ1011` on `Skipped`;
- a tip bound to `Description` alone, `ShowOnDisabled` dropped, or a blank description taken, each
  fails the rendered rows alone;
- a new key read past the resolver fails `EveryKeyIsOverridable`;
- a dialog's tooltip removed, Close's in one and the details box's in the other, or Copy's made blank,
  fails that dialog's tooltip test alone.

Build with warnings as errors, 658 tests (643 passed, 15 skipped as before), the trimmed publish (3
expected warnings, none new) and `check`, which conforms, pass on Windows. Checked again
independently, on top of `plans/00004`: 734 tests (719 passed, 15 skipped), and four canaries of the
checker's own, each red, in the markup, the converter and a dialog. Package validation reports
no breaking change in the three ScopedEditors packages against `2026.4.1110`, nor in AppServices'
`.Avalonia` against `2026.4.1113`, and reports a break planted in ScopedEditors' `.Avalonia` as
`CP0002`. `docs/scopededitors.md` gains "Upgrading from 2026.4.1110". **`AvaloniaDialogService`'s
dialogs are left out** (decision 6): their eleven buttons and their `TextBox` have no tooltip, and no
test could build them then, for their names either; `plans/00007` takes them in. Both families released it at
`2026.4.1116` on the maintainer's word of 2026-11-16, and Templates was told the version that day.

**`plans/00002`, the UI-thread exception hook, shipped in AppServices `2026.4.1112`** (approved
2026-11-11; its steps 2 to 6, see Published). `InstallAvaloniaHooks()` installs a handler on the UI thread's
`Dispatcher.UnhandledException`, on by default and off with `HandleUiThreadExceptions = false`. It
marks every exception handled, logs a benign one at Debug, and logs any other at Error and shows it
in a `FatalErrorDialog`, one dialog at a time; a repeat is counted rather than logged, with a count
line when its dialog closes and when `FlushLog` runs. `AvaloniaDiagnosticsOptions.IsBenignException`
is the one filter: the handler reads it, and `EntryPointOptions()` passes it on as
`AppMainOptions.IsBenignException`, which keeps a benign task exception nobody observed off stderr
while the callback still receives it. `AppMainOptions` is a `sealed record`. The rule that applies a
filter, the plan's decision 3, is copied into each package as an internal `BenignExceptionRule`, and
both copies are held to one table, `tests/AppServices.Tests/BenignExceptions/BenignExceptionTable.cs`.
Each new test was seen red with the code it guards broken on purpose. One rule has its code and
comment for its only guard: that `ResetForTests` leaves the dispatcher recorded at install, never
`Dispatcher.UIThread`. No headless test can tell the two apart, since a dispatcher the session has
moved past runs no more jobs (measured). Build with warnings as errors,
559 tests (544 passed, 15 skipped as before), and `check`, which conforms, pass on Windows. Package
validation against `2026.4.1110` reports no breaking change in `.EntryPoint` or `.Avalonia`, and
reports a planted one (`CP0002`); the native AOT probe publishes on win-x64 without a warning and
passes its contract there, and CI's `aot-linux` covers Linux. **A change of behaviour for an app
with a UI-thread handler of its own:** `docs/appservices.md`, "Upgrading from 2026.4.1110", gives the
cost and the three ways out.

**Avalonia reports each UI-thread failure a second time, and the package knows it.** Its 12.1.3
`DispatcherOperation.InvokeCore` puts a posted job's exception in the job's task before
`UnhandledException` sees it, and nothing reads that task, so the runtime raises the exception again,
at whichever later collection finds the task, as a task exception nobody observed (traced in a test
run on 2026-11-11). CI's Windows run caught it in the tests: the handler's tests left those exceptions
behind, and the web probe's run reported one on its stderr. They now collect them before each test
ends (`tests/AGENTS.md`). In an app that `AppMain` runs with `EntryPointOptions()`, every failure,
each repeat included, would have been logged again at Warning and written on stderr. By the
maintainer's choice of 2026-11-11, the handler remembers, weakly, each exception it handles, and
`EntryPointOptions()` keeps that second report off stderr and out of the log (see Drift); since
`plans/00003` it remembers every exception the dispatcher reports, whoever handles it. Every row of
the shared table is thrown for real inside an `AppMain` run and its second report collected there, and
each of seven planted breaks turns a test red.

**Avalonia and drivable-UI lessons go to Inspections** from 2026-11-12, by the maintainer's choice, and since the
sync of 2026-12-30 through the Templates session (above).
Four went to the XamlQuality session that day, for `docs/avalonia-gotchas.md`, each read in Avalonia
12.1.3's source or seen in this repository's tests: its second report of a UI-thread exception; a
posted job's cancellation, reported as a failure twice; a post to a dispatcher that has shut down,
dropped without a word; and `Dispatcher.UIThread`, read on another thread before any dispatcher
exists, binding the UI thread there. A correction went with them: the second report was seen in a
run hosting a headless session, not in an application on a real platform. All of it is in
JanusMael/Bennewitz.Ninja.Inspections#139, merged on 2026-11-13. `plans/00004`'s headless-dispatch hang
went the same way: Inspections reproduced it on Windows 11 and WSL 2 and put it in
`docs/avalonia-gotchas.md` (JanusMael/Bennewitz.Ninja.Inspections#148, 2026-11-19), and CodeQuality's
`BNCQ3002`, merged in JanusMael/Bennewitz.Ninja.Inspections#149 and released in its `2026.4.1126`,
reports such a wait: over this repository it reports the wait at `89307bf`, before the fix, and nothing
at `3a25858`.

**ScopedEditors runs `BNAQ1005`** from 2026-11-12, by the maintainer's choice, so both families'
tests run `BNAQ1001` to `BNAQ1005`; until then nothing checked what ScopedEditors' compiled assemblies
grant. A stray grant planted in `ScopedEditors.Abstractions` failed it alone, 1 test of 270.
CodeQuality came with the `2026.4.1111` sync at its defaults, the family's decision of 2026-11-10, so
`BNCQ1001` stays off where `BNAQ1001` already holds; `BNAQ1006` stays unadopted.

**`plans/00003`, task exceptions nobody observed shown as UI-thread failures are, shipped in
AppServices `2026.4.1113`** (approved 2026-11-12; its steps 1 to 5, see Published). ClaudeForge asked for it: a wrapper of its own
around the callback cannot tell Avalonia's second report apart, so one failure could show two
dialogs. `AvaloniaDiagnosticsOptions.ShowUnobservedTaskExceptions`, on by default and separate from
`HandleUiThreadExceptions` by the maintainer's choice, has `EntryPointOptions()`' callback log a task
exception nobody observed, when not benign, at Error and show it in a `FatalErrorDialog`, through the
UI-thread handler's gate and repeat table. The dialog is posted from the finalizer thread to the
dispatcher `InstallAvaloniaHooks()` recorded. Off, it is logged at Warning with no dialog, as in
`2026.4.1112`. `InstallAvaloniaHooks()` subscribes the handler while either switch is on, and the
handler remembers every exception the dispatcher reports, so Avalonia's second report is known in an
app with a UI-thread handler of its own too. On that path alone, an exception that is nothing but
cancellations is benign, by the maintainer's choice: logged at Debug, shown nothing, kept off stderr.
Build with warnings as errors, 649 tests (634 passed, 15 skipped as before), and `check`, which
conforms, pass on Windows. Each new test was seen red with the code it guards broken on purpose: 18
of 19 planted breaks turned the tests aimed at them red. The 19th, posting to `Dispatcher.UIThread`
read on the finalizer thread once the hooks are installed, survived and is equivalent there, since
`Dispatcher.UIThread` is then the UI thread's dispatcher from any thread (measured: the dialog still
opened on the UI thread); falling back to it before they are installed turned
`Before_InstallAvaloniaHooks_a_task_exception_is_logged_and_not_shown` red. That nothing is shown once
the app has shut down rests on Avalonia 12.1.3's `Dispatcher.InvokeAsyncImpl`, which enqueues nothing
for a dispatcher that has shut down and aborts the post without a throw (read in its source): no test
shuts down the headless dispatcher, which every later test shares. Package validation against
`2026.4.1112`, packed as the next day's build, reports no breaking change in `.EntryPoint` or
`.Avalonia`. `docs/appservices.md` gains "Upgrading from 2026.4.1112".

**`plans/00004`, a smoke run that fails on a task exception nobody observed, shipped in AppServices
`2026.4.1116`** (approved 2026-11-16; its steps 1 to 6, see Published). The maintainer chose it on
2026-11-13, through `choices` in the Templates session: a smoke run proves a build by its exit code,
and a background failure no collection found before the run ended never reached it.
`AvaloniaDiagnosticsOptions.FailOnUnobservedTaskExceptions`, off by default, has `InstallAvaloniaHooks()`
subscribe a handler to the lifetime's `Exit`. There `GC.Collect` and `GC.WaitForPendingFinalizers` run
twice, and an exit code of 0 becomes 1 when `EntryPointOptions()`' callback has counted, from the
start of the run and whatever `ShowUnobservedTaskExceptions` says, a task exception nobody observed
that is not benign. Avalonia's second report and a benign exception are not counted, a code the app
set is kept, and a lifetime without `Exit` gets a Warning. `AppMain` is unchanged.
`tests/DesktopProbe`, an Avalonia app on the headless platform run as a child process, proves
Avalonia's own wiring: `StartWithClassicDesktopLifetime` runs there, and with the switch on, a task
abandoned once its window opened, and found only by the handler's collection, makes the run exit 1
with the exception on stderr; with it off, a reported one leaves 0. The handlers took 4.4 to 5.3 ms
at exit in a run with nothing to report, 48.8 to 58.6 ms in one whose exception that collection
found and reported, and 0.1 to 0.2 ms with the switch off (five runs each, Windows, Release,
2026-11-16). Build with warnings as errors, 725 tests (710 passed, 15 skipped as before), and
`check`, which conforms, pass on Windows, in the local order and in CI's (see Drift). Each of 13
planted breaks turned the tests aimed at it red.
Package validation against `2026.4.1113` reports no breaking change in `.EntryPoint` or `.Avalonia`,
and reports a planted one (`CP0002`). `docs/appservices.md` gains "Upgrading from 2026.4.1113".
Templates took it in JanusMael/Bennewitz.Ninja.Templates#103 and released it in its `2026.4.1116`:
`bbavalonia` sets `FailOnUnobservedTaskExceptions = App.Smoke` beside its other two switches. On a
generated app run with `--smoke`, a task exception nobody observed exits 1, a cancellation exits 0, and
so does the first with the line set to false.

**`plans/00007` and `plans/00008` shipped together in AppServices `2026.4.1130`** (approved 2026-11-17;
see Published), built as one body of work so that every breaking change came in one release, by the
maintainer's word: "if we are gonna break things lets do them all at once". ClaudeForge's session was
told the same day, `plans/00007` step 8 and `plans/00008` step 5, and XamlQuality given ten Avalonia
findings from these and `plans/00009`, each in a text the maintainer approved. Inspections put all ten in
its `docs/avalonia-gotchas.md` (JanusMael/Bennewitz.Ninja.Inspections#163, merged 2026-12-01). ClaudeForge
took it in JanusMael/ClaudeForge#191, open on 2026-12-01. `plans/00007` step 5, which
adds tests and rules and changes no public API, came after the release, on AssemblyQuality `2026.4.1126`
(below).
- `plans/00007` makes `AvaloniaDialogService`'s six dialogs window classes a test builds. It then gives
  every window the package builds names, tooltips, automation ids, and colours from `AppServices.*`
  keys for Light and Dark, and renames the code pane's keys to `AppServices.CodeBlock*`.
- `plans/00008` lets a host replace every string those windows show, through `DialogStrings.Resolver`.
  `IDialogService.ShowConfirmAsync`'s labels default to null, meaning the host's words, and
  `FatalErrorDialog.DefaultMessage` goes.
- `plans/00006`, the theme switch, waits for both, and is revised to build on them.

**`plans/00007` step 2: the six dialogs are window classes a test builds.**
- **The classes.** `AlertDialog`, `MessageAlertDialog`, `ConfirmDialog`, `MessageConfirmDialog`,
  `InputDialog` and `UnsavedChangesDialog` are internal and sealed, in `Dialogs/`. Each builds what its
  method built and exposes its answer as `Result`. The helpers that render a `DialogMessage` and a
  category's header moved with them, to `DialogMessageContent` and `DialogChrome`. A script that compares
  the old file's lines with the new files' accounts for every line the move changed: initializers become
  statements, locals become properties, calls take their class's name.
- **The seam.** Each method of `AvaloniaDialogService` asks `FindOwner` for the window to show over. With
  none it returns its answer for no window; otherwise it shows its dialog over that window with
  `ShowDialog` and returns `Result`. `FindOwner` is the main window of the running application's desktop
  lifetime, unless a test replaces it.
- **The tests.** `DialogWindowTests` drives each dialog alone: each button, Enter and Escape where they
  are wired, and a close without a button. `AvaloniaDialogServiceTests` drives each method end to end
  over a shown window. With no owner, each method, the pickers included, answers at once and opens no
  window.
- **Seen red.** 36 of 38 planted breaks turned the tests aimed at them red, one at a time, each run
  against the two classes. The two that survived are under Drift: the input box's own Enter branch,
  which its OK button's default repeats, and the seam's default reading the running application.
- **Unchanged surface.** Package validation against `2026.4.1116` reports no breaking change in
  `.Avalonia`, and reports a public member planted internal as `CP0002`. The Avalonia package's public
  surface, listed by reflection before and after, is the same 65 lines, but for the build stamp
  AutoVersioning writes into every build.
- **Verified on Windows.** Build with warnings as errors, 806 tests (791 passed, 15 skipped as before),
  and `check`, which conforms.

**`plans/00007` step 3: names, tooltips and ids, and the 📋 and ↗ buttons.**
- **Every interactive control in the eight windows** has a name its automation peer reports, a tooltip
  and an automation id unique in its window: the six dialogs, and `FatalErrorDialog` and
  `NonFatalNoticeDialog`, which gain ids. An id is `Dialog` and the control's role, from
  `DialogAutomationIds`, and a role a message repeats is numbered from its second, `DialogCopyPath2`. The
  input box is named by its prompt. The new tooltips are `DialogTips`, in `plans/00008`'s defaults.
- **The 📋 after a path and the ↗ after a link are buttons** in their text block's line. Each has a
  transparent fill, no border, no padding, no minimum size and the text's weight. The styles the message
  renderer adds to its window keep a theme from filling one pointed at or pressed. Tab reaches each,
  Enter and Space press it, and UI Automation invokes it. A ↗ hands its link to
  `DialogMessageContent.OpenLink`, which a test replaces.
- **The tests.** `DialogAccessibilityTests` walks every window in `DialogWindows`, the tests' table of
  windows, reading each name from the control's peer: a name with no symbol in one the package gives, a
  tooltip, and an id unique in its window, each window's ids pinned. A window class the package declares
  that the table lacks fails. `DialogGlyphButtonTests` runs in each window that shows a message. There a
  click through the headless mouse, Enter, Space and UI Automation's invoke each make a 📋 copy its path
  and a ↗ hand its link to the opener. Tab reaches each, two clicks select no text, and a 📋 says
  "Copied!" and keeps its name. Enter on a focused 📋 copies and leaves a confirmation open. Under Semi,
  which `AppServices.Tests` now references and a test adds to its own application, each glyph button is
  as big as its glyph, no taller than a line of its text and drawn at the text's weight. It stays
  unfilled pointed at and pressed, by the mouse or by Space.
- **Measured first, as the step asks**, on the headless platform under Semi and with no theme:
  - a button's and a text box's peers report their automation name;
  - a selectable text block's peer reports its text, U+FFFC where each inline control sits, and ignores
    an automation name;
  - an `InlineUIContainer`'s child is in its text block's logical tree, shown or not;
  - Tab reaches a button in a text block's line with nothing set;
  - a click on a glyph button selects no text, nor does a press dragged off it.
- **Seen red.** Each of 30 planted breaks turned the tests aimed at it red, one at a time, each run
  against the two classes:
  - a name, a tooltip or an id removed: a glyph's name, the input's, a message's tooltip, an alert's OK,
    Don't Save's id and the fatal dialog's Close;
  - a symbol in a name: 📋 before a copy button's words, ↗ after an open button's, and 📋 kept in the
    notice's Copy to Clipboard;
  - an id repeated, by hand or by a role left unnumbered, and the code pane's text given the text's id;
  - a glyph made a text block again, its press let through to its text block, no tab stop, a null fill,
    and the theme's minimum height, padding, border or weight left on it;
  - the styles that clear the fills removed, both, the pressed one alone and the pointed-at one alone;
    the fills cleared to null; the unsaved-changes prompt left without them;
  - a copy that copies nothing, an open that hands the opener nothing, a 📋 that never says "Copied!"
    and one renamed by it;
  - a window class left out of the table.

  Two survived the first run, and each led to a check:
  - the theme's padding, which Semi gives a button on its left and right alone, so that no height shows
    it, now fails a test that a glyph button is as big as its glyph;
  - the pressed style removed alone, since a press by the mouse is pointed at as well, now fails a press
    by Space.
- **Unchanged surface.** The Avalonia package's public surface, listed by reflection, is the same 65
  lines as step 2's but for the build stamp: the ids, the tooltips and the opener are internal.
- **Verified on Windows.** Build with warnings as errors, 873 tests (858 passed, 15 skipped as before),
  and `check`, which conforms.

**`plans/00007` step 4: the dictionary, its keys, the destructive states and the merge.**
- **The keys.** `DialogColors`, internal, is a resource dictionary whose Light, Dark and Default theme
  dictionaries declare the ten `AppServices.*` keys with the plan's values, the Default holding the Light
  ones. Every colour a window shows is read through `DialogColors.Brush`, a dynamic resource, so an open
  window follows a change of theme. The unreachable `#888888` went, and step 3's transparent fill is
  `DialogColors.NoFill`, so nothing outside the dictionary's type makes a colour or a brush.
- **The breaking change.** The code pane reads `AppServices.CodeBlockBackgroundBrush` and
  `AppServices.CodeBlockBorderBrush`, and no longer `AppCodeBlock*`. The commit is marked `!`, and
  `docs/appservices.md` gains "Dialog colours", the keys and how a host overrides one, and "Upgrading
  from 2026.4.1116", which also names the colours in Dark and step 3's buttons.
- **The destructive states.** A destructive button takes its fill and label from its keys. Two styles
  `DialogChrome` adds to its window paint the button's `PART_ContentPresenter`, fill and label, pointed at
  and pressed, the pointed-at style first, so a press by the mouse, which is pointed at too, takes the
  pressed fill.
- **The merge.** `DialogColors.Brush`'s first call in an application inserts a new instance at index 0 of
  the application's merged dictionaries, unless the merged dictionaries hold one already. A window that
  reads no key merges nothing: `ConfirmDialog`, `InputDialog`, `FatalErrorDialog`, `NonFatalNoticeDialog`,
  and an `AlertDialog` that is not an error.
- **The tests.** `DialogColorTests`, 53:
  - each key declared for Light, Dark and Default, with the plan's value, and nothing else declared;
  - each measured colour against its stand-in window, and the destructive label on each of its fills in
    both themes;
  - each window that reads a key, shown, takes each colour from the package's dictionary in Light, Dark
    and Light again, and the Light colours under a theme variant that inherits neither; with a host's
    colours, which differ between the themes for every key, it follows each change, a destructive
    button's pointed at and pressed included;
  - under Semi, in Light and in Dark, a destructive button filled from its keys at rest, pointed at,
    pressed by the mouse and pressed by Space, its label white throughout, and under a style that paints
    a button's label as Fluent's does, its label still white;
  - a host's keys win, declared among the application's own resources, or in a dictionary it merges
    before the first dialog or once one is open;
  - building each window that reads a key twice merges one dictionary, at index 0; a second application
    gets an instance of its own; a window that reads no key merges nothing; and every window in
    `DialogWindows` has its row in the tests' table of colours.
- **Seen red.** Each of 25 planted breaks turned the tests aimed at it red, one at a time, each run
  against the class:
  - in the dictionary: a value changed, a key missing from Dark, the Default holding Dark's values or
    missing, and a Dark link and a destructive label below their contrast;
  - in the merge: one instance shared between applications, the merge remembered by a flag, the
    dictionary merged last, a new one for every key read, and none merged at all;
  - in the windows: the header glyphs' keys swapped, the alert's glyph given the warning colour, a link's
    literal colour back, the code pane reading the old key, the 📋 given the link colour, a path's colour
    dropped, and the fatal dialog reading a key;
  - in the destructive states: either style removed, the two in the wrong order, the label left to the
    theme, and a fill read once and never followed, at rest or in a state;
  - a window left out of the tests' table of colours.

  As designed, two were each caught by one test alone: the label left to the theme by the style that
  paints a button's label as Fluent's does, and a state's fill read once by the host's colours. The test
  of a theme variant that inherits neither Light nor Dark came after that run: the Default dictionary
  given Dark's values, and removed, each planted again, turned it red in every window.
- **Unchanged surface.** The Avalonia package's public surface, listed by reflection, is the same as step
  3's but for the build stamp: the dictionary, its keys and its helper are internal.
- **Verified on Windows.** Build with warnings as errors, 926 tests (911 passed, 15 skipped as before),
  and `check`, which conforms.

**`plans/00008` step 2: `DialogStrings`, ahead of `plans/00007` step 5.**
- **The strings.** `DialogStrings`, public and static in the Avalonia package's `Localization/`, holds
  `plans/00008`'s 34 keys, each a property named for its key, read through `Resolver` when its window is
  built. Every string the eight windows show that no caller passes is one of them, and so are the
  pickers' titles when a caller passes none, the fatal dialogs' titles and message, and a confirmation's
  labels when its caller passes none. Step 3's `DialogTips` went into it. A string that carries a value
  takes it as `{0}`, put in with the current culture.
- **The two breaking changes**, marked `!`. `IDialogService.ShowConfirmAsync`'s labels default to null,
  which the service shows as `LabelConfirm` and `LabelCancel`, and `FatalErrorDialog.DefaultMessage` is
  gone, `TextFatalError` in its place. `docs/appservices.md` gains "Dialog strings" and three lines under
  "Upgrading from 2026.4.1116".
- **A host's strings that fail.** A resolver that throws, or gives null or blank text, or a text whose
  `{0}` cannot be filled, gives that string its default, and the first failure of each key is logged at
  Warning, through a write that swallows a logger's throw. A key given back gives its default, unlogged.
- **The tests.** `DialogStringsTests`, 29:
  - the walk: each window in `DialogWindows`, built under a resolver that marks every key and with each
    📋 pressed, shows no word but the host's and its caller's, and shows the keys `KeysShown` pins for it;
    every window has its row, and every key is shown in a window or held by a test of its own;
  - outside a window: each picker's title, the fatal dialogs' titles before and after the application is
    named, their message, and a confirmation's labels through the service and through the contract, with
    labels and without;
  - the failures: each of decision 4's, one Warning for each key, none for a key given back, and the fatal
    dialog built when the logger throws as well;
  - every key with a property and `plans/00008`'s default, each property asking for its own name; no
    default naming a product; and a change of the host's words reaching the next window, while an open
    one keeps its own, a 📋's "Copied!" included.

  `DialogWindows` names each string its rows pass, and lists them as `Given`.
- **Seen red.** Each of 33 planted breaks turned the tests aimed at it red, one at a time, each run
  against the class:
  - in a window: the alert's OK, the notice's close tooltip, the fatal dialog's details help, a 📋's
    "Copied!" and the input dialog's Cancel left English, and a code pane's tooltip read from the text's
    key;
  - outside one: the folder picker's title left English, and the save picker's title given ignored; the
    fatal dialog's title, the native one's before and after the application is named, the handler's
    message and `ShowFatalErrorDialog`'s left English, and a message given ignored; the contract's and the
    service's confirm label defaulting to "Confirm", the cancel label for none left English, and a label
    given ignored;
  - the failures: a resolver's throw let through, null taken for blank, blank text shown, every failure
    logged, a key given back logged or shown, a placeholder's `FormatException` let through, a logger's
    throw let through, and `ResetForTesting` forgetting no failure;
  - the keys: a default changed, a property reading another key, a default naming a product, a string read
    once and kept, the 📋's name filled from the link's key, and "Copied!" read when the 📋 is pressed
    rather than when its window is built.
- **The surface.** Package validation against `2026.4.1116` reports `CP0002` for the removed
  `FatalErrorDialog.DefaultMessage` in `.Avalonia`, and nothing in `.Abstractions`, since it cannot see a
  parameter's default or its nullability; the commit is marked `!` for both. The Avalonia package's public
  surface, listed by reflection, gains `DialogStrings` and loses `DefaultMessage`, and the service's two
  `ShowConfirmAsync` take null labels by default; the rest is step 4's but for the build stamp.
- **Verified on Windows.** Build with warnings as errors, 955 tests (940 passed, 15 skipped as before),
  and `check`, which conforms.

**`plans/00007` step 6 and `plans/00008` step 3: the docs, ahead of `plans/00007` step 5.**
- **`docs/appservices.md`**, every AppServices package's README, gains "Dialog names and ids": the
  automation id of every control in the eight windows, how a role a window repeats is numbered, what
  names each control, and that Enter on a focused 📋 or ↗ presses it. "Dialog colours" and "Dialog
  strings" gain the limits the plans give that a host meets: a dialog takes the application's theme,
  whatever its owner's; the 📋 and ↗ take the theme's fills where its button names its presenter
  otherwise; a host's words go into names as given; the windows lay out left to right; and every key is
  permanent. "Upgrading from 2026.4.1116" gains the names, tooltips and ids.
- **The root `AGENTS.md`** holds the windows' colours and their strings as AppServices invariants, each
  with the tests that guard it, and its account of the Avalonia package names both plans.
- **Unchanged surface.** Package validation against `2026.4.1116`, run again on `a0f43fe`, reports
  `CP0002` for the removed `FatalErrorDialog.DefaultMessage` in `.Avalonia` and nothing else, and nothing
  in `.Abstractions`, as at step 2.
- **Verified on Windows.** Build with warnings as errors, `check`, which conforms, and
  `PackageMetadataTests`, which read the packed README, 6 passed.

**`plans/00009`, log lines in the family's form, approved 2026-11-24, shipped in AppServices
`2026.4.1130`** (see Published). Templates was told the version and the API the same day, its step 8, in
a text the maintainer approved, and took it in JanusMael/Bennewitz.Ninja.Templates#129: every template
pins `2026.4.1130`, `bbconsole`, `bbweb` and `bbapi` pass `Log.Information` as `WriteLogLine`, and
`bbavalonia` takes both lines from `EntryPointOptions()`. Templates released it in its `2026.4.1201` on
2026-12-01, completing its `plans/00014`.
- **What it answers.** Bennewitz.Ninja.Templates' `plans/00014`, approved by the maintainer on 2026-11-23,
  gives every line the family logs one form: an `[Area.Kind]` tag and then camelCase pairs, free text
  quoted by hand, an enum passed as its name, no `:l`, every sink rendering `{Message:lj}`, and no secret
  or document text in a value. Its decisions 5, 6 and 8 ask this repository for a start and an exit line
  from `AppServices.EntryPoint`, one redaction helper in `AppServices.Abstractions`, and its own lines in
  the form before the CodeQuality rule that will hold it reaches this build.
- **The maintainer's choices**, each recorded in the plan with its date:
  - no setup call for apps without Avalonia, for now (2026-11-23);
  - Templates' `bbconsole`, `bbweb` and `bbapi` set Serilog up in `Main`, before `AppMain` (2026-11-23);
  - the exit line is written in `AppMain`'s own `finally`, on a log the host does not own (2026-11-23);
  - `ShellLauncher`'s sentence to a `DiagnosticSink` takes the form, and `DefaultShareService`'s messages
    to `Trace` do not (2026-11-24);
  - the writer is a named delegate, `LogLineWriter` (2026-11-24).
- **Committed on its own**, as `ca2b531` (#53), before any of it is built. Templates was told its API the
  same day.

**`plans/00009` step 2: measured first.** In scratch, under the build settings and analysers of Templates'
`bbweb`, with Serilog 4.3.1, Serilog.Extensions.Logging and Serilog.Extensions.Hosting 10.0.0, the
published packages at `2026.4.1116` and Avalonia 12.1.3 (measured 2026-11-24):
- **The two lines.** Through Serilog under `{Message:lj}`, and through an `ILogger` over
  Serilog.Extensions.Logging, each writes the same text, every value bare as its template has it:
  `[App.Start] app=ScratchApp version=2026.4.1124 pid=42224` and `[App.Exit] code=130 elapsedMs=9876543210`,
  the `int` and the `long` as numbers, each kept as a property of its own type; the `ILogger` adds
  `SourceContext`. A quoted hole such as `path="{Path}"` gets one pair of quotes there, and a second under
  `{Message}` and through `RenderMessage()`.
- **The writer.** `Log.Information` binds to `LogLineWriter` as Serilog's non-generic
  `Information(string, params object[])`, and `logger.LogInformation` as
  `LoggerExtensions.LogInformation(ILogger, string, params object[])`, closed over the logger. Under
  `bbweb`'s analysers both build with no warning, and the build's SARIF log holds no CA2254 at any level,
  nor with CA2254 raised to a warning. `Console.Out.WriteLine` binds too, and throws `FormatException` on
  the named holes, as the plan's Limits say.
- **A web app's log.** A web app run by `RunHostAsync` whose work builds, starts, stops and disposes its
  host, as `bbweb`'s does: a line written in `AppMain`'s `finally` after that, where the exit line goes,
  reaches the static logger's sink under `AddSerilog()` and `UseSerilog()`, and is lost under either with
  `dispose: true`, which has left `Log.Logger` silent by then.
- **`ShellLauncher`'s line through a sink.** A `DiagnosticSink` calling `Log.Write(level, exception, line)`
  and one calling `ILogger.Log(level, default, line, exception, (s, _) => s)` each write
  `[Shell.Launch] action=terminal reason=NotFound` as it is, at its level and with its exception, and
  neither shows CA2254.
- **Avalonia's text.** On the headless platform, each value rendered as its own text, as decision 8 has
  it, Avalonia's lines read as Avalonia wrote them, such as
  `[Avalonia.Log] area=Property text="Set DataContext to Vm with priority LocalValue"`, where
  `{Message:lj}` writes `"LocalValue"` today.
- **What the tests reach.** A test reaches 16 of the 25 lines in its own process: `AvaloniaDiagnostics`
  459, 499, 513, 516, 535 and 594, `DialogStrings` 292, `UiThreadExceptions` 169, 172, 309, 339, 342, 401
  and 436, `BucketedRollingFileSink` 196, and `ShellLauncher` 247, on Windows only. None reaches the other
  nine:
  - `AvaloniaDiagnostics` 292, whose logger exists only with `EnableEventLogFile`, which no test sets;
  - the binding validation logger's 106 and 120, which no test installs;
  - `SerilogAvaloniaSink`'s 91 and 115, since every test configures logging with `BridgeAvaloniaLogger`
    off; `DesktopProbe` keeps it on in its child process, whose log no test reads;
  - the three clipboard failures, since the headless clipboard never fails;
  - `UiThreadExceptions` 189, since no post to the dispatcher fails.

  Measured by a coverage run of `AppServices.Tests` (678 tests: 663 passed, 15 skipped) and read from the
  tests.
- **Tests over every event.** One test asserts over every event of an `AppMain` run:
  `UiThreadExceptionHandlerTests.Every_row_abandoned_in_a_task_is_logged_shown_and_written_on_stderr_as_its_verdict_says`,
  32 cases, which takes every event but the one it expects and finds one or none (484 to 491). Eleven more,
  in `AvaloniaDiagnosticsHookTests`, `AvaloniaDiagnosticsEntryPointTests` and
  `UiThreadExceptionHandlerTests`, assert over every event they capture but run no `AppMain`, so the two
  lines reach them only if a held start line outlives `ResetForTests`. The entry point's own tests run
  `AppMain` without `EntryPointOptions()`, and read its streams, not a log.
- **One measurement went back to the maintainer before step 3**, as the step asks: Avalonia's own binding
  warning can carry text a person typed. By his choice of 2026-11-24, the Avalonia line leaves it out
  (Drift from `plans/00009`).

**`plans/00009` step 3: the entry point's two lines**, built 2026-11-26 as decisions 1, 2 and 4 give them.
- **The API.** `LogLineWriter`, a public delegate in `AppServices.EntryPoint`,
  `void LogLineWriter(string messageTemplate, params object?[] propertyValues)`, and
  `AppMainOptions.WriteLogLine`, a `LogLineWriter?` with `init`, beside `FlushLog`. Listed by reflection
  against `2026.4.1116`, the public surface gains those two and nothing else, and package validation
  against `2026.4.1116` and `2026.4.1110` finds no breaking change.
- **The start line**, `[App.Start] app={App} version={Version} pid={Pid}`, is offered once per run, just
  before the work, in each kind: the program's name as the reports on stderr name it, its
  `PublicVersion` or `unknown`, and `Environment.ProcessId`, an `int`. The version is read inside the
  writer's guard, so an assembly whose attributes cannot be read costs the line and never the run.
  `--version` offers none, and so writes no exit line.
- **The exit line** comes once per run, at the first of its ends and before `FlushLog`, its `elapsedMs` a
  `long` of whole milliseconds since `AppMain` was called:
  - `code=` with the code the run returns, from `AppMain`'s `finally`. The work's own code is now decided
    inside the `try`, where it was decided after the `finally` before; a failure's already was, in the
    `catch`;
  - `signal=SIGTERM`, from the SIGTERM registration;
  - `reason=unhandledException` when the runtime is ending the process on another thread's exception,
    after `OnFatal`;
  - `code=` with `Environment.ExitCode`, from `ProcessExit`, as on `Environment.Exit` in the work;
  - `reason=hostAborted` when the work's `HostAbortedException` passes through: the `finally` knows it as
    an end with no code decided, since the `catch` takes every other exception and every other way out
    decides one.

  One counter of how far the run has got replaces the flush's flag, so the end comes once and a start
  line is never offered after it.
- **A report cannot throw now**, beyond the plan (Drift from `plans/00009`).
- **A writer that throws** is reported on stderr, once for each line, and nothing else changes. A format
  string's writer, `Console.Out.WriteLine`, binds and is one.
- **The tests**, 36 cases more:
  - `AppMainTests`, 34 more:
    - each line's template and values in each kind, and the order start, work, exit, flush, with
      `elapsedMs` from at least the work's 50 ms to no more than the whole call;
    - the code for each way the work ends;
    - SIGTERM, an exit no `finally` sees, another thread's exception and a design-time stop, through
      `OnSigterm`, `OnProcessExit` and `OnUnhandledException`, which the real registration and events
      call and a test calls from inside the work;
    - one exit line and one flush however many ends a run reaches;
    - neither line for `--version`, and `unknown` for no `PublicVersion`;
    - a format string's writer, and an exception whose text cannot be read;
    - Serilog's `Logger.Information` and an `ILogger`'s `LogInformation`, each bound as a writer,
      Serilog's events keeping `Code` an `int` and `ElapsedMs` a `long`.
  - `EntryPointProbeTests`: the probe writes each line on stderr after `probe: log`, rendered, and every
    case reads the start line, its reports, the exit line and the flush in order. A new case ends the
    work with `Environment.Exit(3)`.
  - `EntryPointWebProbeTests`: the probe records its lines, its work's return once its app is disposed,
    and its flushes. The factory's case waits for each run to end, as it must: measured 2026-11-26, in 4
    of 10 runs the factory's disposal returned before the entry point had ended its run, three times
    before its work had returned. It is renamed
    `WebApplicationFactory_runs_the_app_twice_each_exit_line_after_its_work_returned_with_nothing_on_stderr`.
    The stop at `HostBuilt` writes `reason=hostAborted` before its flush.
- **Each planted break seen red**, the three classes run on each and every file restored after:
  - on Windows:
    - no start line, from `Begin` and from the desktop kind;
    - the exit line after the flush;
    - every end writing its line and flushing;
    - `OnSigterm` without its line;
    - a design-time stop without its line;
    - `elapsedMs` since the machine booted, and from the run's end;
    - a start line before the version check;
    - the start line's writer unguarded;
    - the work's code unrecorded;
    - process exit writing 0;
    - another thread's exception ending as a design-time stop;
    - a report reading the exception's text unguarded;
  - on Linux, the SIGTERM registration ending the run without its line, which only the probe's SIGTERM
    case catches, and `OnSigterm` without its line, which that case catches too.
- **Native AOT.** `tests/EntryPointProbe` published for `win-x64` with warnings as errors: no warning,
  and `EntryPointProbeTests` against the binary pass, its signal cases skipping on Windows. On Linux they
  run in CI's `aot-linux` job, since WSL has no clang.
- **Verified.**
  - On Windows: the build with warnings as errors, and 991 tests, 975 passed and 16 skipped: the 15
    before, and the new `Environment.Exit` case's native one.
  - On Linux, in WSL's Ubuntu 26.04 with SDK 10.0.401: the three classes, 100 cases, 90 passed and the
    10 native ones skipped, SIGINT and SIGTERM among the passes.

**`plans/00009` step 4: the packages' own lines**, built 2026-11-26 as decisions 3, 7 and 8 give them, with
the maintainer's choice of 2026-11-24 for a failed conversion.
- **`EntryPointOptions()` passes `WriteLogLine`**, which writes each of the entry point's lines at Information
  once `ConfigureLogging` has made the log. Until then it holds the start line, which `ConfigureLogging`
  writes as that log's first line, after `Log.Logger` is the new logger and before Avalonia's bridge; the
  run's exit line drops it, so a run that never made its log leaves nothing for a later one, and
  `ResetForTests` drops it too. Before an `[App.Exit]` line it writes the repeat counts still pending,
  which the flush after it would otherwise write after it. A line with neither tag is written at once, so
  that a line a later entry point adds is never held as a start line. One lock covers the held line and
  whether the log is made, and the held line is written inside it, so an exit line waiting on it follows.
  The held line's timestamp is the moment `ConfigureLogging` wrote it.
- **The 24 lines take the form**, each as "The lines" gives it, its level and its exception kept, the
  binding validation line's exception dropped:
  - `[App.Fatal] reason=unhandledException`, `[Task.Unobserved]` with `benign=true` or
    `reason=notObserved benign=false`, `[Task.BenignFilter]`, `[UiThread.Exception]`,
    `[UiThread.BenignFilter]`, `[Dialog.Fatal]` with `reason=cannotPost` or `reason=cannotShow`,
    `[Failure.Repeat]`, `[Dialog.Copy]`, `[Dialog.Strings]` and `[App.Smoke]`;
  - the properties renamed are `UnobservedCount` and `RepeatCount` to `Count`, `ExceptionType` to `Type`,
    `ExceptionMessage` to `Message`, `ThrowSite` to `Site`, `Failure` to `Reason` and `DialogStringKey` to
    `Key`, and the fatal line no longer carries `AppName`;
  - a failure with no throw site, as one never thrown has none, writes `site="unknown"`; `lifetime=none`
    and `dataContext="(null)"` stay as they were, each a value the package has, no lifetime and no data
    context, not one it lacks;
  - the binding validation line carries the exception's type and a stack, its own when it was thrown and
    the one at the handler when Avalonia built it and never threw it, and a text box's text as
    `TextLength=…`;
  - `ShellLauncher` hands its sink `[Shell.Launch] action={terminal|reveal|editor|url} reason={LaunchStatus}`,
    whole.
- **Avalonia's line** is `[Avalonia.Log] area={Area} text="{Text}"`. The text is Avalonia's template parsed by
  Serilog's parser and bound as Serilog binds one, named holes in order and positional ones by number when
  all are positional, each value as its own text: a string as it is, an enum by its name, an exception as its
  whole text, which spans lines as Serilog's capture of it did, and the rest in the invariant culture with
  the hole's format. A hole without a value keeps its own text, a message without values is Avalonia's text
  as it is, and a value whose text cannot be read is written as its type; nothing the sink does escapes into
  Avalonia. In the `Binding` area, a text holding Avalonia's conversion message is cut where it begins, so a
  converter's failure on `typed-secret-7` reads `An error occurred binding Text to Number`.
- **The Trace sink** gets `{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level}] {Message:lj}{NewLine}{Exception}`,
  Serilog.Sinks.Trace 4.0.0's own default but for the message, read from the pinned package.
- **Test seams, internal**: `UiThreadExceptions.Post`, since a post to a dispatcher that has shut down
  aborts without a throw; `ShellLauncher.StartProcess`, so that each operation fails as a test says on every
  platform and launches nothing; and `BindingValidationErrorLogger.ResetForTests`, which takes its
  process-wide class handler off and which `AvaloniaDiagnostics.ResetForTests` now calls.
- **The tests**, 75 cases more:
  - `LogLineForm` holds the form over a template, and over an event its reason at Warning and above, but for
    Avalonia's line, and each hole's value: text, a number or a `bool`, never `null`, an enum, a date, a
    time span or a guid, and a bare one with no space or quote. `LogLineFormTests` holds it to 17 templates
    and 12 events it must refuse, and `PackageLogLines`, the table of the 18 templates the tests compare
    against, to the form, its count pinned.
  - Each line a test reaches is read by its template, level and exception through `LogLineForm`, and the
    nine places that read the old text or properties read the new, none through `RenderMessage()`.
    `UiThreadExceptionHandlerTests`' test over every event of an `AppMain` run leaves the entry point's two
    lines out by their tags, and reads its log opening with the start line and closing with the exit line.
  - `AvaloniaDiagnosticsEntryPointTests`: a run whose work makes its log reads start, its lines, the repeat
    count, exit; the held line written once and first; never written into a later log; dropped by
    `ResetForTests`; written at once after the log is made, the exit line after the counts.
  - `SerilogAvaloniaSinkTests`: each rule of the rendering, and Avalonia 12.1.3's own warning for a converter
    that threw, on the headless platform, pinned exactly, the typed text in none of the run's events.
  - `BindingValidationErrorLoggerTests`: a real coercion failure, its typed text in nothing the line
    carries, and an error that is no exception. `ShellLauncherDiagnosticsTests`: each of the four
    operations' lines, and an unsupported one at Information. `AvaloniaDiagnosticsHookTests`: the Trace
    sink writes a value quoted by hand with one pair of quotes. `UiThreadExceptionHandlerTests`: a dialog
    that cannot be posted. `AppMainTests`: the entry point's five templates hold the form.
  - Tests now reach 21 of the 25 lines. The three clipboard failures stay out of reach, since the headless
    clipboard never fails, and so does the event file's line, written as it came, since no test sets
    `EnableEventLogFile`.
- **Each planted break seen red**, the ten classes run on each and every file restored after, its hash
  checked, 35 in all:
  - every line a test reaches put back to its old text, one at a time, but the rolling file's, which is
    unchanged: 19 breaks, Avalonia's two writes sharing one template; and the Trace sink back to its
    default template;
  - a held line dropped, written twice, written into a later run, kept by `ResetForTests`, and written
    before the log is made; a repeat count after the exit line;
  - a failed conversion written whole, Avalonia's values in the current culture, positional holes bound in
    order, and a value whose text cannot be read costing the line;
  - the binding stack carrying the exception's message, a text box's text in the context, and the binding
    exception passed as the line's exception;
  - the dialog posted around the seam, and a missing throw site written empty.
- **Verified.**
  - On Windows: the build with warnings as errors, 0 warnings; 1066 tests, 1050 passed and 16 skipped, as
    before.
  - On Linux, in WSL's Ubuntu 26.04: all of `AppServices.Tests`, 789 cases, 774 passed and 15 skipped.
  - The public surface of `AppServices` and `AppServices.AvaloniaUI`, listed by reflection, is main's but
    for AutoVersioning's build stamp. Package validation against `2026.4.1116` finds nothing new:
    `AppServices` passes, and `AppServices.AvaloniaUI` reports only `FatalErrorDialog.DefaultMessage`, which
    `plans/00008` removed.
  - `repo-conventions check` conforms.

**`plans/00009` step 5: `LogRedaction`**, built 2026-11-26 as decision 6 gives it.
- **`LogRedaction`, a public static class in `AppServices.Abstractions`' root namespace:**
  - `Redacted`, the constant `***`;
  - `IsSensitive(string key)`, ClaudeForge's two passes over its two lists, unchanged, read at its
    `35989a47`, where its SDK is `AgentForge.Sdk` now. A key is sensitive when one of its dot-separated
    segments is `env`, `headers`, `credentials`, `auth` or `authorization`, or when it holds `token`,
    `secret`, `password`, `apikey`, `api_key`, `api-key`, `bearer`, `private`, `accesskey`, `access_key` or
    `access-key` anywhere, case ignored in both, and never for merely holding `key`;
  - `Redact(string key, string? value)`, `Redacted` for a sensitive key whatever its value, an empty one or
    `null` included, so that a line never says whether a secret is set, and the value as it is otherwise.
    Its return carries `[NotNullIfNotNull]`, so that a caller passing a value that is not null gets a string
    the compiler knows is not null either.
  - Its doc says that only a dot separates segments: a configuration key's `:` and an environment
    variable's `__` do not, so `Credentials:User` is not sensitive, where `credentials.user` is.
  - ClaudeForge's `EnvironmentEditorViewModel.cs` still imports both namespaces and names `SensitiveKeys`
    bare, at 14, 15 and 375, so the name decision 6 gives stands.
- **A test seam, internal**: the two lists, read-only, as `LogRedaction.Segments` and `Substrings`.
- **The tests**, `LogRedactionTests`, 112 cases:
  - each entry of both lists, from the test's own copy of them: a segment entry sensitive as a whole
    segment wherever it sits and not inside a longer one, a substring entry sensitive anywhere in a key,
    and each in upper case and capitalised; and the class held to the two lists, so that an entry it gains
    without a test fails too;
  - ClaudeForge's examples, 45 sensitive and 18 harmless, `uniqueKey`, `locKey` and `headerSize` among
    them, each with the verdict ClaudeForge gives it, by its tests or, for `rsa_private`, `X-Api-Key` and
    `headerSize`, which none of its tests holds, by the comment that names it; and six keys that hold only a
    word an entry is made of, `key`, `api`, `access` or `pass`;
  - only a dot separating segments; `Redact` both ways; the marker pinned; and decision 6's example line,
    `[Settings.Change] key={Key} value="{Value}"`, written through Serilog, holding the form with `***`
    where the secret was.
- **Each planted break seen red**, `LogRedactionTests` run on each and the file restored after, its hash
  checked, 28 in all:
  - each of the 16 entries dropped, one at a time, each red in its own entry's tests and in the test that
    holds the class to the lists;
  - case honoured in either pass; the segment pass gone; a segment entry matched inside a longer segment;
    segments split on a colon; a substring entry matched only as a whole segment; `key` counted as an entry;
    `apikey` shortened to `api`;
  - `Redact` never hiding, always hiding, or passing a `null` under a sensitive key; and the marker
    `[redacted]`.
  - Beside them, `[NotNullIfNotNull]` swapped for `[MaybeNull]`, which fails the tests' build with CS8600 at
    the one place that takes `Redact`'s result as a `string`.
- **Verified.**
  - On Windows: the build with warnings as errors, 0 warnings; 1178 tests, 1162 passed and 16 skipped,
    step 4's 1066 and these 112, the same 16 skipped.
  - `LayeringTests`, `AssemblyQualityTests` and `PackageMetadataTests` pass.
  - The public surface of `AppServices.Abstractions`, listed by reflection, is main's but for
    AutoVersioning's build stamp, and `LogRedaction` with its three members. Package validation against
    `2026.4.1116` finds no breaking change.
  - `repo-conventions check` conforms.

**`plans/00009` step 6: the docs**, written 2026-11-26.
- **`docs/appservices.md`**, the packages' README on nuget.org:
  - **"Log lines"**, new, after "Entry point":
    - the family's form: which values are properties and which words of the template, the quoted values
      neither escaped nor kept to one line, and a sink an app adds rendering `{Message:lj}` as the
      packages' own do;
    - the entry point's two lines, a row for each way a run ends;
    - `LogLineWriter`, wired by a method group for Serilog, and for an `ILogger` from a factory that
      `FlushLog` disposes;
    - the start line, which needs a log set up before the work, a failure there being the runtime's to
      report, and `EntryPointOptions()`' writer, which holds it;
    - a web app's log, which must outlive its host, as step 2 and this step measured;
    - `LogRedaction`, which an app calls, its rule and the separators it does not split on;
    - the packages' own lines, a row for each tag with its level;
    - a `DiagnosticSink` writing `ShellLauncher`'s line as a line of its own, through `Log.Write` and
      through `ILogger.Log` with a formatter, the two sinks step 2 measured, and which failures write no
      line.
  - **"Upgrading from 2026.4.1116"** gains the two lines, which an Avalonia app that calls
    `ConfigureLogging` now writes with no change of its own, and `LogRedaction`, beside step 4's note on the
    packages' own lines.
  - **Beyond the plan's list:**
    - "Entry point"'s example of `with` wrapped `FlushLog` to log `Exiting`, a line out of the form that
      the exit line would now come before. It sets `WriteLogLine = Log.Information` instead, for an
      Avalonia app that sets Serilog up without `ConfigureLogging`, whose start line the options' writer
      would hold for a log `ConfigureLogging` never makes, as `EntryPointOptions()`' remarks say.
    - The section names the two lines, and the package table names `LogRedaction` and the two lines.
- **`ShellLauncher`'s doc comment**, beyond the plan's list. It said a sink is handed a line for an
  operation that failed, where only a failure on an exception reaches the sink. A failure decided without
  one, such as an empty URL, a relative path or no terminal emulator found, is in its result alone.
- **`src/AGENTS.md`:**
  - `LogRedaction` and `LogLineWriter` in their projects' rows;
  - rows for the entry point's two lines, for `EntryPointOptions()`' writer, for the form of the packages'
    lines, and for what the binding lines keep out of the log;
  - beyond the plan's list, a row for `LogRedaction`'s lists and its name, the name held by the row alone.
- **The root `AGENTS.md`:** AppServices' invariant on the two lines, beside the one on the flush.
- **`tests/AGENTS.md`:**
  - the rule that a test reads a line by its template and its values, never through `RenderMessage()`,
    review being its only guard;
  - the rule for a test over every event of a run;
  - the folder table gains `LogLineForm`, `LogLineFormTests`, `PackageLogLines`, `LogRedactionTests`,
    `BindingValidationErrorLoggerTests` and `ShellLauncherDiagnosticsTests`, with `Logging/` and
    `AvaloniaUI/` a row each, and its rows name what each covers of the lines.
- **An independent review**, by a subagent given the code and the plan but not this step's reasoning, read
  each claim the docs made against the code and the records of steps 2 to 5.
  - Each of its fourteen findings held, two by its own account as wording. All are fixed here:
    - a word of the template read as a property;
    - the inline Serilog.Extensions.Hosting overloads, which this step then measured;
    - a line claimed for every failed launch;
    - advice to a sink of the app's own worded as fact;
    - the upgrade note's claim for every Avalonia app;
    - Avalonia's lines, which carry no `reason=`;
    - CA2254, which flags as a suggestion;
    - `LogRedaction`, which reads as automatic;
    - quoted values, neither escaped nor kept to one line;
    - a failure setting the log up in `Main`;
    - the lines that are not the packages' own;
    - `unknown`;
    - the bridge, the held line's timestamp and an `ILogger`'s properties;
    - two `AGENTS.md` rows that claimed more than their tests hold.
  - Two are recorded under Drift as well: the inline overloads, and an assembly name with a space.
  - Its inference that an `ILogger` provider writing on a queue loses the exit line without a flush did not
    reproduce. Microsoft.Extensions.Logging's console wrote both lines in 3 runs of 3 with `FlushLog` unset,
    and in 3 of 3 with it disposing the factory, so the docs pair the factory's disposal with the writer and
    claim no loss.
- **Verified.**
  - The six C# snippets the README adds were lifted from it by a script, each wrapped in a method of its own,
    and compiled against this branch's projects in a scratch app.
  - A script reads the docs against the code:
    - each of the 27 tests named in the new rows of the three `AGENTS.md` files exists, in its class where
      one is named;
    - each of the 21 lines "Log lines" quotes matches a template the packages hold, key for key, and each
      level its table gives is the source's;
    - every table row has its header's cells, and every fence closes.

    It reported each of three planted defects: a wrong level, a wrong key and a misnamed test. The files
    were restored after, their hashes checked.
  - `repo-conventions check` conforms; the Release build with warnings as errors, 0 warnings, the rebuilt XML
    doc carrying `ShellLauncher`'s comment; and `PackageMetadataTests` pass, the packed README's
    placeholder check among them.

**The maintainer's choices of 2026-11-30**, through `choices`, shipped in AppServices `2026.4.1130`. Once
they merged, in JanusMael/Bennewitz.Ninja.AppKit#59, Templates and Inspections were told, each in the
text he approved. Inspections answered that its `PROGRESS.md` records the events file's line and the one
suppression at `{RawLine}`; Templates, that it took all three of its points in
JanusMael/Bennewitz.Ninja.Templates#128, open that day.

- **The events file's line is in the form.** `EnqueueEvent` writes the host's text to the events file as
  the value of `[Avalonia.Event] text="{Text}"`, its hole named for its key as `[Avalonia.Log]`'s is, where
  `plans/00009`'s decision 8 wrote it as it came; `EventListener` still gets it as it was passed. Under
  Drift from `plans/00009`.
  - `AvaloniaDiagnosticsHookTests.The_event_file_quotes_the_host_s_text_in_an_Avalonia_Event_line_and_the_listener_gets_it_as_it_came`
    reads the file `EnableEventLogFile` adds, which no test read before. `PackageLogLines` gains the
    template, which `LogLineFormTests` holds to the form, its count pinned at 19.
  - The README's table of the packages' lines gains it, and "Upgrading from 2026.4.1116" says the file's
    lines change shape. `EnqueueEvent`'s and `EnableEventLogFile`'s docs say what the file writes, and
    `src/AGENTS.md`'s row on the form and `tests/AGENTS.md`'s `AvaloniaUI/` row name the line.
- **The start line quotes the app's name**, `[App.Start] app="{App}" version={Version} pid={Pid}`, where
  `plans/00009`'s decision 2 left it bare: a project file named with a space gives its assembly one, which
  ran into the next pair. Templates' `plans/00014` decision 3 quotes a name as free text. Under Drift from
  `plans/00009`.
  - `AppMainTests.An_assembly_name_that_holds_a_space_is_quoted_and_its_start_line_holds_the_form` runs
    `AppMain` with a program named `My App`, an assembly built in memory, and reads its start line through
    `LogLineForm`, which refuses a bare value holding a space. `EntryRun`'s constant changes, as do the
    tests' three copies of the template, their example of the family's lines and the console probe's
    expected line.
  - The README's table and upgrade note, `AppMainOptions.WriteLogLine`'s doc, the root `AGENTS.md`'s
    invariant, and a row each in `src/AGENTS.md` and `tests/AGENTS.md` show the quotes.
- **`LogRedaction` splits a key on a colon and a double underscore as well as a dot**, so
  `Credentials:User`, a configuration key, and `Credentials__User`, an environment variable's name, are as
  sensitive as `credentials.user`; a single underscore separates nothing. Under Drift from `plans/00009`.
  - `LogRedactionTests` holds each segment entry with each separator, both ways, in place of the test that
    only a dot separates, and `A_dot_a_colon_and_a_double_underscore_each_separate_segments` and
    `A_single_underscore_separates_nothing` hold the examples: 113 cases.
  - Its doc comment, the README's "Secrets", and its rows in `src/AGENTS.md` and `tests/AGENTS.md` say so.
- **Verified.**
  - Each change was planted back, one at a time, and the tests named for it failed, each with the failure
    it guards against:
    - the events file's old `{EventLine}` template, and its value unquoted: the events file's test;
    - the start line bare in both `EntryRun` and the tests' own copy: the space test alone, through
      `LogLineForm`;
    - `LogRedaction` splitting on the dot alone, or without the double underscore, or on a single
      underscore: six cases each.

    Each file was restored, its hash checked.
  - Every test of both families, 1182 in all: 1166 passed and 16 skipped, each skip platform-bound or
    waiting for the native probe, none of them these changes'.
  - Step 6's docs check, its level pattern widened to read `_eventLogger?.Information`: the 19 tests the
    changed rows of the three `AGENTS.md` files cite exist, and the 22 lines "Log lines" quotes match a
    template the packages hold, each at the level its table gives.
  - The Release build with warnings as errors has 0 warnings, and `repo-conventions check` conforms.

**`plans/00007` step 5: the sweeps over the package's IL**, built 2026-11-30 on AssemblyQuality
`2026.4.1126`, the IL reader the step waited for.
- **The pin.** AssemblyQuality rises from `2026.4.1031` to `2026.4.1126` in both families' tests, and
  nothing shipped references it. It brings ICSharpCode.Decompiler 11.2.0.10050, whose own dependencies
  .NET 10 provides, so nothing else is restored. `BNAQ1001` to `BNAQ1005` and the layering tests pass
  on it unchanged, 14 in AppServices and 13 in ScopedEditors, and the `AssemblyQuality.dll` they load is
  the package's own by its hash.
- **The attribute.** `Bennewitz.Ninja.ResourceKeyAttribute`, internal, in the Avalonia project, the lowest
  that needs it, as Inspections' `plans/00011` has it; `DialogColors.Brush`'s key is marked
  `[ResourceKey(typeof(DialogColors))]`. Its namespace is `Bennewitz.Ninja`, where `BNAQ1011` finds it by its
  full name, outside the family's `Bennewitz.Ninja.<AssemblyName>`.
- **The sweeps**, four tests in `AssemblyQualityTests` over the Avalonia package alone. Each asserts no
  findings, `Inspected` above zero, an empty `Skipped`, and its positive controls through the rule's
  reading:
  - `BNAQ1010_no_method_constructs_a_window_but_one_of_the_package_s_own_classes`, decision 3: no
    construction of a `Window`, or of a subtype the package does not declare. Its control is a chain to
    `Window`'s constructor from each window class the package declares, abstract or not.
  - `BNAQ1010_the_colour_members_decision_8_names_are_used_only_in_DialogColors`: outside `DialogColors`, no `Color`,
    `SolidColorBrush` or `ImmutableSolidColorBrush` constructed; no `Color.Parse`, `TryParse`, `FromRgb`,
    `FromArgb` or `FromUInt32`, and no `Brush.Parse`; and no member of `Colors`, `Brushes` or `KnownColors`
    read. Its controls are `Color.Parse`, the brush's constructor and `Brushes.Transparent`, each in
    `DialogColors`.
  - `BNAQ1010_the_lookups_decision_8_names_are_called_only_in_DialogColors_Brush`: outside `DialogColors.Brush`, no
    `DynamicResourceExtension` constructed, and no `FindResource`, `TryFindResource`, `TryGetResource` or
    `GetResourceObservable` called. Its control is the helper's own dynamic resource.
  - `BNAQ1011_every_key_DialogColors_Brush_is_given_is_one_of_its_constants_and_every_constant_is_given`,
    decision 8. Its controls are the one marked parameter, naming `DialogColors`' ten constants, and the
    calls that give it each of them.
- **What the reading shows.** The rule read 391 method bodies and skipped nothing. It found eight chains,
  one for each window class; three colour uses, all in `DialogColors`; one lookup, the helper's; and eleven
  calls to the helper giving all ten keys. Two of them, in `DialogChrome.PaintedWhen` and
  `DialogMessageContent.GlyphButton`, take their key from a parameter, which the rule followed to their
  callers.
- **Each defect the step names turned its guard red**, planted alone in a build of its own, and the tree,
  restored, was green again, the 63 tests of the two classes run:
  - a plain `Window` constructed in `AvaloniaDialogService`: the windows sweep, alone;
  - a `Color.Parse` in `DialogChrome`: the colours sweep, alone, its finding at the planted line;
  - a key left out of the Dark dictionary:
    `DialogColorTests.The_dictionary_declares_every_key_for_Light_Dark_and_Default_and_nothing_else`, with
    the five tests that read that key in Dark;
  - a constant of `DialogColors` passed to the helper nowhere: the keys sweep, alone;
  - a `FindResource` in `DialogChrome`: the lookups sweep, alone, its finding at the planted line.
- **The rule for windows** is a row of `src/AGENTS.md`, decision 3, beside one for the colours' sweeps. The
  root `AGENTS.md` gains an invariant for the sweeps, and `tests/AGENTS.md` a rule: a sweep asserts its
  positive controls through the reading.
- **Verified.** The Release build from clean, with warnings as errors, has 0 warnings. Every test of both
  families ran, 1186, of which 1170 passed and 16 skipped, the skips those of before. The docs check finds
  every test the changed `AGENTS.md` rows cite, and `repo-conventions check` conforms.
- **Judged by an agent of its own**, which re-ran all of the above and planted nine defects of its own
  choosing, each red on its sweep alone: `Brushes.Red` read, a `SolidColorBrush` and a `default(Color)`
  made, a window built in a lambda, `TryGetResource` called on a control and in `DialogColors` outside
  `Brush`, a literal key that is no constant, a constant given nowhere, and `KnownColors` misspelt in the
  test, which `Skipped` named. It found the windows sweep red on an abstract window base class, which the
  sweep now counts as a window class, and the wording here broader than the sweeps, now narrowed (Drift).
  The positive controls cover a call, a construction, a read and a chain. An `initobj`, a member matched
  through a subtype and an extension method's call have none in the package, so on this pin the plants are
  their only evidence.

**The colour sweep holds every brush and the HSV and HSL conversions**, by the maintainer's choice of
2026-12-01, through `choices`, after the step's judge planted a `LinearGradientBrush` and an
`HsvColor.ToRgb` that decision 8's list let through.
- `BNAQ1010_the_colour_members_decision_8_names_are_used_only_in_DialogColors` becomes
  `BNAQ1010_no_colour_or_brush_is_made_outside_DialogColors`. Its confinements of `SolidColorBrush` and
  `ImmutableSolidColorBrush` become one of `IBrush` with its subtypes, and it gains `HsvColor.ToRgb` and
  `HslColor.ToRgb`, each by its name, the instance and the static overloads alike. Its positive controls are
  unchanged and still read; both new names resolve, nothing skipped.
- Planted alone, each of these turned that sweep red, and nothing else: a `LinearGradientBrush`, an
  `HsvColor.ToRgb`, an `HslColor.ToRgb`, and a `SolidColorBrush`, which the `IBrush` confinement holds in
  place of the two it replaced. Restored, the tree was green.
- A dictionary read by its indexer or `TryGetValue` still passes the lookups sweep unseen; no confinement for
  it was measured. The rows in `src/AGENTS.md`, the root `AGENTS.md` and `tests/AGENTS.md` say so.
- **Verified.** The Release build from clean, with warnings as errors, has 0 warnings. Every test of both
  families ran, 1186, of which 1170 passed and 16 skipped, the skips those of before. The docs check finds
  every test the changed rows cite, and `repo-conventions check` conforms.

**`plans/00006` step 2: the theme contract, and `AvaloniaThemeService`.**
- **Measured first, on Avalonia 12.1.3's headless platform.** Every path the step names could be driven, so
  none rests on Avalonia's source alone.
  - *The platform's colours.* An application subscribes to its platform's changes of colour in
    `RegisterServices`, which `AppBuilder` calls after its `AfterPlatformServicesSetup` callback
    (`AppBuilder.cs`, 376 to 380; `Application.cs`, 255 and 342), and reads the platform's variant from the
    locator at each change (`ThemeVariant.cs`, 115 to 121). So `HeadlessTestApp` binds the tests' own
    `HeadlessPlatformSettings`, a `DefaultPlatformSettings`, in that callback. A change it raises reaches the
    application at once: with `Default` requested, the theme in effect follows it, raised once; with Light
    requested, nothing changes. Each dispatch starts Light again.
  - *Popups.* The headless platform opens a popup in its window's overlay layer unless `OverlayPopups` is
    false, and a window has an overlay layer only under a theme: with none, a tooltip throws "Unable to
    create IPopupImpl and no overlay layer is found for the target control". With `OverlayPopups` false it
    opens each popup in a `PopupRoot`, a top level of its own, as the desktop platforms do. Either way, a
    tooltip and a flyout take the application's theme and follow each change while open.
  - *A scope's own theme*, the plan's first Limit. In a Light application, a tooltip and a flyout opened from
    a control inside a `ThemeVariantScope` that requests Dark are Dark, and stay Dark through the
    application's changes, in the overlay and in a top level alike.
  - *Windows.* A window shown modal and one shown modeless, over an owner that requests Dark, take the
    application's Light, and follow each of its changes while open.
- **The contract**, in `.Abstractions`: `ThemeMode` (`System`, `Light` and `Dark`, valued 0 to 2),
  `ThemeModes.All` (the three in that order, read-only) and `IThemeService`.
- **The service**, in `.Avalonia`: `AvaloniaThemeService`, on the application it is given. It requests
  `Default` for System and each other mode's own variant, reads `IsDark` and `Next` from the theme in effect
  each time they are read, and raises each property whose value changed, each read by then as its new
  value. A toggle sets `Mode` to `Next` and writes `[Theme.Toggle] from={From} to={To}` at Information.
  Disposed, it stops listening. What it does beyond the plan is under Drift.
- **The tests**, in `Theming/`: `AvaloniaThemeServiceTests`, 27 cases in 11 methods, the plan's eight points
  and the drift's; `ThemeModeTests`, 2. `PackageLogLines` gains the toggle's template, and `LogLineFormTests`
  pins 20.
- **Avalonia's private APIs.** `AppServices.Tests` sets `AvaloniaAccessUnstablePrivateApis`, which compiles it
  against Avalonia's implementation assemblies, and puts `AVA3001` in its `NoWarn` with the reason; with
  warnings as errors its build has no warning. Only `Headless/` uses them, a rule of `tests/AGENTS.md`.
- **Seen red.** 22 planted breaks, one at a time, each turned red the tests aimed at it, and every one of the
  13 test methods at least once; restored, the tree was green.
- **The judge**, in a clone of its own, reproduced the build, the suite, the conventions check and each
  measurement, and refuted one claim: two of the three behaviours under Drift were held by their tests only in
  part. A fresh application already requests `Default`, so a refused constructor that requested a variant
  before it checked the mode, and a `Dispose` that reset or changed the request, passed unseen; and the
  disposed test requested Light itself before it asserted the request, so a disposed setter that requested
  its variant before refusing it passed too. Four of its 20 planted breaks survived. The refused-mode test now
  requests Dark first, and the disposed test builds and disposes a service in Dark and asserts the request
  after each refusal: each of the four then turned its own test red, and no other. At its suggestion the popup
  test opens a context menu as well, which the service's doc comment names: it opens and follows each toggle
  as a tooltip and a flyout do, each way, and opened inside a scope that requests Dark it turns both rows red.
  A variant test's expected values no longer read the service it checks.
- **Verified on Windows**, after the judge's fixes. The solution's Release build, not incremental, with
  warnings as errors, has 0 warnings. Every test of both families ran, 1216, of which 1200 passed and 16
  skipped, the skips those of before. `repo-conventions check` conforms, and the docs check finds every class
  the changed rows cite.

**`plans/00006` step 3: `ThemeModeTemplate`, its six `DialogStrings` keys, and the service putting it in the
application.**
- **Measured first, under Semi on the headless platform.** With the template in the application, a button's
  content, a menu item's header, a toggle switch's off content, a list box's items and a closed combo box's
  selection box each show a mode's glyph and label. A button and a list box's item are named by the panel's
  name; a menu item and a toggle switch report no name, as the plan's Limits say. A closed combo box's value
  is the selected mode's `ToString()`, `Dark` under a resolver that marks every key, whether or not it has
  been opened; only while it is open is it the item's name, the Limit that has `docs/appservices.md` show a
  selector as a list box. Semi hides a switch's on content until the switch is checked, and builds nothing
  for it until then. UI Automation's toggle of a switch clicks it, so it runs a command bound to the switch
  (`ToggleButtonAutomationPeer.cs`), and Avalonia binds a method as a command through a compiled binding, and
  through a reflection binding outside native AOT (`BindingPlugins.cs`, 33 to 37).
- **The template**, in `.Avalonia`: `ThemeModeTemplate`, an `IDataTemplate` matching the three modes. Each
  mode's content is a panel named by the mode's name, holding the glyph's text block, of the class
  `ThemeModeGlyph`, and then the label's, of the class `ThemeModeLabel`, both public constants. Each value gets
  content of its own, recycling none. `Names` converts a mode to its name.
- **The keys**, in `DialogStrings`: `LabelThemeLight`, `LabelThemeDark` and `LabelThemeSystem`, "Light", "Dark"
  and "System", and `NameThemeLight`, `NameThemeDark` and `NameThemeSystem`, "Light theme", "Dark theme" and
  "System theme", each read when the content is built.
- **The service** adds the template to its application's data templates when built, unless a template there
  matches a mode, so a host's declared first wins and a second service adds none; a refused mode adds none.
- **The tests**: `ThemeModeTemplateTests`, 18 cases in 14 methods, under Semi where they show content, a switch
  and a list box among them wired to the service as a host's markup wires them: the switch's `IsChecked` bound one way to `IsDark`
  and its `Command` to `Toggle`, its name through `Names`, and the list box's `SelectedItem` bound both ways to
  `Mode`. `DialogStringsTests` gains the six keys in its tables and two tests of their own, 4 cases, and
  `AvaloniaThemeServiceTests`' refused-mode test asserts that no template was added.
- **Seen red.** 19 planted breaks, one at a time, each turned red the tests aimed at it: every one of the 13 new
  test methods at least once, and the refused-mode test's new line; restored, the tree was green. They include
  the service adding no template, adding one where one matched, or looking for its own type alone; a class
  dropped; the glyph after the label; the panel unnamed, or named by its label; a template that recycles; and
  the words read once, through another mode's key, or past the resolver's fallback.
- **The judge**, in a clone of its own, reproduced the build, the suite, the conventions check and each
  measurement, and found every claim held, with caveats. Three of its eight planted breaks survived: the
  service reading only the application's first template, asking a host's template about System alone, and
  putting its template in `Application.Current` in place of the application it is given. Three tests now hold
  them, each red with its break planted and green without. Three phrases claimed more than their tests held,
  and now claim no more: `Names` gives its own text to a mode that is none of the three, not to any value; the
  template's tests run under Semi where they show content; and the Drift's second behaviour is held by a line
  of the refused-mode test, not a test of its own. A host's template that matches one mode stops the
  package's for all three, which step 6's docs say.
- **Verified on Windows**, after the judge's fixes. The solution's Release build, not incremental, with
  warnings as errors, has 0 warnings. Every test of both families ran, 1238, of which 1222 passed and 16
  skipped, the skips those of before. `repo-conventions check` conforms, and the docs check finds every class the changed rows cite.

**`plans/00006` step 4: `ThemeToggleButton`, `TipThemeToggle`, `NameThemeToggleLight` and `NameThemeToggleDark`.**
- **Measured first, under Semi on the headless platform.** A `Button` subclass whose style key is `Button`
  takes Semi's button template, a host's `Button` style and, through its class, a host's `Button.ThemeToggle`
  style; a style naming the subclass, `:is()` included, selects nothing. One that keeps its own style key takes
  `ContentControl`'s default template alone, and no host's `Button` style. A plain button showing a mode is
  named `Dark` before its template is applied and `Dark theme` after, which is why decision 6 gives the button
  a peer of its own. From a button, Avalonia finds a template its window declares before the application's,
  and the application's from a button with no parent.
  - *Collection.* A control removed from a shown window, or left in one that closed, can stay alive until the
    renderer's next tick, so the collection test forces one before each of its three rounds.
  - *Closing a window* detaches its whole visual tree (`TopLevel.cs`, 714; `PresentationSource.cs`, 59;
    `Visual.cs`, 820 to 831), and the listening test sees a button left in a closed window stop listening, as a
    removed one does.
  - *Moving a control.* A control moved at once between two shown windows, a plain text block among them,
    throws in the layout pass of the window it left, that it is on the wrong layout manager; with the jobs run
    between the two steps nothing throws. The tests move a button in two steps, and step 8 tells XamlQuality.
- **The button**, in `.Avalonia`: `ThemeToggleButton`, a sealed `Button` whose style key is `Button`, with the
  style class `ThemeToggle` and the automation id `ThemeToggle`, the public constants `StyleClass` and
  `AutomationId`. Its `Service` is an Avalonia property. It shows the service's `Next` as its content, through
  the first template for a mode in reach, and takes `ThemeModeTemplate`'s defaults as its own content template
  only while attached with none in reach. A click runs `Toggle`. It listens to the service's `PropertyChanged`
  only while attached to a visual tree. Its own peer names it by the theme it shows, read when the name is
  asked, unless the host names it. Its tooltip is read when it is built, and a host's tooltip and id on the
  instance win. What it does beyond the plan is under Drift.
- **The keys**, in `DialogStrings`: `NameThemeToggleLight` and `NameThemeToggleDark`, "Switch to light theme"
  and "Switch to dark theme", and `TipThemeToggle`, "Switch between light and dark theme". The class's doc
  speaks of its controls beside its windows.
- **The tests**: `ThemeToggleButtonTests`, 12 methods under Semi, one of them added after the judge: the plan's
  six points and the drift's.
  `HostThemeService`, a service of the host's own in the tests, puts no template in the application and counts
  its listeners. The collection test asserts its two controls first: a button never attached is collected,
  and a control the service holds is not. `DialogStringsTests` gains the three keys in its tables and two tests
  of their own, 4 cases.
- **Seen red.** 31 planted breaks, one at a time, each turned red the tests aimed at it: every one of the 11 new
  test methods and both new strings tests at least once; restored, the tree was green. They include the button
  keeping its own style key or losing its class; showing `Mode`, or following no change of `Next`; never taking
  the template's defaults, taking them whatever is in reach, never giving them up, or looking only when attached;
  replacing the host's content template, or taking it away; a click that does not toggle, or throws without a
  service; a stock button's name, the two names swapped, a name kept from its first asking, read past the
  resolver or from `Next` again; the host's name or label ignored; no tooltip or id, or both set again over the
  host's; listening once detached, to a service set while detached, or to the old service once another is set;
  and nothing new shown when attached again.
- **The judge**, in a clone of its own, reproduced the build, the suite, the conventions check and the
  measurements it re-ran, and found every claim held, with caveats. Three of its 33 planted breaks survived:
  - the button left marked attached once detached, which let it listen to a service given it then;
  - the template's defaults taken while detached, which let them beat a content template a host's
    `Button.ThemeToggle` style sets;
  - a change raised for every property at once ignored, which nothing claimed.

  The listening test now gives a button left in a closed window a service and finds it unheard, and asserts
  that a button not yet shown takes no template. The content-template test adds a template a host's style
  sets. A test of its own raises one change for every property, under no name and under an empty one, which
  the doc comments now claim. Each survivor then turned its own test red and no other, as did the empty name
  alone. At its word the class's doc says that the button reads its service when given one, and a test's
  summary is reflowed.
- **Verified on Windows**, after the judge's fixes. The solution's Release build, not incremental, with
  warnings as errors, has 0 warnings. Every test of both families ran, 1254, of which 1238 passed and 16
  skipped, the skips those of before. `repo-conventions check` conforms, and the docs check finds every class
  the changed rows cite.

**`plans/00006` step 5: the three sweeps, and the rules for common controls.** Tests and documents only.
- **The theme sweep.** `AssemblyQualityTests.BNAQ1010_no_theme_is_requested_outside_AvaloniaThemeService` confines
  every use of `RequestedThemeVariant` and of `RequestedThemeVariantProperty`, on `Application`, on
  `ThemeVariantScope`, and on `TopLevel` and every type that derives from it, to `AvaloniaThemeService`. Measured
  first, at `b501135` on 2026-12-02: 442 method bodies read, nothing found or skipped, and one use, allowed, the
  service's set of the application's `RequestedThemeVariant` in `Request`, which the test asserts as its positive
  control.
- **The table of controls.** `CommonControls`, beside `DialogWindows` in the tests' `Dialogs/`, holds every control
  class the package declares, a window aside: today `ThemeToggleButton`, built with an `AvaloniaThemeService` over
  the test's application, its style class `ThemeToggle` and its id spelt out. `DialogAccessibilityTests` holds the
  table complete by reflection, as the table of windows is, and each row's control to its class and its style
  class. Its three walks, and `DialogStringsTests`' walk, take each control alone in a window, whose title is empty,
  since a window's own, "Window", is Avalonia's word, which the strings walk found on its first run. The toggle's row
  pins four keys: its name and its tooltip, and the name and the label of the mode it shows.
- **The table of templates.** `CommonTemplates` holds every data template class the package declares, held complete
  the same way, with sample values: today `ThemeModeTemplate` with `ThemeModes.All`. For each value the template
  must match it and build content whose root has a name its peer reports, not blank and with no symbol. By the
  maintainer's choice of 2026-12-03 the strings walk reads that content too (Drift), pinning the six keys it shows.
- **The rules.** The root `AGENTS.md` gains "Common controls": decision 7's twelve rules, stated without either
  family's types, each beside what meets it in AppServices and in ScopedEditors, where `BNCQ1012` holds the lines
  and the trimmed publish's baseline the trim analyser, and "not yet" stands elsewhere. Its invariants for names,
  strings and the IL sweeps extend to the controls and templates, and so do `src/AGENTS.md`'s rows, which gain the
  theme sweep, the standard control underneath with its style class, the state shown through a template the service
  puts in the application, and listening only while attached, each citing its tests. `tests/AGENTS.md` gains the two
  tables' rules.
- **Two tests renamed**, since they now read three tables: `DialogStringsTests`'
  `Every_window_in_the_table_of_windows_has_its_strings_listed` is
  `Every_row_of_the_tables_of_windows_controls_and_templates_has_its_strings_listed`, and
  `Every_key_is_shown_in_a_window_of_the_table_or_held_by_a_test_of_its_own` is
  `Every_key_is_shown_in_a_row_of_the_tables_or_held_by_a_test_of_its_own`.
- **Seen red.** Each of 18 planted breaks turned the tests aimed at it red, one at a time, the three classes run on
  each and every file restored after:
  - the theme sweep: a theme requested on a window and through a window's `SetValue`, on the application outside the
    service and through its `SetValue`, and on a theme variant scope in a template's content and through its
    `SetValue`, each a finding; and the service requesting nothing, which fails its positive control;
  - the table of controls: a control class missing from it, a control without its style class, with a blank id, with
    a blank tooltip, with a symbol in its name, and with a tooltip the resolver does not give;
  - the table of templates: a template class missing from it, a root with no name, a root named with a symbol, a word
    the resolver does not give, and a sample value the template does not match.
- **The judge**, in a clone of its own, reproduced the build, the suite, the conventions check and the theme sweep's
  measurement, found all 18 planted breaks red and every cited test present, and found every claim held, with
  caveats. #69 had merged before it reported, so what it found is held with step 6, in a commit of its own:
  - two rows of `src/AGENTS.md` named the tables' tests as guards of more than they check. Two tests now hold each
    rule for every row:
    `DialogAccessibilityTests.Each_control_in_the_table_takes_the_style_key_of_the_standard_control_it_derives_from_and_sets_no_template_of_its_own`,
    red with the button keeping its own style key, taking `ContentControl`'s, or setting a control template or a
    control theme of its own; and `Each_template_builds_new_content_each_time_it_is_asked_and_recycles_none`, red
    with the template keeping the content it built for each mode, or recycling what it is handed. Each break turned
    its test red alone, and restored, the class was green, 34 tests;
  - a theme set through `ActualThemeVariantProperty`, the plan's Limit, or through a property looked up by its name
    in Avalonia's registry passes the theme sweep, which its row in `src/AGENTS.md` now says;
  - the walks read each window's and each control's logical tree, the names walk its context menus too and the
    strings walk its tooltips that are strings, and of a template's content the root alone: the names and strings
    rows of `src/AGENTS.md` now say so, and the root invariants say "class" where the tables hold classes, and a
    root "with a name" where the sweep checks no more;
  - renaming the walks' theory parameter from `window` to `row` changed the display names of 24 test cases, every
    window still walked.

  Three of its caveats go beyond the plan, and wait for the maintainer's word (Next). With the fixes, on Windows,
  the solution's Release build, not incremental, with warnings as errors, has 0 warnings; every test of both
  families ran, 1267, of which 1251 passed and 16 skipped, the skips those of before; `repo-conventions check`
  conforms; and the docs check finds the 28 tests the changed rows cite.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors, has 0 warnings.
  Every test of both families ran, 1264, of which 1248 passed and 16 skipped, the skips those of before.
  `repo-conventions check` conforms, and the docs check finds every test the changed rows cite.

**`plans/00006` step 6: the controls in `docs/appservices.md`, and what each package ships.** Documents, and one
test.
- **`docs/appservices.md`**, the packages' nuget.org page, gains "Controls": a table of the package's controls, each
  with what it does, its template, its keys, its style classes and the service the host builds, today
  `ThemeToggleButton`; then the theme switch for hosts: the contract and the service, built once with the stored
  mode and `Mode` stored again at each change; what each mode shows; the button; a menu item, a switch and a
  selector, in markup that binds each as a test binds it; styling; and replacing the template, a host's template on
  the application for one mode stopping the package's for all three while the button takes the package's defaults
  for a mode it does not match. The Limits a host meets are said where they bear. "Dialog strings" gains the nine
  keys, and says that a control reads its tooltip when it is built and its name when asked, and a template its words
  when it builds its content; "Log lines" gains `[Theme.Toggle]`; the package table names the theme; and "Upgrading
  from 2026.4.1130" names the six types, the nine keys, the three style classes and the line.
- **What each package ships.** The root `AGENTS.md`'s "What AppServices is" names the theme's contract in
  `.Abstractions` and the service, its template and its button in `.Avalonia`, and the root `README.md`'s row names a
  theme switch. `src/AGENTS.md`'s table named the types with steps 2 to 4.
- **A menu item wired to the service.**
  `ThemeModeTemplateTests.A_menu_item_wired_to_the_service_shows_the_theme_a_click_switches_to_and_a_click_toggles`
  wires a menu item as the docs show it: its header bound to `Next`, its command to `Toggle`, and its name through
  `Names` (Drift). Each of five breaks planted alone turned it red: `Names` giving Dark's label, `Toggle` leaving the
  mode, the service adding no template, and the test's header bound to `Mode` or its name bound without `Names`;
  restored, its class was green, 19 tests.
- **The markup, run.** A scratch Avalonia app outside the repository held the docs' markup and the service's code as
  written, with compiled bindings on. Built against the five packages packed from this tree, it built with no
  warning, and run on the headless platform under Semi, 48 checks passed: what the button, the menu item, the switch
  and the list box show and are named, as built from a stored Light and after each of the four set the mode; the
  host's settings following each change; and the two styles reaching the button and the glyph.
- **Package validation** against `2026.4.1130`, each of the five packages packed with `EnablePackageValidation`: no
  breaking change. A control that made `LogRedaction.IsSensitive`, public in `2026.4.1130`, internal failed the pack
  with `CP0002`, so the baseline is compared.
- **The judge**, in a clone of its own, reproduced the build, the suite, the conventions check, package validation
  with a control of its own, and the docs' markup and code, which a script copied into an app of its own and ran
  with real pointer clicks, and refuted two claims:
  - the switch the docs showed went out of step with the theme when its knob was dragged: a drag turns a switch on
    or off without a click (`ToggleSwitch.cs`, 227 to 252), so its `Command` never ran, and step 3's test and the
    scratch app had toggled it only through UI Automation, which clicks it. The docs now wire it through a handler
    of `IsCheckedChanged`, which toggles the theme whenever the switch no longer shows it, and step 3's test wires
    it so and drags its knob on and off and taps it; with the `Command` put back, the test is red at the drag
    (Drift);
  - CI was not green: GitHub gave the macOS job no runner, and the next run is the check.

  At its word, the docs' opening sentence and the two packages' nuget.org descriptions and tags name the theme; the
  docs say that the menu item's command binds a method, which a compiled binding does, and a reflection binding
  outside native AOT; and that under a service of the host's own, any control but the button shows a mode by its
  English name until the host declares the template. Rerun with the switch as the docs now wire it, the scratch app
  passed 84 checks, a tap and a drag of the knob each way among them. With its fixes, on Windows, the solution's
  Release build, not incremental, with warnings as errors, has 0 warnings; every test of both families ran, 1267,
  of which 1251 passed and 16 skipped, the skips those of before; `repo-conventions check` conforms; and the docs
  check finds the 28 tests the changed rows cite.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors, has 0 warnings.
  Every test of both families ran, 1265, of which 1249 passed and 16 skipped, the skips those of before.
  `repo-conventions check` conforms. The docs check holds every line "Log lines" quotes, `[Theme.Toggle]`'s among
  them, to a template the packages write at the level its table gives, and finds every table and fence of the
  changed files whole; no changed row cites a test.

**`plans/00006` step 7: AppServices `2026.4.1203`, and step 8's two messages.** On the maintainer's word of
2026-12-03.
- **Released.** Tag `appservices/v2026.4.1203` on `c789dfe`. Release run `47219692012` built, tested, packed,
  checked the packs against `packages.push`, logged in through trusted publishing, pushed the five ids and made the
  GitHub Release, marked Latest, with the five packages.
- **Verified against the feed.** The flat container listed all five within about 17 minutes of the push,
  `.Avalonia` last; each nuspec names AppKit at `c789dfe`; and a project with nuget.org as its only source restored
  all five at `2026.4.1203` with no HTTP cache. The registration index, which `dotnet add package` and the IDEs
  read, listed four of them at 22:57 UTC and `.Avalonia` by 22:59.
- **Step 8.** DiffView was told the ids, the version and the API, and the XamlQuality session four Avalonia
  findings its docs did not hold: `:is()` reaches no subclass that borrows its base's style key; a popup in a
  window's overlay needs a theme; a control moved between two shown windows in one go throws in the layout pass
  of the one it left; and a `ToggleSwitch`'s command misses a drag of its knob. Each text was the one the
  maintainer approved, and neither asks for a reply. The XamlQuality session reported on 2026-12-04 that all four
  landed as measured, in JanusMael/Bennewitz.Ninja.Inspections#177. The first also showed a defect in its own
  `BNXQ1009` and `BNXQ1010`, which read `:is()` against a control's own type rather than its style key, fixed in
  JanusMael/Bennewitz.Ninja.Inspections#178 and released in XamlQuality `2026.4.1204`: stricter where a style picks
  such a type by `:is()` of its own name. ScopedEditors runs both rules (`GeneratedRowRuleTests`), and its markup
  holds no `:is(` (read on 2026-12-04), so the tests' pin stays at `2026.4.1111` until the maintainer's word: the
  newer release would read the same here.

**The theme sweep's canary, the first of the step 5 judge's three caveats.** By the maintainer's choice of
2026-12-03.
- **What it holds.** The theme sweep confines six members, `RequestedThemeVariant` and
  `RequestedThemeVariantProperty` on `Application`, `ThemeVariantScope` and `TopLevel`, and its one standing
  positive control was the member the package uses, the service's set of the application's property: a rule that
  had stopped matching any of the other five would have read the package clean. `ThemeRequestCanary`, in the
  tests, uses each of the six, by setting the property and by giving `SetValue` its field, on an application, a
  theme variant scope and a window, whose uses bind to `TopLevel`'s own members.
  `AssemblyQualityTests.BNAQ1010_the_theme_sweep_s_rule_reports_each_member_it_confines_where_ThemeRequestCanary_uses_it`
  runs the sweep's rule, now one definition the two share, over the test assembly, and requires the reading to
  list one use of each in the canary, none allowed, and a finding at each use's line. The tests' own theme
  requests, which the rule reports there too, are not counted.
- **Seen red.** Each of four defects planted alone turned the canary's test red, the sweep staying green under each:
  the canary giving `SetValue` a window's title in place of `TopLevel`'s field; the rule without `TopLevel`'s field,
  a confinement that matches nothing; the rule allowing the canary; and that again with the reading's assertion
  taken out, which the findings' assertion caught alone. Restored, the class was green, 12 tests.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors, has 0 warnings.
  Every test of both families ran, 1268, of which 1252 passed and 16 skipped, the skips those of before.
  `repo-conventions check` conforms, and the docs check finds the nine tests the changed rows cite.
- The root `AGENTS.md`, `src/AGENTS.md` and `tests/AGENTS.md` name the test beside the sweep.
- **The judge**, in a clone of its own, reproduced the build, the suite's totals with `main`'s 16 skips by name, the
  conventions check and the docs check, and 22 planted breaks: each of the canary's six uses taken out, and each of
  the rule's six confinements dropped, turned the canary's test red, and the sweep only for the member the package
  uses; a theme requested in the package four ways turned the sweep red; and the record's four plants reproduced.
  At its word, the canary's remarks say "counts" where they said the canary's were the only uses of the other five
  a test reads, since the rule reads the tests' own `TopLevel` call too, and say that nothing holds the rule's
  widening of `TopLevel`'s two confinements to its subtypes, which no type Avalonia ships puts to use; and the
  findings' check matches a member's name whole, since the property's name begins its field's.

**`plans/00011`, the entry point's output and error writers, approved 2026-12-08** and committed on its own
(JanusMael/Bennewitz.Ninja.AppKit#74, merged on 2026-12-09).
- **What it answers.** Templates' `plans/00015`, approved on 2026-12-07, runs a console app's cases in one process,
  each through the app's own entry code with streams of its own, and asked for it (its decision 3): `AppMainOptions`
  gains an output and an error writer, and `--version`'s answer and every report go through them; its step 1 asked
  which run reports an exception raised on another thread while runs share the process. The maintainer approved
  the reply that day: AppKit takes the request as `plans/00011`.
- **The maintainer's choices of 2026-12-08**, in the plan, approved as its fifth draft after four reviews:
  - a report a process-wide event raises stays on the process's `Console.Error`, as today, which narrows
    Templates' "every report" (decision 3);
  - the package flushes only a writer a run is given, so a run given none behaves as before (decisions 1 and 4).
- **Templates was told of decision 3** on 2026-12-09, in a text he approved, and records it in its `PROGRESS.md` as
  drift from its decision 3 (JanusMael/Bennewitz.Ninja.Templates#141, open when read on 2026-12-09); its step 2
  starts when it is sent the version.

**`plans/00011` step 2: `AppMainOptions.Out` and `Error`**, built 2026-12-09 as decisions 1 to 4 and 6 give them.
- **The API.** `Out` and `Error`, each a `TextWriter?` with `init`, at the end of the record, each with a doc
  comment of its own; the record's summary names them. Null, the default, is the process's `Console.Out` or
  `Console.Error`, read at each write and never flushed, so a run given no writer writes as before. A given writer
  is used as given, never wrapped or disposed, and flushed after each write.
- **Where each report goes.** `AnswerVersion`, `Begin`, `Failed` and `End`, `AppMain`'s own path, hand the run's
  error writer to what they report through, and every event handler hands `ConsoleError`, a constant null, which is
  the process's `Console.Error`; `ReportFatal`, `Invoke` and `EndWith`, which both reach, take their writer from
  their caller. `--version`'s answer goes on the given `Out` unguarded, so a write or a flush that throws fails the
  run, exit 1. A report's write and its flush share one guard, so an error writer's throw from either is dropped,
  and the next report still tries the writer.
- **The comments.** The two members' doc comments, the record's summary, a remark on `EntryRun` saying where a
  report goes, and the comments of the lines the step rewrote came with the code; the other comments that name
  stdout or stderr are step 4's.
- **The tests**, 52 cases more, three of them added after the judge. `AppMainTests`, 51:
  - `--version`'s answer on a given `Out` in each kind, flushed and ended by the writer's own line break, neither
    given writer disposed, and nothing on the console;
  - each report of a run's own path, in 20 cases over the kinds that make it: a missing version, a usage error, a
    failure, one after Ctrl+C, `OnFatal`'s throw after a failure, and the start line's, the exit line's and the
    flush's throws. Each case runs given no writer and then given two, and the given error writer gets the
    console's text, flushed report by report, each ended by the writer's own line break as the console's is, with
    nothing on the console, neither given writer disposed, and the console's writers never flushed;
  - a design-time tool's stop, the other way `End` ends a run, its ending callbacks' throws held as the reports
    above, in each kind, in a test of its own, since that run returns no code to compare;
  - `OnFatal` finding the fatal report already flushed out of a writer that holds what it is given until its
    flush, in each kind;
  - given no writer, the console's writers of the moment, the error writer redirected during the work, and neither
    flushed, in each kind;
  - each report a process-wide event raises on the console, never flushed, and nothing on the given writers,
    neither written nor flushed, in 10 cases: an exception on another thread, with `OnFatal`'s throw and the
    ending callbacks', in each kind; a task exception nobody observed, with its filter's throw and its callback's,
    through the real event and a collection; Ctrl+C's cancellation failing; and the ending callbacks' throws at
    SIGTERM and at the process's exit;
  - a given `Error` whose `WriteLine` throws, and one whose `Flush` alone does, each leaving the exit code and every
    callback after it; and one that throws on its first write alone, which still gets the report after it,
    `OnFatal`'s throw;
  - a given `Out` whose `WriteLine` throws on `--version`, and one whose `Flush` alone does, in each kind: exit 1,
    the report on the given `Error`.

  `With_changes_one_member_and_keeps_the_rest` now changes `Error` and keeps the other seven members.
  `AvaloniaDiagnosticsEntryPointTests`, 1: `EntryPointOptions()` sets neither writer.
- **Seen red.** Each of 53 planted breaks turned the tests aimed at it red, one at a time, each run against
  the two classes once the judge's fixes were in, and every new case was red under at least one; restored, the
  tree was green, 181 of 181:
  - `--version`'s answer on the console whatever `Out` holds, left unflushed, and guarded;
  - a report on a given writer left unflushed, flushed outside the guard, flushed once when the run ends, and
    written without its line break;
  - a line ended by `Environment.NewLine` in place of its writer's `WriteLine`, on a given error writer, on a given
    `Out` and on the console;
  - every report on the console whatever `Error` holds;
  - the console's error writer read when the run starts, and the console's error and output writers flushed;
  - the console's writer itself handed over where null belongs, so that it is flushed, at each of the fifteen
    places a report's writer is chosen;
  - each report of a run's own path sent to the console, one break for each place a writer is handed over, ten;
  - each report an event handler makes sent to the run's error writer, one for each place, eight;
  - the run's given error writer flushed at the process's exit, from the event's thread;
  - the given writers disposed when the run ends, and the given `Out` after its answer;
  - a writer that threw once dropped for good, and the guard holding the console's throws alone;
  - an output writer set in `EntryPointOptions()`.
- **The judge**, in a clone of its own, reproduced the build, the suite's totals, the six lines the public surface
  gains and twelve of the 31 planted breaks, and found every claim held, with caveats. Nine of its 17 planted
  breaks survived:
  - the console's writer itself handed over where null belongs, at five places: the plan's console "never flushed
    by the run" was held for `--version` and the fatal report alone;
  - a design-time tool's stop, `End`'s other way, writing its ending callbacks' throws on the console whatever
    `Error` holds, since no test gave that run a writer: the places a writer is handed over on the run's own path
    were ten, not the nine planted;
  - the given writers disposed when the run ends, which decision 1 rules out;
  - a given writer flushed twice for a report, and the run's given error writer flushed at the process's exit,
    from the event's thread, which it judged broke no decision as worded.

  It noted too that a report ended through its writer's `WriteLine`, the plan's requirement d, was held only
  because one test's failing writer throws from `WriteLine` alone. The tests now count the flushes of the
  console's writers, and of the writers a process-wide event's run is given; give the console's error writer and
  the given ones a line break no platform uses; record a given writer's disposal; and hold the design-time stop in
  a test of its own, 3 cases. Planted again, each survivor but the double flush turned its tests red, and so did 14
  breaks more, all in the list above: the console's writer itself at the other ten places, the given `Out` disposed
  after its answer, and the three line breaks.
- **Verified on Windows**, after the judge's fixes. The solution's Release build, not incremental, with warnings as
  errors, has 0 warnings. Every test of both families ran, 1320, `main`'s 1268 and the 52 new cases, of which 1304
  passed and 16 skipped, the skips those of before: the native probe's runs with no binary named, the signal
  tests, Windows Terminal's and the Linux share test. `repo-conventions check` conforms. The console probe,
  published with native AOT for win-x64 with no warning, passed `EntryPointProbeTests` against its binary, the
  four signal tests skipped as they are on Windows; CI's `aot-linux` runs them.

**`plans/00011` step 3: package validation**, a check run by hand on 2026-12-09, which changes no file.
- **No break.** A pack of `Bennewitz.Ninja.AppServices.EntryPoint` at `eb78c4a`, with `EnablePackageValidation`
  and `PackageValidationBaselineVersion`, SDK 10.0.405, exited 0 against `2026.4.1110` and against `2026.4.1203`,
  each reporting "APICompat ran successfully without finding any breaking changes".
- **Seen red.** Two controls, each a member made internal in a copy of the tree: `Usage`, which both baselines
  hold, broke against each with CP0002; `WriteLogLine`, which `2026.4.1110`'s class did not have, broke against
  `2026.4.1203` alone. So each pack read its own baseline, which the logs at `-v:n` never name. The judge's fixes
  change no source, so the result holds after them.

**`plans/00011` step 4: the docs**, written 2026-12-09. Documents and comments only.
- **`docs/appservices.md`**, the packages' nuget.org page, in "Entry point": exit codes 1 and 2 name the run's error
  writer; the fatal report's sentence and the paragraph on a task exception nobody observed say which stderr; a
  paragraph on `Out` and `Error`, with the plan's example, where a given writer gets each answer or report as one
  `WriteLine`, flushed after it, and is never disposed; a writer that throws; and what a process-wide event raises,
  on the process's stderr whatever a run was given. In "Log lines", the sentence on a writer that formats a string.
  And "Upgrading from 2026.4.1203": nothing breaks, a run given no writer writes as before, and the record's
  `ToString()` prints the writers it holds.
- **The comments** that named stdout or stderr now name the run's writer on its own path and the process's stderr
  for a process-wide event: `AppMain`'s remarks; `AppMainOptions`' remarks, `Usage`, `WriteLogLine`, `OnFatal`,
  `OnUnobservedTaskException` and `IsBenignException`; `EntryRun`'s remarks, `AnswerVersion` and a comment in the
  unobserved handler; `LogLineWriter`; and `UsageException`. The package's `Description`, its row in the README and
  the root `README.md` name stderr, the default, and stay, as the plan's Scope says.
- **The `AGENTS.md` rows.** The root's exit-code invariant puts the fatal report on the run's error writer, or for an
  exception on another thread on the process's `Console.Error`, in the plan's words; a new invariant holds decisions
  2 and 3, as the Scope asks, with the flushes and throws of decisions 1 and 4 beside them, and decision 6, that
  `EntryPointOptions()` sets neither writer, guarded by the ten tests of the writers; and the `AppMainOptions`
  invariant names `2026.4.1203` and its pack. `src/AGENTS.md`'s row for the project names the writers, and a rule
  says a report's path decides its writer, never its thread. `tests/AGENTS.md`'s `EntryPoint/` row names what the
  writers' tests hold; its `AvaloniaUI/` row, among the lines the Scope's Out keeps, gained a clause for the test of
  decision 6 that step 2 added in a class the row lists; its words on stderr stay.
- **The example, run.** A scratch app outside the repository held the README's example inside the run method it
  describes, built against this tree with warnings as errors, and ran it with writers of its own: `--version`'s
  answer on the given `Out`, exit 0; a failure's report on the given `Error`, exit 1; a usage error's, exit 2; and
  nothing on the console.
- **The judge**, in a clone of its own, reproduced the build, the suite's totals and the conventions check, read CI
  green on the commit, and ran the two packs of the `AppMainOptions` invariant, with a control seen red. It built the
  README's example into a run method of a scratch app, which passes 39 checks of what the paragraphs around it say,
  run again here, among them a thread crashed in a child process whose run was given writers over files: the report
  went to the process's stderr and both files stayed empty. It found every claim held, with four caveats, each now
  answered:
  - "`OnFatal`'s throw after it" read as after a failure that follows Ctrl+C, when no `OnFatal` runs, and a callback's
    throw "while the run begins or ends" left SIGTERM, another thread's exception and the process's exit to the
    paragraph after it. The README says "after a failure", decision 2's words, and names those three ends there;
  - the new invariant cited `EntryPointOptions()`' test and never said what it holds; it holds decision 6 too;
  - the `AvaloniaUI/` row's clause went beyond the Scope unrecorded; it is recorded above;
  - this record counted 17 tests where the changed rows make 17 citations of 11.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors, has 0 warnings.
  Every test of both families ran, 1320, of which 1304 passed and 16 skipped, the skips those of before.
  `repo-conventions check` conforms. The docs check finds the 11 tests the changed rows cite, in 17 citations, holds
  every line "Log lines" quotes to a template the packages write at the level its table gives, and finds every table
  and fence of the changed files whole. After the judge's fixes, which change markdown alone, the docs check and
  `repo-conventions check` ran again, with the same results.

**`plans/00011` steps 5 and 6: the release, and the version to Templates**, on 2026-12-10, which complete the plan.
- **Released.** AppServices `2026.4.1210`, on the maintainer's word of 2026-12-10: tag `appservices/v2026.4.1210` on
  `6a0c3bd`, created through the admin role's bypass of the `release-tags` ruleset, which restricts creating,
  updating and deleting a release tag. Release run `48592432450` built, tested, packed, checked the packs against
  `packages.push`, logged in through trusted publishing, pushed the five ids and made the GitHub Release, marked
  Latest, with the five packages. Since `2026.4.1203` it changes `Bennewitz.Ninja.AppServices.EntryPoint` alone, by
  the writers of steps 2 and 4; the family's other four ids carry only the README step 4 rewrote. ScopedEditors,
  unchanged since `2026.4.1116`, was not released.
- **Verified against the feed.** The flat container listed the first id, `.EntryPoint`, about half an hour after the
  push and the last, `Bennewitz.Ninja.AppServices`, nearly an hour after it, where `2026.4.1113`, `2026.4.1130` and
  `2026.4.1203` took about 8, 25 and 17 minutes; each nuspec names AppKit at `6a0c3bd`; and a project with nuget.org
  as its only source restored all five at `2026.4.1210` with no HTTP cache. The registration index, which
  `dotnet add package` and the IDEs read, listed all five by 18:21 UTC.
- **Step 6.** Templates was sent the version once the feed held it, in the text the maintainer approved, and adopted
  it the same day in JanusMael/Bennewitz.Ninja.Templates#142, its `plans/00015` steps 2 to 4, merged on 2026-12-10:
  its `bbconsole` template's run method passes its streams through `Out` and `Error`. It released Templates
  `2026.4.1210` that day, which it reports pins AppServices `2026.4.1210` in every app template and completes its
  `plans/00015`. Templates reports that its parity tests give a case run in-process and the same case run as a
  process the same exit code, stdout and stderr, byte for byte, on Windows and on Linux in its CI, the exit-1
  report's stack trace included, which `plans/00011` left to the runtime and did not measure. Its messages ask
  nothing, so they need no answer.

**`plans/00010` step 2: the words**, built 2026-12-11 as decision 8 gives them. Nothing is released.
- **The move.** `WrapperStrings` moves from `ScopedEditors.AvaloniaUI` to `ScopedEditors.ViewModels`, under
  `Localization/`, its namespace `Bennewitz.Ninja.ScopedEditors.ViewModels.Localization`, which the `loc` prefix of
  `PropertyEditorWrapper.axaml` and `AccessibilityNames.axaml` now names. Its 17 released keys keep their names and
  defaults, and it gains the plan's 65, 82 in all, each a property that reads `Resolver` each time it is read.
- **What reads it.** `PropertyEditorViewModel.DangerAccessibleText`, through `NameDanger` and the four
  `NameSeverity*`; `Watermark`, through `LabelNotSet` and `LabelInherits`; an inherited list's `InheritedDisplay`,
  through `LabelItemCount`; `StringArrayPropertyEditorViewModel.AddItemWatermark`, through `LabelExample` and
  `LabelAddItemPrompt`; `DefaultPropertyEditorFactory.NoStructuredEditorNotice`, now a property, through
  `LabelNoStructuredEditor`; `BoolToStatusTextConverter`'s three words; and `BytesToHumanReadableConverter`'s four
  units, its public `Format` included, through `LabelBytesFor`, `LabelKilobytesFor`, `LabelMegabytesFor` and
  `LabelGigabytesFor`. A value fills its text in the current culture, and a setting's `true` and `false` still show
  as the settings spell them. `EnumOption.ToString()` gives its value, so a closed strict-enum combo box reads it,
  where its peer read the record's `EnumOption { Value = …, Description = … }`.
- **A host's text that fails.** A resolver that throws, or answers null or blank text, or a text whose placeholder
  cannot be filled, gives the default, and a key given back gives it unreported. Each key's first failure while
  `ReportFallback` is set is reported once, with the key, the reason, `threw`, `gaveNull`, `gaveBlank` or
  `badPlaceholder`, and the exception where there is one: the key joins a concurrent set before its report is
  called, a report's throw is swallowed, and a failure while no report is set is not remembered.
  `ResetForTesting` puts the resolver and the report back and forgets the keys. Step 3's `Editors.axaml` sets the
  report.
- **Choices within the plan**, where it names no form:
  - the namespace follows the project's folder;
  - `ReportFallback` is an `Action<string, string, Exception?>`, the key, the reason and the exception, so that
    step 3's Warning writes `key=` and `reason=` from what it is given;
  - the four bytes methods are public, since the Avalonia package calls them and the two packages can resolve at
    different versions, the reason `src/AGENTS.md` keeps AppServices' packages from each other's internals; the
    four only the view models call, `NameDangerFor`, `LabelInheritsFor`, `LabelItemCountFor` and
    `LabelExampleFor`, stay internal;
  - a severity that is none of the four is named by its number, as its `ToString()` gives it;
  - `BytesToHumanReadableConverter` keeps the current culture whatever culture a binding passes it, as `Format`,
    which takes none, must.
- **What breaks**, so the commit is marked `!`: the namespace, `NoStructuredEditorNotice` from a constant to a
  property, and what `EnumOption.ToString()` gives. Step 9's upgrading note names them, with `ReportFallback` and the
  four bytes methods (decision 16).
- **The tests**, 14 more. `Localization/WrapperStringsTests`, 13:
  - every key with its property and the plan's default, the released 17's unchanged, and no other key; each
    property asking the resolver for its own name and showing what it gives;
  - a resolver that throws, gives null or gives blank text: every word and every fill method, read twice, gives
    its default, filled in the current culture, with one report for each of the 82 keys, its reason and its
    exception;
  - a text whose placeholder cannot be filled gives its default, filled, and one report, `badPlaceholder` with the
    `FormatException`, and one that leaves its placeholder out shows without its value, unreported;
  - a key given back gives each default, unreported; a report that throws leaves each word its default and each
    key offered once; a key that failed before any report was set is reported at its next failure after one is;
    eight threads reading every word at once, under a failing resolver and a slow report, read each default and
    report each key once; and `ResetForTesting` puts the resolver and the report back and forgets the keys;
  - with no resolver, and under one that marks every key, each word a view model or a converter shows, in 24 rows:
    `DangerAccessibleText` for each severity and for one that is none of them, `Watermark` with nothing inherited
    and with a value, an inherited list's `InheritedDisplay` and its `Watermark`, `AddItemWatermark` with an example
    and without, `NoStructuredEditorNotice` and the notice the factory gives a shape it cannot edit, the status words
    for true, false and null, and `Format`'s four units and the converter's, given an `int`, a `long` and a `double`
    and the invariant culture, each number in the current culture, German in the test.

  `Controls/PropertyEditorWrapperValueTests`, 1: a strict enum's row rendered in a window, its combo box closed,
  whose automation peer's value is the option's, `safe`. Three test files take the new namespace.
- **Seen red.** Each of 44 planted breaks turned the tests aimed at it red, one at a time, in three runs, each in a
  copy of the branch's tree, against `WrapperStringsTests`, `WrapperStringsNeutralityTests` and
  `PropertyEditorWrapperValueTests`; each copy was green before its first break and after its last, 17 of 17:
  - a host's text: a key given back shown, or reported; a resolver's throw let through, showing the key, or
    reported without its exception; null taken for blank; blank text shown; a text that cannot take its values let
    throw, not reported, its default left unfilled or filled in the invariant culture; and values filled in the
    invariant culture;
  - the report: every failure reported, not each key once; a failure while none is set remembered; a report's
    throw let through; a key added to the set after its report rather than before, which only the eight threads
    catch; and `ResetForTesting` keeping the keys, the report or the resolver;
  - the keys: a property reading another key, a default other than the plan's, a key the plan lacks, a key it has
    removed, a default missing, a default naming a product, a severity named as another, one that is none of the
    four named as Neutral, a danger's severity and explanation swapped, and kilobytes filled through the megabytes
    key;
  - what reads them, each left English alone: `DangerAccessibleText`, `Watermark`'s two words, an inherited list's
    count, `AddItemWatermark`'s two words, `NoStructuredEditorNotice`, the three status words and the four units;
  - and `EnumOption` printing itself as a record, which the closed combo box then read.

  Two of them first failed to build, a catch's variable left unused being an error under warnings as errors, and
  were planted again without it.
- **`src/AGENTS.md`**'s table of what each project ships names `Localization/WrapperStrings.cs` under the view
  models, where the move left it wrong; the words' rows and guards are step 8's (decision 16).
- **The judge**, in a clone of its own, reproduced the build, the suite, the conventions check, the trimmed publish,
  package validation against `2026.4.1116` with a control of its own, the keys against the plan's table and 8 of the
  44 breaks, and confirmed each claim. Two of its own 8 plants survived every test of the family:
  - `LabelBytesFor` made internal, which the friend grants let the Avalonia package go on calling: a test now holds
    the four methods that package calls public;
  - an empty inherited list shown as a count of 0, where it shows no inherited row: a row of the table now holds its
    `Watermark` to `LabelNotSet`'s word, and a test its `InheritedDisplay` to null.

  Each plant turned the new tests red, in a copy of the branch's tree that was green before it and after, 19 of 19.
  The judge noted two changes no validation reports, for step 9's upgrading note: `NoStructuredEditorNotice`, a
  constant become a property, breaks source that uses it where a constant is needed; and the 17 released keys give
  their defaults where a resolver's throw escaped and null or a key given back passed through. A sweep of the Avalonia
  package's IL for any call into the view models' internals, its broader fix for the first plant, is in no step, and
  is the maintainer's to add. With its fixes, on Windows, the solution's Release build, not incremental, with warnings
  as errors, has 0 warnings; every test of both families ran, 1336, of which 1320 passed and 16 skipped, the skips
  those of before; and `repo-conventions check` conforms.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors, has 0 warnings.
  Every test of both families ran, 1334, of which 1318 passed and 16 skipped, the skips those of before.
  `repo-conventions check` conforms. The rooted trimmed publish, run as CI's `trim` job runs it, gives the 3
  warnings of `trimcheck/expected-warnings.txt` and none new.

**`plans/00010` step 3: `Themes/Editors.axaml`**, built 2026-12-11 as decisions 2 and 8 give it. Nothing is released.
- **Measured first**, as the step's row asks, in a scratch library and app of their own on Avalonia 12.1.3: a file
  with no `x:Class`, its root an internal `Styles` of the library's own whose constructor sets a stand-in report,
  reading a word itself and including a file that reads another. Included from an `App.axaml` compiled in the app's
  assembly, as a host's is, and from a `StyleInclude` made at run time, as `HeadlessTestApp`'s is, each through a
  bundle and alone, its root learned the application; added to a window's styles, compiled and at run time, it
  learned that window; and each, taken out, was told it had none. On every path the constructor ran first, then the
  words of the file and of its include, then the owner, so a report set in the constructor is set before the first
  word is read. The app's compiled include is a direct call to the library's public `Build:` method, whose signature
  names the internal type; it built with no warning and ran with no access exception, which XamlX's source, read
  under the first item of Next below, left to this measurement. Each include builds a root of its own. So the step
  went on, where decision 2 would have brought the plan back to the maintainer.
- **The file.** `Themes/Editors.axaml`, its root `EditorsStyles`, internal and sealed, with no `x:Class`, includes
  `EditorColors.axaml` and `AccessibilityNames.axaml`. `SemiBundle.axaml` includes it after Semi's two, in place of
  those two, and a host on another theme includes it alone, in its application's styles or a window's. Built, its
  root sets `WrapperStrings.ReportFallback`, where none is set, to `EditorsStyles.WriteFallbackLine`, which writes
  `[Editor.Strings] key={Key} reason={Reason}` at Warning through Avalonia's logger, its values the key and the
  reason and no exception (decision 11). A report a host sets before the theme is built is kept, and one it sets
  after replaces the package's. Putting the data templates in the owner is step 5's (decision 6).
- **Choices within the plan**, where it names no form:
  - the line is written in Avalonia's `Control` area, as `DataGridCopyValueBehavior`'s is;
  - the root is named for its file, `EditorsStyles`, in the namespace of its folder.
- **Comments and docs.** `ReportFallback`'s doc says the theme sets it; the comments of the bundle, of
  `EditorColors.axaml` and of the package's project say a host on another theme includes `Editors.axaml` alone; and
  `src/AGENTS.md`'s table of what each project ships and the root `AGENTS.md`'s table of packages name it.
  `docs/scopededitors.md` still tells a host on another theme to include the two files, which still brings it the
  colours and the names and not the report; step 9 rewrites it with the upgrading note.
- **The tests**, 6 more, in `Themes/EditorsThemeTests`:
  - through the bundle; alone in the application, the bundle taken out and Semi's theme put in its place; and in one
    window's styles: a flat key of the palette and one of its pair found as brushes under Light and Dark, and a
    `NumericUpDown`'s two spin buttons announcing their words; its root's owner the application, or the window, and
    none once taken out; and, beside the window that includes it, another that does not finding neither;
  - under a resolver that throws for the first of the three words the theme files read, gives null for the second
    and blank text for the third, with no report set when the file is built: the names the files give are the three
    defaults, the report is the package's, and Avalonia's log sink holds one Warning for each, in the `Control` area,
    `[Editor.Strings] key={Key} reason={Reason}` with `threw`, `gaveNull` and `gaveBlank`, which shows the report set
    before the first word was read, since a failure while none is set is not remembered;
  - under a resolver that translates every key, the names the files give are the host's, and nothing is reported;
  - a report the host set before the file is built is kept, and given the three failures, and Avalonia's logger none.

  `TemplatePartAutomationNameTests`' message for an unnamed spin button names the chain of includes, and its remark
  says a test here that reassigns the resolver puts it back, where it said nothing in the assembly reassigned it.
- **Seen red.** Each of 12 planted breaks turned the tests aimed at it red, one at a time, in a copy of the branch's
  tree, against `EditorsThemeTests`, `TemplatePartAutomationNameTests` and `TreeChevronAutomationNameTests`; the copy
  was green before the first and after the last, 17 of 17:
  - the bundle including the two files in place of `Editors.axaml`, or nothing of the package's;
  - `Editors.axaml` without the palette, without the names, or with a plain `Styles` for its root;
  - the root setting no report, replacing a report already set, or setting it only after the words are read, through
    a job posted to the dispatcher;
  - the line written at Information, in another area, without its tag, or with its key and reason swapped.
- **The judge**, in a clone of its own, reproduced the build, the suite, the conventions check, the trimmed publish,
  the spike, 5 of the 12 breaks and the public surface against `main`, and confirmed each claim; it also compiled the
  package's files into a host of its own with no friend grant, where the file alone, the bundle and the file in a
  window's styles each built and ran. Three of its own 5 plants survived every test of the family:
  - `EditorsStyles` made public, which nothing read;
  - `Editors.axaml` given an `x:Class`, its root a public partial class loading itself, which the tests' includes,
    compiled in the package or loaded at run time, still built, where its host's compiled include failed that host's
    build with `AVLN2000`;
  - the bundle including `EditorColors.axaml` itself, beside `Editors.axaml`.

  A test now holds the public `Build:` method a host's compiled include calls, which an `x:Class` takes away, its
  return type the root, and the root internal; another reads `SemiBundle.axaml` and holds `Editors.axaml` the only file
  of the package's it names. Each plant turned them red, in a copy of the branch's tree that was green before and
  after, 19 of 19, beside two of step 3's own breaks planted again. With its fixes, on Windows, the solution's Release
  build, not incremental, with warnings as errors, has 0 warnings; every test of both families ran, 1344, of which
  1328 passed and 16 skipped, the skips those of before; and `repo-conventions check` conforms.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors, has 0 warnings.
  Every test of both families ran, 1342, of which 1326 passed and 16 skipped, the skips those of before.
  `repo-conventions check` conforms, and the rooted trimmed publish gives the 3 warnings of
  `trimcheck/expected-warnings.txt` and none new.

**`plans/00010` step 4: the palette**, built 2026-12-11 as decisions 3, 4 and 5 give it. Nothing is released.
- **Measured first**, as the step's row asks, in a scratch library holding a stand-in palette and an app of their own
  on Avalonia 12.1.3, under Semi 12.1.0 and under Fluent 12.1.3, the palette included from a compiled `App.axaml` and
  through a `StyleInclude` made at run time, four configurations in all:
  - **A style reaches a `Run` by its class.** Each of the four JSON classes coloured a run in a `SelectableTextBlock`,
    and one in a plain `TextBlock`, at the priority of a style, in Light, in Dark, in a variant that inherits neither
    and in Light again, each requested while shown; four of four.
  - **The converter's `{DynamicResource}` follows a change of theme.** Declared in the palette's resources outside its
    theme dictionaries, the converter's `Brush` took each of those themes' values, and a name bound through it held the
    first brush handed out, with one conversion in all; four of four. Avalonia's source gives the reason, under
    `reference/src/Avalonia/src/Markup/Avalonia.Markup.Xaml` (`MarkupExtensions/DynamicResourceExtension.cs` 36-44 and
    `Data/DynamicResourceExpression.cs` 37-66, 96-111 and 131-143): a converter is no resource host, so its lookup is
    made from the owner of the dictionary that holds it, the application, which reads its own resources before its
    styles' and raises each change of its theme. A key a host declares on a window colours the names the class `EnvVar`
    colours, each read from its element, and not a name bound through the converter.
  - **A host's key wins.** A key declared in the application's resources, once or for each theme, and a host's style
    for a class, each added while shown, won over the palette's in Light and in Dark, a key the host left was the
    palette's, and the converter took the host's key, with one conversion; four of four.
  - **Which characters of a scope id a selector parses**, for step 5. Of 108 characters tried in `Border.Scope-a…b`,
    71 leave the class whole: `-`, `_`, the ASCII letters and digits, and letters, a digit, a connector, a joiner and a
    combining mark of other scripts. 8 split it: `#`, `,`, `.`, `:`, `>`, `^`, a space and a tab. 29 are refused: the
    other 24 printable ASCII punctuation marks and symbols, `·`, the en and em dashes, `€` and `✓`, `[` through an
    `IndexOutOfRangeException` out of Avalonia's parser where the rest get its own message. A host's compiled style
    reached each of seven scope classes set from C#, `Scope-Ünïcødé` and `Scope-日本` among them.
  - **The time** `JsonHighlightBlock` takes to show a JSON text of 1,000 lines, 4,865 runs, and of 10,000, 48,589 runs,
    its runs coloured by their classes and their styles applied again at its measure, as it ships, against today's on
    the same texts, the text set while the block is shown and the block built and shown with it:

    | Configuration | Lines | Set while shown, today's / shipped, ms | Ratio | Built and shown, today's / shipped, ms | Ratio |
    |---|---|---|---|---|---|
    | Semi, headless drawing | 1,000 | 923.5 / 956.8 | 1.04 | 1,286.1 / 807.7 | 0.63 |
    | Semi, headless drawing, again | 1,000 | 1,644.5 / 1,673.4 | 1.02 | 2,224.5 / 1,281.8 | 0.58 |
    | Semi, headless drawing | 10,000 | 224,036 / 223,170 | 1.00 | 290,445 / 140,732 | 0.48 |
    | Fluent, Skia rendering | 1,000 | 1,121.7 / 1,162.6 | 1.04 | 1,375.7 / 702.7 | 0.51 |
    | Fluent, Skia rendering | 10,000 | 306,748 / 165,688 | 0.54 | 280,475 / 115,802 | 0.41 |
    | Semi, Skia rendering | 1,000 | 878.5 / 818.2 | 0.93 | 1,185.9 / 595.2 | 0.50 |

    Each figure at 1,000 lines is the median of seven rounds after two warm-ups. At 10,000 lines a show took three to
    five minutes, so each figure there is one round, and one round's figures swing by half from run to run; a first
    run of seven rounds was stopped after its warm-ups, whose ratio with the text set while shown was 1.11. No ratio
    came near the plan's 2. A change of theme while shown, at 1,000 lines, took the shipped block 533.6 ms under Semi
    with headless drawing against today's 1,057.8, 235.1 with Skia against 1,077.5, and 352.0 under Fluent against
    1,161.0, since today's block rebuilt its runs for the new theme.
  - **Found while measuring**, which the row did not ask: a style added to the application while a text is shown takes
    every element's styles away, and Avalonia applies them again only to a layoutable element, at its next measure. A
    `Run` is none, so each run lost its class's colour for its text's own, under both themes; with the block applying
    each run's styles again at its own measure, every run kept its colour and followed a change of theme. A run in a
    plain text block still loses it, and none in the package carries a class.

  So the step went on, where any of the first three failing, or a ratio above 2, would have brought the plan back to
  the maintainer.
- **The palette.** `Themes/EditorColors.axaml` declares 24 colour keys in a Light, a Dark and a Default dictionary,
  Default holding the Light values, and outside them one `EnvVarNameToBrushConverter` under `LE.EnvVarNameToBrush`, its
  brush `{DynamicResource LE.EnvVarBrush}`. Its 22 styles each select by a class alone and set one property from a key
  with `{DynamicResource}`: a text's foreground, a border's fill or its line. A class names no type, and Avalonia's XAML
  compiler types a setter by its style's, so each style names `StyledElement` in `x:SetterTargetType`; without it the
  build failed with `AVLN2200`, which the spike's styles, each naming `Run`, never met. Under
  `reference/src/Avalonia/src/Markup/Avalonia.Markup.Xaml.Loader/CompilerExtensions/Transformers`,
  `AvaloniaXamlIlSelectorTransformer.cs` gives a selector's first part no type (329) and a class its predecessor's (371),
  and `AvaloniaXamlIlSetterTransformer.cs` refuses a setter whose style has none (33-41). `EditorColors` names each key, and the
  converter's, in a public constant, and gives `NoFill`, the transparent fill `TipCell` takes. Each value reads at its
  threshold on Semi's and Fluent's window in each theme, the closest `LE.BoolDisabled` and `LE.DangerText` in Dark,
  4.51:1 on Semi's window, and the divider 1.61:1 on white:
  - seven keys split, the value of each that fell short of 4.5:1 on one ground replaced there by the nearest shade of
    its own hue that reads at it. In Dark, on Semi's window: `LE.LinkBrush` #006B8A to #008AB2, 2.98:1 to 4.54:1;
    `LE.VisitedBrush` #6B3FA0 to #956DC5, 2.44 to 4.53; `LE.EnvVarBrush` #1565C0 to #237FE7, 3.14 to 4.52;
    `LE.BoolEnabled` #2E7D32 to #35913A, 3.52 to 4.52; and `LE.BoolDisabled` and `LE.DangerText` #C62828 to #DB4F4F,
    3.21 to 4.51. In Light, on white, `LE.BoolUnset` #9E9E9E to #767676, 2.68 to 4.54;
  - `LE.DangerBorder` keeps #C62828, which reads 3.21:1 as a border on Semi's dark window, and the accent pair keeps its
    two values, gaining Default;
  - the four severities are #A8071A, #874400, #0050B3 and #666666 in Light and #F99090, #F0A03A, #6BB1F2 and #AAAAAA in
    Dark; the heading #1E5573 on #B8DCE2 and #74C2DE on #1B3A45; the muted text and the divider Fluent's #99000000 and
    #33000000, and their white counterparts in Dark; the scope badge #767676 under a white label, 4.54:1; and the JSON
    keys the values `JsonHighlightBlock` held, Light+ and Dark+.
- **The classes.** `EditorClasses` names 22 classes in public constants: one for each part the package colours,
  `Visited` beside `Link` for a visited link, and one for each severity and each status of a tri-state value.
  `EditorClasses.Severity`, an attached property of any styled element, gives the class of the severity it is set to,
  takes the other three away and leaves every other class; null, or a number that is none of the four, gives none.
- **What carries them.** The eight lookups of `PropertyEditorWrapper.axaml` moved into the palette's styles: the row's
  border carries `RowDivider`; the fill behind the property name and the name, `PropertyHeading` and
  `PropertyHeadingLabel`; the word that marks a value overridden, the description and the inherited value,
  `SecondaryText`; and the badge that marks a setting new and its label, `NewBadge` and `NewBadgeLabel`.
  `LinkifiedTextBlock`'s links carry `Link`, and `Visited` once visited, and its variables' names `EnvVar`, where they
  read `BrushHelper.Resolve`. `JsonHighlightBlock`'s runs carry their tokens' classes, its punctuation none, where it
  held eight brushes of its own and built its runs again at each change of theme, with Dark+'s four for Dark alone;
  it applies its runs' styles again at each of its measures (above), and a change of theme rebuilds nothing.

  The severity's glyph, the scope badges, the banner and the word beside a tri-state value keep their converters until
  step 5, so the classes `ScopeBadge` and `ScopeBadgeLabel`, the four severities' and the three statuses' have styles
  that nothing in the package carries yet. `BoolToStatusBrushConverter` reads its three keys for the theme in effect,
  through `BrushHelper.ResolveThemed`: through `Resolve`, which passes no theme, it would find the Default dictionary's
  Light value in every theme, and in Dark the unset word's grey would read 3.97:1 on Semi's window, where its Dark value
  reads 6.74:1. Nothing calls `BrushHelper.Resolve` now; it goes with `BrushHelper` in step 5.
- **The converter.** `EnvVarNameToBrushConverter` is an `AvaloniaObject` whose `Brush` is a styled property, as
  decision 5 gives it. It hands out one `SolidColorBrush` of its own, made with no colour, which takes its `Brush`'s
  colour and opacity at each change of `Brush`; a `Brush` that is no solid colour it hands out as given; and given none
  it answers `AvaloniaProperty.UnsetValue`.
- **The pin.** `Avalonia.Themes.Fluent` is pinned at 12.1.3 beside `Avalonia.Headless`, for `ScopedEditors.Tests`
  alone, which references it; no shipped project does. The root `AGENTS.md`'s checklist for a change of version and
  ScopedEditors' invariant on Avalonia's pins name it.
- **Choices within the plan**, where it names no form:
  - each constant of `EditorColors` is named for its key without `LE.`, the severity and heading keys having none to
    drop;
  - each part's class is named for the part, a label's apart from its fill's; a visited link carries `Link` and
    `Visited`, and the palette's style for the pair follows the one for `Link`;
  - `Severity` is a nullable attached property registered on `StyledElement`, set and read through `SetSeverity` and
    `GetSeverity`, which refuse a null element;
  - `JsonHighlightBlock` applies its runs' styles again in `MeasureOverride`, before it measures, each run through
    `ApplyStyling()`.
- **What breaks**, so the commit is marked `!`; step 9's upgrading note names each (decision 16):
  - `EnvVarNameToBrushConverter`, given no brush, gives no colour, where every instance gave #1565C0. ClaudeForge's
    environment view declares an instance of its own, and is told after the release (decision 17);
  - the package's colours come from the palette's styles alone, so without `Editors.axaml` a JSON text shows no
    highlighting and a link and a variable's name no colour of their own, where `JsonHighlightBlock` held its colours
    and `LinkifiedTextBlock` fell back to its own;
  - seven values change in one theme (above); the row's heading takes the palette's colours, where its two keys found
    nothing unless the host declared them; and under Semi the row's divider and its muted texts take them, where
    Fluent's two keys found nothing;
  - a link and a variable's name take a colour for each theme, where they had one for all; and a JSON text takes Dark+
    under a theme that inherits Dark, where it took Light+ under every theme but Dark itself;
  - in Dark, where the host declares no `AppSeverity*Brush` key, the severity glyph beside a setting, and the banner's
    border, glyph and tint, take the four severities' Dark values, where they took the Light colours their converters
    fell back to in every theme; a host that declares the keys sees its own, as before.
- **Comments and docs.** `src/AGENTS.md`'s table of what each project ships names the palette, `EditorColors` and
  `EditorClasses`, and its rules gain three rows, for the palette, the classes, `x:SetterTargetType` among them, and the
  converter; its row on `LE.*` keys says the constants are passed over. The root `AGENTS.md`'s table of packages names
  them, and `tests/AGENTS.md` the reference to Fluent, `Palette`, the rule that a palette test reads the palette's own
  dictionary and the rule that a test that hit-tests renders a frame first.
  `docs/scopededitors.md` still tells a host to include `EditorColors.axaml` and says colours fall back without it;
  step 9 rewrites it with the values and the upgrading note.
- **The tests**, 43 more:
  - `Themes/EditorColorsTests`, 13: the palette declares each colour key, the constants of `EditorColors`, for Light,
    Dark and Default, each a solid colour, and nothing else but the converter outside them; each key takes the plan's
    value in Light and Dark and the Light one in Default; each key, as a shown window finds it, reads against that
    window's background at its threshold, a translucent colour as it is drawn and a label on its fill, under Semi and
    Fluent in Light and Dark; every class of `EditorClasses` has a row of `Palette.ByClass`, and the palette a style
    for each row and no other; and, under each theme, a control carrying each row's classes takes the row's key through
    Light, Dark, a variant that inherits neither and Light again, while shown, as it does a host's key declared once
    and a host's keys for each theme;
  - `Themes/EditorClassesTests`, 4: each severity gives its class alone of the four, in each order, leaving a class of
    the host's, and null or a number that is none of them gives none; neither accessor takes a null element; and a
    text block and a content control given each severity while shown take its key through each change of theme, under
    each theme;
  - `Converters/EnvVarNameToBrushConverterTests`, 10: through the palette's instance, under each theme, a name takes
    `LE.EnvVarBrush` through each change, or a host's key declared once or for each theme, the brush it holds the same
    instance and one conversion in all; a host's instance takes the colour and opacity of each brush it is given in the
    brush it handed out; hands out a brush that is no solid colour as given; given none, leaves a name the colour a name
    bound to nothing has; and converts nothing back;
  - `Controls/PropertyEditorWrapperColourTests`, 6: under each theme, a rendered row's ten parts that show no state
    take their keys through each change of theme while shown, a description's link and variable among them; a host's
    style for each part's class wins over the palette's in every theme; and the word beside a tri-state value takes
    its key for each value and each theme;
  - `Controls/JsonHighlightBlockTests`, 6: under each theme, each token's run takes its key through each change of
    theme while shown; a host's style for each token's class wins; and a style added while shown leaves every run
    coloured, and a description's link and variable, through a change to Dark;
  - `Controls/LinkifiedTextBlockTests`, 2: under each theme, a link whose address was opened before the text was
    built, and one pressed while shown, carry `Visited` and take `LE.VisitedBrush` through each change of theme, and
    one never opened keeps `LE.LinkBrush`;
  - `Controls/TipCellTests`, 2: with no theme file included, its fill is `EditorColors.NoFill`, transparent, and the
    pointer finds the cell at its centre once a frame is drawn; and a host's style replaces it.

  The pointer finds only what a frame has drawn: Avalonia hit-tests a visual through the draw list a render recorded
  (`CompositionDrawListVisual.cs` 56-67, under `reference/src/Avalonia/src/Avalonia.Base/Rendering/Composition`), and
  the headless platform renders only at the ticks of a `DispatcherTimer`, a frame's length apart
  (`HeadlessRenderTimer.cs`). Hit-testing at once, `TipCellTests` passed in the checkout and failed, 16 ms long, in a
  copy of the tree at another path, so it renders a frame first, as the platform's own pointer methods do
  (`HeadlessWindowExtensions.cs` 171-197), and `tests/AGENTS.md` gains the rule.

  A host's style for a class is held on the package's own parts, where a part coloured on itself would lose to it, not
  on the controls `EditorColorsTests` builds, which nothing colours but the palette's styles, so a host's style added
  after them wins whatever they hold. `LinkifiedTextBlock`'s set of visited addresses is internal now, so its test
  takes out what it put in.

  `ThemeResourceIntegrityTests` passes over `EditorColors`' constants, which name every key, and asserts it found the
  file it passes over; `LE.EnvVarNameToBrush` joins `KeysKeptForHosts`, with its reason.
- **Seen red.** Each of 26 planted breaks turned the tests aimed at it red, and left green those named to pass, one at
  a time, in a copy of the branch's tree, against the seven new classes and `ThemeResourceIntegrityTests`; the copy was
  green before the first and after the last, 47 of 47:
  - a value off the plan's, a Dark value back to its old one under its threshold, and a key taken out of Default;
  - a style taken out, set from another key, put ahead of the one it must follow, added for a class `EditorClasses`
    does not name, or reading a host's key by `StaticResource`;
  - a constant no dictionary declares, a key nothing uses, and the integrity guard's constants file moved;
  - `Severity` leaving the other severities' classes, or taking a host's;
  - `TipCell`'s fill left to its theme, or set on the instance;
  - the converter handing out a new brush at each conversion, dropping the opacity, giving the old blue for no brush or
    its own for a brush that is no solid colour, and the palette's instance given its brush once;
  - the word beside a tri-state value read for no theme;
  - JSON's runs not styled again at the block's measure, or coloured on themselves, and the row's inherited value
    coloured on itself, where a host's style for its class cannot reach it;
  - a link pressed, or one opened before it was built, not marked visited.

  The first run's copy failed its baseline on `TipCellTests` (above) and planted nothing. The break that adds a class
  renamed, in its first form, the key its style reads too, failing a second test; planted again with the class alone,
  it failed the one test aimed at it.
- **The judge**, in a clone of its own, reproduced the build, the suite, the conventions check, the trimmed publish,
  6 of the 26 breaks, the contrast of each key on each ground and the hue each split key kept, and confirmed each claim;
  it did not time the spike again, and read the contrasts against the grounds' colours, not shown windows. Four of its
  own 10 plants survived every test of the family:
  - every instance of the converter handing out one brush, shared by all;
  - `RowDivider`'s style setting the row's fill too, from the divider's key;
  - JSON's punctuation and white space carrying `JsonKey`'s class;
  - `Severity` taking away every class whose name begins with `Severity`, a host's among them.

  The package referencing `Avalonia.Themes.Fluent` built and passed as well, since nothing held what the tests alone
  may reference. It found the severities' change in Dark missing from what breaks, where it is now, and two comments
  still calling the `LE.*` keys flat, in `PropertyEditorWrapper.axaml` and `BrushHelper.cs`, now rewritten.

  A test now holds two instances of the converter to two brushes, a change of one's `Brush` leaving the other's
  colour; another holds each style of the palette to one setter, of its row's property, with no style or animation
  inside it; the JSON tests hold each run of punctuation or white space to no class and the text's colour; the
  severity test keeps a host's class named `SeverityDot`; and `LayeringTests.Tiers` forbids the package
  `Avalonia.Themes.Fluent` and `Avalonia.Headless`, which a row of `src/AGENTS.md`'s rules names, its rule on the
  classes now saying a style sets nothing else. Each plant, and the package referencing `Avalonia.Headless`, turned
  them red, in a copy of the branch's tree that was green before and after, 56 of 56, the step's 26
  breaks planted again beside them and each red as before. With its fixes, on Windows, the solution's Release build,
  not incremental, with warnings as errors, has 0 warnings; every test of both families ran, 1389, of which
  1373 passed and 16 skipped, the skips those of before by name; `repo-conventions check` conforms, and the rooted
  trimmed publish gives the 3 warnings of `trimcheck/expected-warnings.txt` and none new.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors, has 0 warnings.
  Every test of both families ran, 1387, of which 1371 passed and 16 skipped, the skips those of before by name.
  `repo-conventions check` conforms, and the rooted trimmed publish gives the 3 warnings of
  `trimcheck/expected-warnings.txt` and none new.

**`plans/00010` step 5: the templates**, built 2026-12-15 as decisions 2, 6 and 14 give them. Nothing is released.
- **Measured first**, as the step's row asks, on 2026-12-11, in a scratch library whose `Editors.axaml`, its root an
  internal `Styles`, puts two stand-in templates in its owner's list, and an app of its own on Avalonia 12.1.3, each
  case in a process of its own:
  - **A host's template is found first, and the package's stay last.** With the host's template for a severity declared
    in a compiled `App.axaml` after the include or before it, beside a second include of the file, or added in code
    after an include made at run time, a severity took the host's and a status, for which the host had none, the
    package's; one the host added for a status once the window showed was taken by each status presented after it. With
    the file included in a window's styles, each took the window's own, added before the include or after it. The
    package's two stayed last when the host put a template first, moved one of the package's first or cleared the list.
    Taken out, the include took them along, and included again put them back; included through the bundle and alone,
    they stayed until the last of the two left.
  - **A template's root reads the help text of the control that shows it.** Bound to that of the templated parent of
    the presenter it sits in, the root's was the content control's, the button's or the list item's, and followed a
    change of it; it was none where that control had none, and in an items control inside a content control that had
    one. Fluent and Semi gave the same.
  - **Found while measuring**, each a limit for step 9's README. Content already shown keeps the template that built it
    when a host adds one of its own, until its value is presented anew, since Avalonia presents nothing again when a
    list of templates changes. And whoever subscribes to the owner's `DataTemplates.CollectionChanged` after the package
    does is told of the package's moves before the change that called for them, whose index is then stale; nothing in
    Avalonia subscribes to one.

  So the step went on, where either of the first two failing would have brought the plan back to the maintainer.
- **The templates** are four `IDataTemplate` classes in `ScopedEditors.AvaloniaUI/Templates`, built in C#, in the trim
  analyser's sight. Each matches every value of its type and no other, builds new content for each and recycles none,
  and names its content's root for what it shows, in words and with no symbol:

  | Template | Shows | Its parts' classes | A screen reader reads |
  |---|---|---|---|
  | `AppSeverityTemplate` | A severity's glyph, at its severity's scale times the font size it inherits | `SeverityGlyph` and its severity's | The severity's word, with the help text of the control that shows it |
  | `DangerAssessmentTemplate` | A banner: the glyph and the explanation, an outline and a tint behind them | The glyph's as above; the outline's and the tint's `DangerBanner` and the severity's | The explanation, with the danger's text as its help text |
  | `BooleanStatusTemplate` | A tri-state value's word | `BooleanStatus` and its value's | The word |
  | `EditorScopeTemplate` | A scope's badge and its label | The badge's `ScopeBadge` and `Scope-` with the scope's id; the label's `ScopeBadgeLabel` | The label |

  A glyph is in neither automation view. A severity's content has no word to read, so its root is in the content view as
  text, read by its name; the other roots are in neither view. `AppSeverityTemplate.Names` gives a severity's word for a
  control that takes no name from what it shows, such as a menu item.
- **The value.** `ScopedEditors.ViewModels` gains `BooleanStatus`, `Unset`, `Enabled` and `Disabled`, which
  `BooleanPropertyEditorViewModel.Status` gives and raises with `Value`. `WrapperStrings.NameSeverityFor` and
  `NameDangerFor`, which the templates call, are public, as the four that `BytesToHumanReadableConverter` calls are,
  since the two packages can resolve at different versions.
- **Where they are put.** Avalonia tells `EditorsStyles`, the root of `Themes/Editors.axaml`, of each application or
  control whose styles it joins or leaves, however deep in them it sits. The first include to join an owner puts the
  four at the end of its `DataTemplates`, where the internal `TemplatePlacement` keeps them through every change of the
  list, answering none it makes itself; the last to leave takes them away. A weak table holds each owner's placement,
  so the package keeps no owner alive.
- **The row.** `PropertyEditorWrapper.axaml` shows its severity, its danger's banner, the word beside a tri-state value
  and its two scopes each through a `ContentControl`, each part in the size, the weight and the corners it had. The
  severity's control carries `DangerAccessibleText` as its help text, which the template's root reads, and as its
  tooltip, where the glyph's text block carried both and was read as its symbol. It looks as it did: 37 states of a row
  in a window 900 wide, drawn from `main` and from the branch, under Semi and Fluent in Light and Dark, gave 148 pairs
  of pictures, each of one size (measured 2026-12-15). 68 are the same pixel for pixel, and the others differ in three
  places alone: a banner's tint, by 2 of 255 at most, and its outline, by 12 in at most 38 pixels, most at its corners;
  a banner with no explanation, narrower by the 6 that stood before its empty text; and the badge of a scope no host
  colours, below. In a window narrower than its text, a banner's explanation now wraps (below).
- **The palette** gains four styles, one for `.DangerBanner` with each severity's class, which set a border's line. The
  outline shows that line and the tint is filled with the line's own brush, at `DangerAssessmentTemplate.TintAlpha`,
  0.10, so a key a host declares, or its style for the line, recolours both. Over the tint on each theme's window, the
  outline and the glyph read at 4.99:1 or better and the explanation at 13.71:1 or better; the first to fall short as
  the tint rises is Neutral's outline in Light, above 0.44 (computed 2026-12-15). `EditorClasses` names 25 classes, with
  `DangerBanner`, and `SeverityGlyph` and `BooleanStatus`, which colour nothing and by which a host reaches each such
  part.
- **What goes.** `ScopeToBrushConverter`, `AppSeverityToBrushConverter`, `AppSeverityToTintBrushConverter`,
  `BoolToStatusBrushConverter` and `BrushHelper`, whose lookups read the application. No Templates sync had come, so
  there was no suppression to remove, and the next has none to add to this package: with the pin alone raised to
  CodeQuality `2026.4.1203` in scratch copies, the package as it was failed its build with seven findings, four
  `BNCQ3003` and three `BNCQ3006`, and as it is gives none, nor under `2026.4.1212`, the newest (measured 2026-12-15;
  the sync's record, above, has what the tests gave). The converters that read nothing of the application stay for hosts, though
  the package's own markup uses none of them now: `AppSeverityToGlyphConverter`, `AppSeverityToFontSizeConverter`,
  `BoolToStatusTextConverter` and `ScopeToDisplayNameConverter`.
- **The guards that gave way** (decision 14), each replacement seen red with the defect its predecessor caught before
  the predecessor went:

  | What went | What it caught | What catches it now |
  |---|---|---|
  | `ThemedBrushTrackingTests` | A colour that keeps the theme it was looked up in | `StateTemplateColourTests`, `EditorColorsTests` and `PropertyEditorWrapperColourTests`, each through changes of theme while shown, and `EnvVarNameToBrushConverterTests` |
  | `SeverityGlyphFontSizeMarkupTests` | A severity's glyph at one size for every severity, in any markup file | `StateTemplateTests` for the glyph and the banner's, `PropertyEditorWrapperDangerTests` off a rendered row, and `DangerSurfaceMarkupTests`, which lets no markup file draw a glyph itself |
  | `ThemeResourceIntegrityTests`' floor of keys read from C# | A scan of C# that reads nothing, or too little | Its floor of `EditorColors`' constants, which the same pattern reads from the same files, and one of the converters' files, in another folder |
  | `DangerSurfaceMarkupTests`' test of the glyph's annotation | The danger's text bound as a name, which nothing reads, in any markup file | `PropertyEditorWrapperDangerTests`, which reads a rendered row's severity in both views, and a test in its old place that every markup file binds the text as a help text alone |

  `DangerSurfaceMarkupTests`' test of the banner now holds that one `ContentControl` presents the danger and shows by
  `IsDangerNow`, where it looked for the word anywhere in the file, and passed a banner shown for every danger. Four of
  the breaks its test of the annotation passed over turn the new reading red: no help text, no tooltip, the template's
  root left out of the content view, and the glyph left in both.
- **Choices within the plan**, where it names no form; one departure from it, how a banner with no explanation is read,
  is under Drift from `plans/00010`:
  - a value its enum does not declare is matched too: a severity is drawn as Neutral is and named by its number, and a
    status is shown as unset, where AppServices' `ThemeModeTemplate` matches its declared modes alone.
    `EditorClasses.ClassOf` gives such a severity Neutral's class, where it threw;
  - the outline and the tint are layers behind the banner's content, since an opacity on what holds the explanation
    would fade it with the tint;
  - a banner's explanation wraps within the banner, at 720 at the most. `main` laid it out 720 wide in any window, so in
    a narrower one each line ran on past the outline and off the window;
  - the prefix of a scope's class, `Scope-`, has no constant: a host writes the whole class in a selector;
  - the two classes that colour nothing are listed beside the palette's rows, so every constant of `EditorClasses`
    either has a style or is named there as one that has none.
- **What breaks**, so the commit is marked `!`; step 9's upgrading note names each (decision 16):
  - the four converters are gone, `AppSeverityToBrushConverter.KeyFor` among them, and `TintAlpha` is
    `DangerAssessmentTemplate`'s. ClaudeForge uses them, and is told after the release (decision 17);
  - the key `scope-brush-{id}` is read no more. A host colours a scope's badge by a style for its class,
    `Border.Scope-user`, added after the include; a badge with none is #767676, where it was #9E9E9E, on which its white
    label read at 2.68:1;
  - the templates come with `Themes/Editors.axaml`, so an application that includes `EditorColors.axaml` without it, as
    the README still says, shows each state as its value's own text;
  - wherever the file is included, a control given one of the four values to present shows the package's template for
    it, where it showed the value's own text; and a template a host declares for one draws it in a row as well, where
    the row drew it itself;
  - a severity in a row is read by its word, where it was read by its symbol.
- **Comments and docs.** The root `AGENTS.md`'s table of packages names the templates and the status. `src/AGENTS.md`'s
  rows for the palette's keys, the danger surface, a glyph's size and names say what holds each now, and four rows are
  new: a state shown as a value, the size and the weight of its text, where the templates are put, and the banner.
  `tests/AGENTS.md` names what the new tests share, and its rule for a hit test is corrected (below).
  `docs/scopededitors.md` still tells a host on another theme to include `EditorColors.axaml` and says nothing of
  templates; step 9 rewrites it, with the limits above and the upgrading note. The ScopedEditors column of "Common
  controls" is step 8's.
- **The order a hit test needs.** On 2026-12-14, in two texts the maintainer approved, the XamlQuality session was sent
  step 4's five findings on Avalonia, which it took in JanusMael/Bennewitz.Ninja.Inspections#198, and the answer to its
  question on the fourth, taken in JanusMael/Bennewitz.Ninja.Inspections#199; both merged that day. The message had
  given the order the wrong way round, as `tests/AGENTS.md` did: a test runs its jobs and then forces the render tick.
  On the headless platform at one frame a second, where its own timer cannot come due within a run, `RunJobs()` and then
  the tick found what a window shows 5 times of 5, and the tick and then `RunJobs()` none of 5 (measured 2026-12-14).
  `TipCellTests` runs its jobs on both sides of the tick, so it was right, and is unchanged.
- **The tests**, 62 more, seven of them added after the judge, less the 4 that went:
  - `Templates/StateTemplateTests`, 22: under Semi and Fluent, with nothing declared, each value shows the same as a
    content control's content, a button's and a list box's item, read whole with its classes and its root's name; a
    control taken through every value shows each in new content; each template builds anew and recycles none, and
    matches every value of its type and nothing else; a button and a list item are named by what they show, in the
    package's words and in a host's, with no symbol; each value is read once in each view, by its word or its text, and
    no glyph is; `Names` gives each severity's word, and a menu item bound through it is named by it; the glyph's size
    and font, the banner's, its explanation's size and wrap, and a scope label's and a status word's size and weight,
    each of them under a host's style for every text block too; where a banner's parts and a badge's label sit, and
    the corners of both; and, under a resolver that marks every key, every word shown or read is the host's;
  - `Templates/StateTemplateColourTests`, 14: each part takes its key and follows each change of theme while shown, in
    a disabled control too, whose plain text Semi fades; a host's style for a part's class colours every such part and
    no other, and one for a scope's id that scope's badge alone; the banner's layers, its explanation's colour, and the
    contrast of its outline, its glyph and its explanation over its tint;
  - `Templates/AppSeverityTemplateHelpTextTests`, 6: a severity in a content control, a `TipCell`, a button and a list
    box's item is read by its word and that control's help text, through each change of it; by its word alone where the
    control has a tooltip and no help text, and in an items control inside a control that has one; and in a popup, whose
    content is the same each time it opens, it reads the help text of the moment, and follows nothing while not shown;
  - `Templates/TemplatePlacementTests`, 11: the four in the application once, through the bundle, alone and both; taken
    out and put back with the include; in a window's styles, that window's alone, and the window let go once it has
    closed; a host's template declared before the include or after it, added once values are shown, or on a window; and
    the list through ten changes by a host;
  - `Controls/PropertyEditorWrapperDangerTests`, 5, and `PropertyEditorWrapperScopeTests`, 1: what a rendered row's
    danger is read as in each view through six assessments, its tooltip, its two glyphs' sizes, whatever font size the
    row inherits, and where the row puts its severity and its banner; and each of its two badges naming its own scope,
    which a row loaded from a value cannot tell apart, the upper one taking no room while no scope is in effect;
  - `DangerSurfaceMarkupTests`, 2: no markup file draws a severity's glyph itself, and each binds the danger's text as a
    help text and never as a name;
  - `BooleanPropertyEditorViewModelTests`, 1 more: `Status` for each value, raised once with each change.

  `PropertyEditorWrapperColourTests` reads the row's states through the templates, and the status word's size and
  weight; `WrapperStringsTests` holds six public methods, where it held four. The palette's tests compare what a brush
  draws, its opacity taken into its colour, since Semi fades a disabled control's text by that alone.
- **Seen red** before the judge. Each of 67 planted breaks turned the tests aimed at it red, and left green those named
  to pass, one at a time, in copies of the branch's tree, each green before its first and after its last:
  - where a guard gave way, 21: a glyph's colour looked up once as it is built, a banner's line read by
    `StaticResource`, and the converter handing out a brush of the moment; a severity's glyph at a literal size or
    unscaled, the banner's at one size, and the row's base left out; the pattern or the folder the C# scan reads, or the
    place of the constants, wrong, and a mistyped key or one kept for hosts asked for in C#; the danger's text bound as
    a name, as no help text, as no tooltip, or as neither, and a severity's root out of the content view or its glyph
    in both; and a severity shown always, no banner, or one shown for every danger;
  - a severity's template, 10: its help text not taken, followed while not shown, read once, or taken from the nearest
    content control; the glyph in the font it inherits; the root with no name, or named with the glyph; declared values
    matched alone; `Names` past the resolver; and one content handed out again;
  - the banner, 9: its tint at half the colour, or filled with another brush; a severity's class on what holds the
    explanation, and no help text on it; an unexplained danger read by nothing; the whole banner faded, or with no
    outline; and the explanation with no wrap, or no limit to its width;
  - the status and the scope, 9: a boolean matched too, a word past the resolver, content recycled, and a size of its
    own or none from the row; and a badge with no class of its id, showing its id, or its label at the size or the
    weight it inherits;
  - where the templates are put, 10: the placement answering its own changes, or none; the four put first, taken away by
    the first include to leave, or by none; the placement answering on once the last has left, one made for each
    include, or all in a table that holds their owners; and the styles told of no owner, or leaving none;
  - the palette, 3, the view models, 3, and the row, 2: a banner's line from another severity's key, or with no style,
    and a key's brush faded; `Status` not raised, and either public method internal; and the word beside the value shown
    from the value itself, and the lower badge naming the scope in effect.

  A first run planted 60 of them while the four predecessors still stood. Every break was caught, but one test aimed at
  a severity's root with no name passed over it: a button whose content has no name is named by its value's own text,
  and `Critical` reads there as its word does. That test now runs in a host's words too. Six, for the looks the markup
  had set, were added for the second run, and the table that holds its owners, with the test that catches it, after it.
- **The judge**, in a clone of its own, reproduced the build, the suite's totals with `main`'s 16 skips by name, the
  conventions check, the trimmed publish, the contrasts over the tint, 43 of the 67 breaks and each statement of what
  was then item 2 of Next, compared the three packages' public types with `main`'s, where the four converters alone are gone, and read
  CI green. It did not run the other 24 breaks or the first measurements again, nor build ClaudeForge against the
  branch, and had no real screen reader or screen. It refuted two claims, that each replacement catches what its
  predecessor caught and that a row looks as it did, and 13 of its own 46 breaks passed every test. What it found, each
  fixed:
  - **two guards that went had read every markup file**, and their replacements read one rendered row: a glyph drawn by
    hand elsewhere in that row, at a size of its own and with the danger's text as its name, passed. Two tests of
    `DangerSurfaceMarkupTests` read them all again;
  - **a host's style for every text block reached the word beside a tri-state value**, whose size and weight
    `BooleanStatusTemplate` left it to inherit, where `main` had set both on the text. They are bound to its root's now,
    as the size of a severity's glyph is;
  - **a scan of C# narrowed to the folder of the constants passed** `ThemeResourceIntegrityTests`, a key mistyped in a
    converter with it. The scan now fails unless it has read the converters too;
  - **no test of the templates showed a danger its value is clear of**, so a template that matched the others alone
    passed. Two rows of their table are such dangers now;
  - **a banner's explanation was clipped at the outline in a window narrower than it**, where `main` ran it off the
    window. The judge asked for a line here; it wraps instead (above);
  - **no test held eight of the looks**: the banner's padding, corners and spacing and its glyph's place, the badge's
    corners and padding, and in the row the banner's margin and width, the severity's place, and an absent scope's
    badge taking room. Three tests do.

  Each of the 13 now turns the tests aimed at it red, as do 19 more aimed at the fixes and the first 67 planted again:
  99 of 99, in copies of the tree green before and after. Three of the 19 had passed every test at first: a size set at
  the priority of a control template's own values holds against a plain style, all that the new test gave its host, and
  gives way to one with a condition in its selector, as a style for the texts of a compact window has. The test's has
  one now, which outranks every value but a local one. The 148 pictures of a row are byte for byte what they were.
  The judge's own 176, of a row in 11 states under both themes, in Light and Dark and under four kinds of host, differ
  from the branch's of before in the 420-wide window, where the explanation wraps, and under a host's style for a text
  block's size or weight, where the word is `main`'s again.
- **Verified on Windows**, after the judge's fixes. The solution's Release build, not incremental, with warnings as
  errors: 0 warnings. 1447 tests, 1431 passed and 16 skipped, the skips those of before by name. `repo-conventions
  check` conforms, and the rooted trimmed publish gives the 3 warnings of `trimcheck/expected-warnings.txt` and none
  new.

**`plans/00010` step 6, the controls, lands in five parts**, each a change of its own with its tests seen red and a
judge, since the step's one row holds some forty tests and a dozen measurements, too much for one review. The plan
neither asks for that nor forbids it. A measurement that does not hold still brings the plan back to the maintainer.

| Part | What it builds |
|---|---|
| 6a | A description's links, `IEnvVarLinks`, `OpenLink`, and the style keys and classes of `LinkifiedTextBlock` and `TipCell`: built, below |
| 6b | `JsonHighlightBlock` on `ScrollViewer`, and the item `CopyValue` puts in a grid's menu: built, below |
| 6c | The row's own parts: a class for each, their names, tooltips and ids, and a repeated item's remove button: built, below |
| 6d | The parts a theme writes in the package's rows and controls, through styles that select by the package's classes: built, below |
| 6e | The wrapper's helper, which covers an editor a host's template shows in a row; `PropertyEditorWrapper.IsRow`; and `AccessibilityNames.axaml`'s six names through the helper: built, below, and two defects of it put right, after it |

**`plans/00010` step 6a: the links**, built 2026-12-15 as decisions 4, 7, 9 and 12 give them. Nothing is released.
- **Measured first**, in pictures compared pixel by pixel, under Semi and Fluent, in Light and Dark, on Avalonia 12.1.3:
  - **The styles give a `HyperlinkButton` the look a link had**, which the step's row asks for. Four lines of text, one
    of them wrapping, one large, bold and italic and one small and light, were drawn in ten states, pointed at, pressed,
    visited, disabled and focused among them: with their links as the package drew them after step 4, and with their
    links as buttons under styles that take back what a theme gives one. 72 of 80 pictures are the same under each
    theme, and the 8 others, of a link with the keyboard's focus, differ by the theme's focus ring alone, which a text
    block cannot show. Without the styles all 80 differ.
  - **The package itself against `main`'s**, the same lines and a property's row in four states: 136 of 176 pictures are
    the same, and 136 of 176 with a host's styles for the two classes added after the include. Of the other 40, 16 are
    the focus ring; 8 are a disabled line under Semi, whose plain words take Semi's colour for disabled text, now that
    the text takes the theme for a text block (decision 7); and 16 are the row, 148 pixels high where it was 145, since a
    link is now in its line's size, 14. It kept 12, the size the line had when its text was built, before the row's
    style reached it.
  - **Found while measuring: a link lost the keyboard's focus each time its text was arranged.** Avalonia's `TextBlock`
    takes the controls in its line out of the visual tree at each arrange and puts them back, and an element that leaves
    the tree loses the focus. Tab to a link that a scroll viewer had to bring into view lost it at once, and the next Tab
    began again at the window's first control; a focused link lost it when what sits above its text grew, when the window
    narrowed and when the theme changed. `LinkifiedTextBlock` gives it back (Drift from `plans/00010`). A link whose text
    is arranged while another window is active needs no help: its own window still remembers it, and gives it the focus
    once it is active again.
- **The links.** `LinkifiedTextBlock` shows each address, and each environment variable's name where a host gives it a
  contract, as a `HyperlinkButton` in its line, of the classes `Link` and `EnvVar`. Tab reaches it, and a click, Enter,
  Space and UI Automation's invoke press it; it acts as the press begins. It is named for what a press does,
  `Open <address>` or `Go to <name>`; its tooltip says the same, and a variable's holds what the host says of it. Its
  words are a text block, never a string, which both themes draw without its first underscore. They are in neither
  automation view, since the button's name holds them, and what draws them, their colour, underline and font, is bound
  to the button's, each a value of their own.
- **A press on an address** goes through `LinkifiedTextBlock.OpenLink`, internal, by default the launcher of the window
  the link is in. The address is marked visited once it has opened, and a line built later marks it too, from one set for
  the process; `ResetForTests` puts the opener back and empties the set. What an opener throws is one Warning,
  `[Editor.LinkFailed] reason={Reason}`, its reason the exception's type (Drift from `plans/00010`).
- **The contract.** `IEnvVarLinks`, in `ScopedEditors.Abstractions`, says what a variable is for, `Describe(name)`, and
  goes to it, `Navigate(name)`. `LinkifiedTextBlock.EnvVarLinks`, an inherited attached property, takes it: set once on a
  window or a view, before a row is shown or after, it reaches every description below. With none, a name is plain text.
- **The ids.** A text's own is `LinkifiedText` unless its host sets one, and a row gives its description
  `<path>#description`. A link takes its text's id and its role, `#link:<address>` or `#env:<name>`, numbered from the
  second where the text repeats one, `#link2:`, and follows a change of the text's id.
- **The style keys.** `LinkifiedTextBlock` takes `TextBlock`'s and `TipCell` `ContentControl`'s, each with a class named
  for it. A host's theme and its styles for the standard control then reach it, and `TextBlock.LinkifiedText` or
  `ContentControl.TipCell` selects it alone. `EditorClasses` names 27 classes with these two, which colour nothing.
- **The look.** `Themes/EditorControls.axaml`, which `Editors.axaml` includes after the palette, puts a link in its
  line's font, with no padding, border or fill and no press that shrinks it, an address underlined and a name not. Its
  styles select inside `TextBlock.LinkifiedText`, so a host's own link buttons keep their theme.
- **What goes.** `LinkifiedTextBlock.EnvVarDescriptionProvider` and `NavigateToEnvVarMessage`, a static function and a
  message through the process-wide messenger, which served one host for the whole process.
- **Choices within the plan**, where it names no form:
  - a link acts as the press begins, as it did before, and not as the press ends, a button's default. The text takes its
    links out of the visual tree at each arrange, which ends a press, so a link that waited for the button to be let go
    did nothing when the press itself moved what is around the text: when a box above it changed its size as it lost the
    focus, or when a scroll viewer brought a link half out of view into it (found by the judge). Avalonia gives no way
    to put a press back. The price: as before, a press is not taken back by moving off the link, and a finger that
    scrolls from a link opens it as it touches; and Space held down acts again at each repeat, as Enter held down does
    on any button (the finger measured 2026-12-15 on the link as it is now, and read in the source of the one before);
  - a link takes its line's whole font, where decision 7 names the family, the size and the weight: neither theme gives a
    link button a style or a stretch, but a host's style for the links of its own pages may;
  - what looks like an address and is no absolute one is plain text, where it was a link that did nothing;
  - every link of the line to an address is marked once it has opened, in the line as it is by then, and not only the
    one pressed;
  - an address is known by its whole text, its fragment with it, where two `Uri`s that lead to two parts of one page
    are equal, so that one part opened marked the others;
  - a link's `NavigateUri` stays unset, since given one the button opens it itself, past `OpenLink`;
  - a link marks its click handled, since a button's click goes on up the tree, where a button the text is in would
    take it for its own: a press stays the link's alone, as it was;
  - a contract that comes or goes leaves alone a text its host filled itself, through `Text` or `Inlines`;
  - `WrapperStrings.TipOpenLinkFor`, `NameGoToEnvVarFor` and `TipEnvVarFor` are public, as the six methods the Avalonia
    package called before are, since the two packages can resolve at different versions.
- **What breaks**, so the commit is marked `!`; step 9's upgrading note names each (decision 16):
  - `EnvVarDescriptionProvider` and `NavigateToEnvVarMessage` are gone, and an environment variable's name is plain text
    until a host sets `LinkifiedTextBlock.EnvVarLinks`. ClaudeForge sets the one and registers for the other, and is told
    after the release (decision 17);
  - a style that names `LinkifiedTextBlock` or `TipCell` selects nothing, and a theme's and a host's styles for a
    `TextBlock` or a `ContentControl` reach them;
  - a host's style for a `HyperlinkButton` reaches a description's links. One with a condition, as one for
    `:pointerover`, wins over the package's; a plain one leaves a link's font, colour, underline, padding, border,
    margin, smallest size, fill and press as the package sets them, and reaches it with anything else it sets, as an
    opacity or a cursor. Neither ClaudeForge nor OpenForge2k has one;
  - Tab stops at each link on its way through a view, where it passed them all by;
  - a press on a link takes the keyboard's focus, as one on any button does, where it left the focus alone: after a
    click from a box being edited, Enter opens the address again and does not press the window's default button;
  - a link is marked visited only once its address has opened, where a press alone marked it;
  - an address that is no absolute one is plain text, where it was a link that did nothing: four in Claude Code's
    schema, each an example (changed on 2026-12-24, below);
  - a row whose description holds a link is 3 pixels higher.
- **Comments and docs.** The root `AGENTS.md`'s table of packages names the contract. `src/AGENTS.md` has four new rows,
  for the two style keys, for the look, for what a link is and for the focus it is given back; its row for ids says what
  a text and its links take. `tests/AGENTS.md` names what the new tests share, and its rules say what a test that changes
  static state puts back. `docs/scopededitors.md` says nothing of links, the contract or these ids; step 9 writes it, with
  the upgrading note.
- **The tests**, 69 more:
  - `Controls/LinkifiedTextBlockTests`, 38 more: to Avalonia's styling the text is a text block, under Semi and Fluent;
    Tab reaches each link, and each way of pressing one opens its address, from the window it is in, and marks that link
    alone, or goes to its variable, and is heard by no button the text is in, however long its opener takes; a press
    acts once though its text is arranged before the button is let go, and in a row whose value is locked as in any
    other; with no test's opener in its place, a link hands its address to its window's launcher, and is marked only
    when that takes it; one that did not open is not marked, whether its opener said no, threw, was cancelled, failed
    once the press was over or is the window's own, and only what was thrown is written; an address that opens once its
    line was built again is marked wherever it stands, and neither another part of its page nor one that differs in case
    alone is; a contract reaches a row's description set before the row is shown, after it or in another's place, leaves
    plain text when it goes, and changes nothing of a text its host filled itself; an address that is no absolute one is
    plain text; each link is read once, by what a press does; its name and tooltip are the host's words; a name and a
    tooltip the host sets on the text stand; and the ids;
  - `Controls/LinkifiedTextBlockLookTests`, 18, under both themes: a link is in its line's font through each change of
    it, no taller than a line and near level with the words beside it; a host's style for every text block reaches a
    link through its line alone, and one for every link button leaves it as the text of its line; a host's own link
    button of either class takes the palette's colour and keeps the rest of its theme's look; in each state, in Light
    and Dark, each link is drawn in its key, unfilled, unbordered and unscaled; a link opened before its text was built,
    or while shown, takes the visited colour through each change of theme; and an underscore is drawn, and no letter
    presses the link;
  - `Controls/LinkifiedTextBlockFocusTests`, 10, under both themes: a link keeps the focus, shown as it was and ringed
    once, each time its text is arranged; one that a host's style makes larger while it has the focus is laid out at
    that size, with no layout cycle; a text whose link was refused the focus still brings its links into view; Tab
    brings each link of a scrolled text into view and goes on from there; and the wheel scrolls away from a focused link
    and is not pulled back;
  - `Controls/PropertyEditorWrapperAutomationIdTests`, 2 more: the ids of a row's description and its links, in a window
    with a contract and in one without;
  - `Controls/TipCellTests`, 1 more: the cell's tooltip is its `Tip`, and a name and a tooltip the host sets on it
    stand.

  `TipCellTests`' test of a host's style now holds the cell's style key and class too; `WrapperStringsTests` holds nine
  public methods, where it held six; and the tests of the row's and the description's colours read a link's words.
- **Seen red.** Each of 103 planted breaks turned the tests aimed at it red, one at a time, in copies of the branch's
  tree, each green before its first and after its last: the 77 of before the judge, 17 of the judge's 18, and nine more
  aimed at what was mended after it:
  - the press, 26: given as the button's own address, its words a string, or leading to no variable; acting only as it
    ends; an address's click or a variable's let on up the tree, or stopped only once the opener had answered; opened in
    lower case, by an opener that opens nothing outside a test, or not at all in a locked row; marked before it opened,
    the pressed link alone, every link of the line, every part of its page, one that differs in case alone, without its
    state, without its class, or not in a line built later; a throw let escape, or a cancelled opener's alone, written
    at Information, under another area, or with the exception's message, and a line for a link the launcher did not
    take; and `ResetForTests` keeping the opener or the addresses;
  - the look, 24: each setter of the link's style taken out, a press that shrinks it or fills it, an address not
    underlined, a variable with its line's decorations, no fill at all, the theme file never included, each of its four
    styles reaching a host's own links, a link set on its line's baseline or at its top, and a text that does not wrap;
  - the words, 7: each value they take from their button left to inherit;
  - the focus, 12: never given back, always as Tab gives it, never as Tab does, only to a link that showed it, only once
    the text was arranged, or with no ring round the link; given to the first link at each arrange, or to one that had
    it once at each arrange after; and the request to bring the link into view let past the text, stopped always, or
    stopped once the focus has been given back or could not be;
  - the style keys and classes, and what a host sets on the cell, 9; the contract and which words are links, 9; the
    names and tooltips, 6; the ids, 6; and the words' keys, 4.

  A first run planted 67 of them and showed three gaps in the tests, each closed before the second: no test held the
  font family or the fill a link's style sets, which neither theme contradicts, so a host's style for every link button
  now does; one looked at a link opened before its text was built only after a press had marked every such link again; and
  one read a row's ids only in a window with a contract, whose arrival builds the links anew.

  Reading the branch against `main` once more showed four things no test held, each given one: that a host's own link
  buttons keep their theme's look; and three faults, mended, each one's test red before: the parts of one page marked
  together, a link's click heard by a button the text is in, and a host's own text blanked by a contract that came in
  reach.
- **The judge** (a fresh agent, 2026-12-15) reproduced the build, the tests, the conventions check, the trimmed publish,
  the pictures and 18 of the 77 breaks, drew 200 pictures more, and found no test weakened and nothing beyond the step.
  It had no real browser, no screen reader, no popup in a window of its own and no system but Windows. 13 of its own 18
  breaks passed every test. What it found, each settled:
  - **a press was lost whenever its text was arranged before the button was let go**: a link acts as the press begins
    now (Choices within the plan, above);
  - **a link that a host's style makes larger while it has the focus sent the window's layout round in a cycle**, which
    Avalonia broke off and logged, the link left at its size without the focus. The focus came back only once the text
    was arranged, after the link had been measured without it; it comes back with the link now, before that;
  - **this record was wrong on two things**, what a host's plain style for link buttons changes and how many addresses
    end in punctuation, and left out three: the focus a press takes, an address that is no absolute one, and the focus
    inside a popup (Drift from `plans/00010`). Each is put right. A margin and a smallest size, which such a style gave
    a link and which made its line taller, are taken back as the padding was;
  - **what its 13 breaks changed, no test held**: the launcher a link has outside a test; a click kept from the button
    round it before its opener answers; a cancelled opener; an address's letters, and one that differs in case alone; a
    contract in another's place; a third link of one value; the ring round a focused link; a link refused the focus; a
    locked row's links; and a name and a tooltip the host sets on the text or the cell. A test holds each now. The
    thirteenth, a link set at the foot of its line, is no defect: its words stand nearer the others so (changed on
    2026-12-24, below).
- **Verified on Windows**, after the judge's findings were settled. The solution's Release build, not incremental, with
  warnings as errors: 0 warnings. 1516 tests, 1500 passed and 16 skipped, the skips those of before by name.
  `repo-conventions check` conforms, and the rooted trimmed publish gives the 3 warnings of
  `trimcheck/expected-warnings.txt` and none new. The judge's 752 pictures of the branch are byte for byte what they
  were before.

**`plans/00010` step 6b: the JSON block and the copy item**, built 2026-12-15 as decisions 7 and 9 give them. Nothing is
released.
- **Measured first**, on Avalonia 12.1.3, under Semi and Fluent, drawing with Skia:
  - **The look holds.** `main`'s block and the new one were drawn in eleven places, a text that fits, one taller, one
    wider and one larger than the view among them, in six states, at rest, scrolled, selected, pointed at, with the
    pointer on a scroll bar and disabled, in Light and Dark: 216 of 264 pictures are the same to the pixel. The other 48
    are the two places where a host sets a border or a padding on the block itself (What breaks).
  - **So does its use.** Tab, Page Down and Page Up, the wheel both ways, a drag over the text and Ctrl+C do the same in
    both.
  - **So does its time.** A text of 1,000 lines shows in 2.5 to 2.6 s in both, and another text given to the block in
    4.3 to 4.7 s in `main`'s and 4.2 to 4.5 s in the new one: each the median of five rounds after two warm-ups, the two
    blocks in turn, twice under each theme.
- **`JsonHighlightBlock` is a `ScrollViewer`**, where it was a `UserControl` holding one: its style key is a scroll
  viewer's, it sets no theme and no template, and it carries the class `JsonHighlight`, its text the class
  `JsonHighlightText`. Its padding of 12 and its bar for a line wider than the view are default values of its own, as
  `TipCell`'s fill is, so a host's plain style for a scroll viewer reaches them. `EditorClasses` names 29 classes with
  these two, which colour nothing.
- **Its name, tooltip and ids.** It is named `JSON`, and it and its text are tipped
  `Formatted JSON, which you can select and copy`, in the host's words where it gives any. Its id is `JsonHighlight`
  unless its host gives it one, and its text's is that id and then `#text`. What a host sets on the block, or gives it
  by a style, wins over each, and an element that labels the block names it. The block's tooltip shows over the text too,
  after the delays a host sets on the block, which hears it open and close there as its own and may keep it shut, but for
  a tooltip that is a control: one control can be in one popup, and the second to open with it would throw, so the text
  takes none and shows the block's. The text has a fill that draws nothing, by which the pointer finds it between its
  letters too.
- **`CopyValue`'s item** takes its words and its tooltip from `WrapperStrings`, the host's where it gives any, and its
  id from its grid's, `<id>#copy-value`, or `CopyValue#copy-value` where the grid has none, and follows a change of it.
  It is named by its header, with no name set beside it: an underscore in a host's words marks their access key, and a
  name would be read with it. A tooltip or an id a host gives the item itself stays.
- **What breaks**, so the commit is marked `!`; step 9's upgrading note names each (decision 16):
  - `JsonHighlightBlock` is a `ScrollViewer` and no `UserControl`: a style that names it selects nothing, a theme's and
    a host's styles for a `ScrollViewer` reach it, and its `Content` is its text;
  - a `Padding` set on it replaces its 12, where it was added outside them; and a border, a corner radius and a content
    alignment set on it do nothing, since no theme gives a scroll viewer any of them: a border goes in a `Border` around
    the block;
  - its `x:Name` is its automation id no more, and a `LinkifiedTextBlock`'s is not since step 6a, whose record left that
    out: each control has a constant for its id, which a host replaces through `AutomationProperties.AutomationId`;
  - a placement or an offset a host sets for its tooltip holds beside the text alone: over the text the tooltip opens at
    the pointer;
  - UI Automation finds it as a scroll viewer, in the control view alone, with the scroll pattern, where it was a custom
    control in both views around an unnamed one;
  - a tooltip shows over the JSON, its scroll bars included, and over the menu item.

  ClaudeForge and OpenForge2k give the block its text and nothing else, and name neither control, so none of these
  changes either app but the last two.
- **Left to later steps**: the names and ids of the scroll bars in the block and of the copy menu's scroll buttons,
  which a theme writes (6d); the copy item's log line (step 7); the walks that read both (step 8); and in the README,
  that two grids which share one menu each need an id of their own, or the item each adds to it has the same one (step 9).
- **The tests**, 47 more, under both themes where a theme has a say:
  - `Controls/JsonHighlightBlockTests`, 24 more: to Avalonia's styling the block is a scroll viewer, which gives itself
    its padding and its horizontal bar and nothing else of one; both are defaults, which a host's style replaces; it
    scrolls a text larger than itself by the wheel, by Page Down and by UI Automation, shows no bar for one that fits, and
    leaves the wheel over that one to the page; its text has a font and a size of its own, its lines as they are written,
    is the block's one stop of the Tab key, and gives way whole to the next; a screen reader reads it once, and finds the
    block around it by its name; a name, a tooltip and an id a host sets, or gives by a style, win and reach the text, and
    what labels the block names it; the tooltip opens once as the pointer moves over the text and never while it selects,
    waits, opens and closes as the host has the block's, and opens each time where it is a control; and its words are the
    host's;
  - `Behaviors/CopyValueTests`, 21, the first `CopyValue` has: a grid with no menu gets one that holds the item alone,
    once however often it is loaded; a host's menu keeps its items as they were and gains the item after a separator; the
    grid's own parts are those of a grid without the item; the item is read by the words it shows, once in its menu, and
    its tooltip opens as it is pointed at; its words and its tooltip are the host's, an access key's mark neither shown
    nor read; its id follows its grid's; a tooltip and an id the host gives the item stay; and a press of it, by the mouse
    or by Enter, copies the text of the cell that was right-clicked, the first where it shows two, nothing after a right
    click beside the cells, and never another grid's;
  - `Controls/LinkifiedTextBlockTests`, 2 more: a description's id is a constant, which its `x:Name` is not and a host's
    style replaces; and a description wraps though a host's style keeps every text block on one line.
- **Seen red.** Before the judge, each of 35 planted breaks turned the tests aimed at it red, one at a time, in copies of
  the branch's tree, each green before its first and after its last: 33 in a first planting, and two in a second, the
  runs not styled again at the block's measure and no separator before the copy item, since the text first planted for
  each was at fault: one changed nothing, and the other did not compile. After the judge, each of 41 more did so in the
  same way, the 19 of its own that no test had caught and 22 of what the second commit changes and tests: 36 in a first
  planting, and five after it, since one was aimed at the wrong test, two did not compile and two were thought of later.
- **The judge** (a fresh agent, 2026-12-15) reproduced the build, the tests, the conventions check, the trimmed publish,
  the pictures, the times and 9 of the 35 breaks, drew 496 pictures more, and tried the block under six kinds of a host's
  tooltip and the item in menus that a host shares between two grids, fills from a source or sets late. It found no test
  weakened and nothing beyond the step. It had no real screen reader, no popup in a window of its own and no system but
  Windows. 19 of its own 24 breaks passed every test. What it found, each settled:
  - **the tooltip closed and opened again at each gap between two words or two lines**, and opened while a drag selected
    text: with no fill the text was found by its letters alone, and between them the block, whose tooltip is another to
    Avalonia. The text has a fill now. Counted with the judge's own program, the tooltip opens once as the pointer moves
    360 px along a line, or 160 px up across the lines, as a host's did on `main`; the first commit opened it 13 and 21
    times. In a drag of 300 px it never opens; the first commit opened it 25 times under Semi and 16 under Fluent;
  - **what a host's style gave the block no longer reached it**, its name, its tooltip and its id being values set on it,
    and what labelled it no longer named it. Its id is a default of its own now, as its padding is, and a description's id
    too; its name and its tooltip are values at a style's priority, its name none while an element labels it. The copy
    item's tooltip and id are at that priority as well: the grid's next id replaced one the host had given the item;
  - **a host's delays and its handler of the tooltip's opening did not hold over the text**. They do now, and its handler
    of the closing, found beside them;
  - **this record and the commit left out some of what breaks**: the corner radius, the content alignment, the `x:Name` and
    the tooltip's placement. 60 of its 496 pictures differ from `main`'s, each by what is named above: the radius, the
    alignment, a padding of zero, and bars asked for on the block, which `main`'s did not heed;
  - **two tests did not read what they name**: one opened the tooltip itself where it says "pointed at", and one read the
    item's name alone, which an item in no automation view has too. Each points at its place now, or reads the whole menu;
  - **a test the plan asks for was missing**, that the grid's own parts stay as the host and the theme set them;
  - **what its 19 breaks changed, no test held.** A test holds each now.
- **Verified on Windows**, after the judge's findings were settled. The solution's Release build, not incremental, with
  warnings as errors: 0 warnings. 1563 tests, 1547 passed and 16 skipped, the skips those of before by name.
  `repo-conventions check` conforms, and the rooted trimmed publish gives the 3 warnings of
  `trimcheck/expected-warnings.txt` and none new. Each of the judge's 496 pictures is the one it drew of the first
  commit, to the pixel.

**`plans/00010` step 6c: the row's own parts**, built 2026-12-15 as decisions 7 and 9 give them. Nothing is released.
- **Measured first**, on Avalonia 12.1.3, under Semi and Fluent:
  - **The look holds.** A row of each of the eight editors, and an object's closed, in seven states, wide and narrow, in
    Light and Dark, and three more with the pointer on a button or a header, drawn with Skia before and after: all 516
    are the same, pixel for pixel, each chevron an expander turns put at rest in both, since a picture may catch it
    part-way. So are the judge's 512: 336 rows of each editor at 100 to 225 percent, in three widths, from left to right
    and from right to left, and 176 of a new setting's row in its theme's font, in Inter and in eight others, at 100 to
    300 percent (measured 2026-12-16).
  - **A screen reader finds what was meant, and nothing else changed.** What each row's peers answer was listed before
    and after: their control types, names, help texts, patterns, ids and views. The lines that differ are those named
    below.
- **Each part of a row has a class** (decision 7). `PropertyEditorWrapper` carries `PropertyEditor`, and each of its
  parts a class no other part carries, beside the class of a colour that several share, so a host's style reaches one
  part, in the package's rows alone, as `.PropertyEditor Button.ResetButton`. A panel, an items control and the row
  nested in an object's editor only lay parts out and carry none. `EditorClasses` names 59 classes with these 30, which
  colour nothing.
- **A glyph is read by its word, never as a symbol** (decision 9). 🔒, 🕵 and ✨ each stand in a border named `Read only`,
  `Undocumented` or `NEW`, which the content view holds as text, with the tooltip there was; the glyphs are in neither
  automation view. ✨ and the word beside it stay the one text they were ("Drift from `plans/00010`").
- **An object's editor** is named by the words its header shows, `3 settings`, where its name was the number alone. They
  are the host's where it gives any, `ObjectPropertyEditorViewModel.SettingsCountText`, and follow the settings as they
  come and go where their list tells of its changes. What a press of the header does, `Show or hide this object's
  settings`, is the expander's help text and the header's, and the header's tooltip. The expander itself has none, and
  one a host gives it is the one over the header ("Drift from `plans/00010`").
- **A list's editor.** The box for a new item is named `New item`, where its name was its placeholder. Of two equal
  items, the second's remove button has an id of its own, `<path>#remove2:<item>`, numbered again as items come, go and
  change places; and each button takes out its own item, through
  `StringArrayPropertyEditorViewModel.RemoveItemAtCommand`, where it took out the first one equal to it.
  `RemoveItemCommand`, which takes out the first, stays for hosts' copies of the row.
- **What breaks**, so the commit is marked `!`; step 9's upgrading note names each (decision 16). Neither ClaudeForge
  nor OpenForge2k builds the package's row, each showing a copy of its own:
  - UI Automation, and so a test that searches through it, finds `Read only` and `Undocumented` where it found 🔒 and 🕵,
    `NEW` where it found `✨ NEW`, an object's expander and its header named `3 settings` where they were named `3`, and
    a list's box named `New item` where it was named by its placeholder;
  - the second of two equal items in a list has a remove button with an id of its own, where both buttons had one id;
  - a tooltip of the package's shows over an object's header, where one a host gave the row, or what it is in, did;
  - a style that reaches a part by its place in the row finds 🔒 and 🕵 each in a border, and a host's style for every
    `Border` reaches those two: a padding of 6 moves the lock by 6 pixels, the detective by 18 and the badge by 24.
- **Left to later steps**: what a theme writes in these parts, as a text box's clear button or an expander's header, its
  id included (6d); the wrapper's mark as a row, and its helper (6e); the walks that read every part (step 8); and the
  README's table of ids, which gains the numbered one (step 9).
- **The tests**, 68 more, under both themes where a theme has a say:
  - `Controls/PropertyEditorWrapperPartTests`, 19: a host's style for each part, by its type and its class, reaches that
    part of the row and nothing else in it, for each editor, and the values in an enumeration's two lists; and each part
    in the markup, whatever its type, carries a class that `EditorClasses` names and no other part carries;
  - `Controls/PropertyEditorWrapperBadgeTests`, 9: each badge is read by its word, in both views, and its glyph by
    nothing; each marks a setting of its own kind alone; pointed at its glyph, each says what it means; a row that is
    none of the three shows and reads no badge; and the words and the tooltips are the host's;
  - `Controls/ObjectEditorTests`, 14: it is named by its header's words, its state read from its pattern; the words
    count the settings as they come and go; its tooltip shows over its header and never over the settings inside it,
    where the one a host gives what the row is in shows; a tooltip a host gives the expander, a text or a control, is
    the one over its header, after the host's delays and heard by its handlers; its words are the host's; and a host's
    own expander keeps the header its theme gives it;
  - `Controls/StringArrayEditorTests`, 16: of `a`, `b` and `a`, each remove button takes out its own item, and what is
    left is numbered again; the mouse, the keys and UI Automation each press one; so it is in a list inside an object;
    each id follows its item through every change of the list; the row is read by its words, the box by its name; and
    that name is the host's;
  - `Themes/EditorControlsTests`, 1: each style of `EditorControls.axaml` selects by a class of `EditorClasses`;
  - `Localization/WrapperStringsTests`, 1 more: what a host's text gives whose placeholder cannot be filled, and what
    one without its placeholder gives, are each read for every word a value is put in, an object's count among them;
  - `ViewModels/ObjectPropertyEditorViewModelTests`, 2 more: the words count every setting, whatever marks it carries,
    and are raised as the list changes;
  - `ViewModels/StringArrayPropertyEditorViewModelTests`, 6 more: `RemoveItemAtCommand` takes out the item at its place,
    whichever are equal to it, and nothing at a place the list has not, and `RemoveItemCommand` the first.
  - The tests' reader of the content view, `ShownContent.Read`, leaves out what is content and no control element, as UI
    Automation's own view does. Avalonia answers so for the text in a control's template, so a box's placeholder and a
    menu item's shortcut, at which no screen reader stops, were in its lists; two of `CopyValueTests`' lose the second.
- **Seen red.** Before the judge, each of 48 planted breaks turned the tests aimed at it red, one at a time, in copies
  of the branch's tree, each green before its first and after its last. After the judge each of 69 did so in the same
  way, its own 11 that no test had caught among them.
- **The judge** (a fresh agent, 2026-12-15) reproduced the build, the tests, the conventions check, the trimmed publish,
  the 516 pictures and 12 of the 48 breaks, drew the 512 pictures above, and compared what peers, a host's styles and a
  host's tooltips find in the row, before and after. It found no test weakened and nothing beyond the step. It had no
  real screen, no real screen reader and no system but Windows. 11 of its own 16 breaks passed every test. What it
  found, each settled:
  - **`NEW` stood one or two pixels off** in 268 of its 512 pictures: in Inter, which a host may draw its rows in, from
    125 percent up, and in seven of the eight other fonts at 100 percent. The step had made two texts of ✨ and `NEW`.
    The badge is the one text it was, and is read from its border, as the other two are ("Drift from `plans/00010`");
  - **a host's tooltip no longer showed over the settings inside an object**, given to the row or to what it is in: the
    expander held a tooltip and cancelled its opening, and Avalonia looks no further up than that. It holds none now;
  - **a host's delays for the expander's tooltip did nothing over the header**, which showed a copy of it. The header
    has none now while the host gives the expander one, so the host's own shows there, with its delays, its place and
    its handlers, and where it is a control too;
  - **the header's count went stale** as a host added to the list of settings it had given. It follows the list now;
  - **this record and the commit left out some of what breaks**, a host's style by type. The one for every `Border` is
    what is left of it with the badge one text again, and is named above;
  - **two statements were wrong**, one beside the badge in the markup and one in `tests/AGENTS.md`, and
    `ObjectEditorTests` held a copy of `OpenTooltips`. Each is put right;
  - **what its 11 breaks changed, no test held.** A test holds each now.
- **Verified on Windows**, after the judge's findings were settled. The solution's Release build, not incremental, with
  warnings as errors: 0 warnings. 1631 tests, 1615 passed and 16 skipped, the skips those of before by name.
  `repo-conventions check` conforms, and the rooted trimmed publish gives the 3 warnings of
  `trimcheck/expected-warnings.txt` and none new.

**`plans/00010` step 6d: a theme's parts in the package's rows and controls**, built 2026-12-16 as decision 9 gives
them. Nothing is released.
- **Measured first**, on Avalonia 12.1.3, under Semi 12.1.0 and Fluent:
  - **A style reaches every one.** A view of a row of each editor, the JSON block and the menu `CopyValue` builds holds
    142 interactive parts that Semi's templates write, and 129 that Fluent's do: a box inside a numeric box, a clear and
    a reveal button, a spinner's buttons, a list of suggestions, an expander's header, and the scroll bars of every box,
    list and block, each with four buttons and a thumb, most of them hidden until they are needed. A style whose
    selector holds a class of the package's control reaches each, through one template inside another and into a popup,
    and replaces what the theme's template sets itself, the English names of a scroll bar's buttons.
  - **A word in a style can be the host's.** A style reads an `x:Static` once, as its file is loaded, which may be
    before the host sets its words. So each word is an `ITemplate`, which a setter builds for each control it styles.
  - **Over a closed row only a numeric box's two buttons show another tooltip.** With the pointer moved a pixel at a
    time along five lines across each editor, editable and locked, every other tooltip spans and opens as it did before.
    A list of suggestions, once it is open, shows one of its own now (below).
  - **The look holds**: the 1028 pictures by which 6c was compared, its own 516, its judge's 336 at 100 to 225 percent
    and 144 in nine fonts, and 32 in Inter, drawn again with Skia before and after, are the same, pixel for pixel.
  - **The time.** In a headless window, the medians of five rounds of before and after in turn: 96 rows take 2060 ms to
    show before and 2090 after under Semi, and 797 and 768 under Fluent. 700 controls of a host's own, with none of the
    package's beside them, take 3 percent longer under Semi and 6 under Fluent, and 60 lists with their bars shown 6
    percent longer under Semi and as long under Fluent. From round to round the difference ran from 4 percent shorter to
    13 longer.
- **Each of those parts has a name and an id and, but for a scroll bar and its parts and a box that stands for its
  control, a tooltip** (decision 9). They come from styles in `Themes/EditorControls.axaml`, whose selectors hold the
  package's classes, so a host's own controls, its grid and its menus among them, keep the parts their theme gives them:
  - the id is that of the nearest control above the part that has one, and the part's role, as the plan's table has
    them: `settings.name#clear`, and `settings.mode#text#vscroll#up` for a part of a part of a part. It follows its row
    to another property. In a control whose id a host takes away, no part has one;
  - the words are the host's, `WrapperStrings`' keys, which step 2 brought: those there are as the theme makes the part,
    with its row, hidden or not, or, for what a bar or a list holds, as that is first shown;
  - the box inside a numeric, an auto-complete or an editable combo box has the focus a person types with, and stands
    for its control. It takes the control's name, as the styles of `Themes/AccessibilityNames.axaml` give it to the
    first two, and its help text, the property's description, but while the box has an error, which a screen reader
    reads only where there is no help text. The control's tooltip shows over it, and it has none of its own ("Drift from
    `plans/00010`");
  - an open list of suggestions shows its tooltip below it, or above it where its window has no room there, and so over
    none of them;
  - a bar pointed at shows the tooltip of the control it scrolls;
  - the two buttons of the menu `CopyValue` gives a grid that has none, shown while the menu is taller than its window,
    take their grid's id as its item does.
- **What breaks**, so the commit is marked `!`; step 9's upgrading note names each (decision 16). Neither ClaudeForge
  nor OpenForge2k builds the package's row, each showing a copy of its own. Both show the JSON block in two views and
  turn `CopyValue` on for eight grids, whose parts the styles reach, and neither has a style of its own for those:
  - a host's control theme, or a style of the host's with no class or state in its selector, that gives one of these
    parts a name, a tooltip or an id, in a row, in the JSON block or in the menu `CopyValue` builds, loses to the
    package's; one whose selector holds a class wins, added after the include;
  - UI Automation, and so a test that searches through it, finds each of these parts by the id above, where it found the
    name the part has in its theme's template, as `PART_TextBox`;
  - the tooltip over a numeric box's two buttons says what each does, where it was the property's description;
  - an open list of suggestions shows a tooltip where it showed none but that of a suggestion's own description;
  - the box inside a numeric or an auto-complete box is read with the property's description, where it was read with its
    placeholder, as `(inherits: 30)`. A row's text box is read so already, and where a property has no description the
    box is still read with its placeholder;
  - in an application whose words are not English, a scroll bar's buttons and thumb in a row or in the JSON block are
    named in the host's words, where they were named in English.
- **Left to later steps**: the names of a numeric box's two buttons, of the box inside it and inside an auto-complete
  box, and of an expander's header, which `Themes/AccessibilityNames.axaml` gives wherever they are, the first two in
  the words there are as that file is loaded, which are English where the host sets its own later: the wrapper's helper
  gives them in 6e, as it gives an editor that a host's template shows in a row its parts' names, tooltips and ids; the
  plan's test of a row in a list that virtualizes its items, which 6e's hold for the package's row and for one a host
  marks; the walks that read every part (step 8); and the README's table of ids, which gains the roles (step 9).
- **The tests**, 87 more, each under both themes but the last:
  - `Themes/ThemePartTests`, 82: in a row of each editor, editable and locked, and in the JSON block, each part has the
    name, the tooltip and the id the plan's table gives it, the id on the part its role says it is, and there is no
    other; each button, pressed, does what its id says; a part takes the words there are as it is made, and follows its
    row to another property, an object's header too; the box inside an input shows its control's tooltip, the
    description, on an editable row and on a locked one, and is read with its control's help text, or with its error
    while it has one; the tooltip of an open list of suggestions covers none of them, and whoever rests on one and
    presses the next has the next; a scroll bar shows the tooltip of what it scrolls; a host's own controls of the same
    kinds keep their theme's parts, beside a row and in one; a host's style for a part replaces what the package gives
    it; and in a view of every editor, the block and the menu, no two controls have one id;
  - `Behaviors/CopyValueTests`, 4 more: the menu's two buttons have their words and their ids, which follow the grid's,
    and a host's menu and its grid keep what their theme gives them;
  - `Controls/PropertyEditorWrapperAutomationIdTests`, 1 more: both inputs of an enumeration, shown at once, share the
    path and the id of each part both have, which is why a row shows one alone. Its lists of a row's ids gain the
    parts'.
- **Seen red.** Before the judge, each of 99 planted breaks turned the tests aimed at it red, one at a time, in copies
  of the branch's tree, each green before its first and after its last. After the judge each of 113 did so in the same
  way: those, five of what its findings changed, and nine of its own, eight of which no test had caught.
- **The judge** (a fresh agent, 2026-12-16) reproduced the build, the tests with their 16 skips by name, the conventions
  check, the trimmed publish, the 1028 pictures and nine of the 99 breaks, and with a probe of its own read every part
  in 55 states of the rows under each theme and pressed each button by its id. It found no test weakened and nothing
  beyond the step. It had no real screen, no screen reader and no system but Windows. 9 of its own 20 breaks passed
  every test. What it found, each settled:
  - **an open list of suggestions showed its new tooltip over the next suggestion**, 20 pixels below the pointer, where
    it stayed as the pointer moved down and took the press meant for that one, so that a person had to press twice. It
    opens below the list now. The walk of the pointer above had crossed closed rows alone, and this record and the pull
    request had said that no other tooltip changed;
  - **a box with an error was read with its property's description in place of it**, where a host's view model reports
    one. It is read with the error, as it was;
  - **the tests compared a row's parts as a set**, in which two that had each other's id and words were still all there,
    and they looked at no locked row, no empty id, no editor of a host's in a row and no object's header as its row
    takes another object. They do now. The ninth break that no test caught is one of the tests' own reader, and changes
    nothing while the package's code is right;
  - **this record left out some of what breaks**: the JSON block and the menu in the first, the list's tooltip, and that
    both consumers show the two. The first commit's footer leaves out the last of them too;
  - **`#left` is at a bar's right end in a view that runs from right to left**, and scrolls there, as the theme's own
    name for it did. The remarks on the ids say so now, and step 9's table of ids is to.
- **Verified on Windows**, after the judge's findings were settled. The solution's Release build, not incremental, with
  warnings as errors: 0 warnings. 1718 tests, 1702 passed and 16 skipped, the skips those of before by name.
  `repo-conventions check` conforms, and the rooted trimmed publish gives the 3 warnings of
  `trimcheck/expected-warnings.txt` and none new.

**`plans/00010` step 6e: the wrapper's helper**, built 2026-12-16 as decision 9 gives it, but for the two departures in
"Drift from `plans/00010`". Nothing is released.
- **Measured first**, on Avalonia 12.1.3, under Semi 12.1.0 and Fluent:
  - **The names' file builds its root wherever it is included.** `AccessibilityNames.axaml`, whose root is an internal
    `Styles` of the package's own with no `x:Class`, is built where the bundle includes it and where a host includes the
    file alone, from markup compiled in another assembly and loaded at run time, as `Editors.axaml` is.
  - **An inherited attached property tells the helper of all that joins or leaves a row.** Set on the control marked, it
    reaches each control as it joins the row and before its template is applied: one the host hides, what a popup holds
    before it first opens, and what a flyout and a context menu show while they are open. A list's container loses it as
    the list puts it away. So one property stands for most of the events decision 9 names; the rest, which bring no
    control, are heard each by its own. It says nothing of what a tab or a page holds, which stays its logical child
    while another is shown: only its visual parent changes then, or, in a list that hides its items, whether it is
    visible. The first version heard neither.
  - **A style's binding counts as set before it has a value**, which the plan has otherwise ("Drift from
    `plans/00010`").
  - **The time.** Two pages were timed twice each, 15 rounds at a time, with the helper and without it in turn, on
    Windows, with .NET's background collector off (`DOTNET_gcConcurrent=0`): with it on, one and the same build gave the
    judge 0.87 and 1.60 for the focus through Fluent's grid. The ratios of the medians, first and second time, are
    these. A host's editor that holds a grid of 400 cells, 300 of them boxes, in a row against one outside any row with
    the helper's handlers taken away: under Semi, to show it 1.07 and 0.99, to scroll it through 1.11 and 1.04 and to
    pass the focus through it 1.01 and 0.97; under Fluent, to show it 1.05, 1.35, 1.04 and 1.04, to scroll it through
    1.03, 1.14, 1.08 and 1.06 and to pass the focus through it 1.04, 1.06, 0.96 and 0.99, timed twice more with nothing
    else running, since other programs ran beside its second time. A tree of 420 items outside any row, with the
    handlers against without, to show it, to scroll it through and to pass the focus through it: 1.02 and 1.08, 0.97 and
    0.98, 0.94 and 1.07 under Semi; 1.00 and 1.03, 1.10 and 0.94, 1.03 and 0.96 under Fluent. So none comes near the 2
    that would bring the plan back. The helper's first build did pass 2, with 2.05 for the focus through Fluent's grid,
    since Fluent puts a button in each box as the box takes the focus, and that button, and the icon in it, each asked
    for a walk of the whole editor. With the icon asking for none it was 1.96 and 1.78, and it is what it is now since
    the button asks for none either.
- **Each part a theme writes in an editor a host's template shows in a row has a name, a tooltip and an id**, where
  nothing has set them. `EditorPartKind` is the table: the parts Semi's and Fluent's templates write in each templated
  control of `Avalonia.Controls` and `Avalonia.Controls.DataGrid`, each with the role and the words of the plan's
  tables, and a test finds none it lacks. `EditorRowPass` gives them in one walk of the row, in the order it is laid
  out, posted once for however many changes. What may change what a part is given asks for it: a control with parts, a
  part or a text that joins the row, a control with parts or a text that leaves it, and decision 9's other events, to
  which two are added. A grid's row or group that the grid drops stays in the grid, hidden, and those after it count
  without it. What a tab, a page, a carousel or a list of controls holds stays in the row and is shown only in turn:
  what comes after it counts with it or without it, and it is given everything anew as it is shown again:
  - an id is that of the nearest control above the part that has one, or else the path of the property the row shows,
    and the part's role. Two boxes with no id give `<path>#clear` and `<path>#clear2`, whether or not the first's button
    is there, since Fluent's comes and goes with the focus;
  - a tree item's chevron, a grid's group's expander and a table's column's grip take the text their header shows,
    `#expand:Models`, and follow it as it changes;
  - a calendar's days are named by their dates, in the current culture's long form;
  - what the host sets stays the host's, whether its own template, its control theme, a style before the include or
    after it or the control itself sets it, and what a theme's template or a control's own code sets stays theirs. The
    package writes at the priority of a style and only where nothing has, and takes back what it wrote as a part is
    given anew or leaves its row;
  - Fluent's two buttons in a text box have no name and no class, so each is told by the control theme it holds, and a
    host's button there stays the host's. Fluent puts the clear button in as the box takes the focus, which changes no
    other part's number, so the button asks for no walk: it is given what the last one made for its box, and a walk
    follows only where that does not tell, as where something between the two has an id or another button had that
    number first;
  - a list's tooltip opens below the list, or above it where its window has no room there, as 6d's does, and at the
    place the host gives it where the host gives one; and a part that stands for its control is read with its error
    while it has one.
- **`PropertyEditorWrapper.IsRow`** marks a control a property's row. The wrapper marks itself, and a host's copy of the
  wrapper does so with one attribute on its root, by which ClaudeForge's and OpenForge2k's editors can be covered.
- **The six names `AccessibilityNames.axaml` gave are the helper's**, given wherever the parts are, as their control's
  template is applied, and only where nothing has set them. The file holds no style and keeps its address; what was
  measured of each part stands beside the helper's code. The spinner's two names and the chevron's are the words there
  are as the part is named, where the file read them once as it was loaded.
- **What breaks**, so the commit is marked `!`; step 9's upgrading note names each (decision 16):
  - a host's control theme, or a style of the host's before the include, that names one of the six parts now wins, where
    the package's name replaced it;
  - in an editor a host's template shows in a row, UI Automation, and so a test that searches through it, finds each
    part by the package's id, where it found the name the part has in its theme's template, as `PART_ClearButton`, and
    reads it by the package's word where it read a type's name or a placeholder; and each part that acts shows a tooltip
    of its own, where the one of the editor, or of what the editor is in, showed;
  - in such an editor a calendar's days are read by their dates, where each was read by the number it shows, and the
    first button of a split button that has a name by that name, where it was read by what it shows;
  - a host that includes `Themes/Editors.axaml` or the names' file in one window's styles has the six names in every
    window, since the helper hears the whole process. The palette stays that window's;
  - a control whose template was applied before the file was loaded keeps its parts unnamed until a template is applied
    again, where the styles reached it;
  - an assembly built against an earlier version whose own markup includes the names' file by its address has to be
    built again: the method that builds the file returns another type, so the app ends with a `MissingMethodException`
    as it starts. Neither ClaudeForge nor OpenForge2k includes it but through the bundle, which is as it was.
- **Limits the plan does not name**:
  - an id on the row's own root comes before the row's path;
  - a context menu or a flyout that a host's style, and not the control itself, gives a text box, selectable text or a
    scroll bar is taken for the theme's, and its two scroll buttons are passed over;
  - a hidden or a blank text in a header is passed over, and a tree item hidden from the first whose header is no string
    counts for nothing until it is shown, since its text is not known;
  - a grid's cells count in the order of its columns, wherever a person drags one, and the details a grid has closed
    keep their numbers;
  - a scroll viewer inside a control hidden from the first counts only once that control is shown, since no template
    wrote it before;
  - a part that stands for its control follows the control's `Name` and not its `LabeledBy`, as the styles did;
  - what a tooltip shows is left alone, and so is what an adorner holds;
  - a control theme that a host gives a part or its control once the package has given the part something stays behind
    that until the part's next event, since a theme's values rank below every style's. Where a host takes a name or a
    tooltip of its own away, the package's comes at that event too, where its id comes at once;
  - two rows of one path share their parts' ids, a row inside another row of the same property among them;
  - a control marked a row while a flyout is open in it covers what that shows once it is opened again; children a
    host moves in a panel that its own control template writes are not numbered again; and a name that
    `SetCurrentValue` gives a box inside a control is lost as the control is named anew;
  - an editor that holds itself, as a control does that a host's template hands out twice, the second time inside it,
    hangs the app as it is drawn, in a row and outside one: Avalonia throws as the control is placed again and leaves it
    inheriting from itself, which it then reads without end (measured 2026-12-16, with the helper and without it).
- **Left to later steps**: the lines the package writes (step 7); the sweeps over the package's IL, the helper's one
  lookup of a resource among them, and the walks (step 8); and the README's table of ids, with these roles, `IsRow` and
  the limits (step 9).
- **The tests**, 324 more, each under both themes where a theme has a say:
  - `Themes/HostEditorPartTests`, 138: in an editor of each standard control, in the wrapper's row and in a host's own
    marked one, each part has its name, its tooltip and its id, compared whole with a list written by hand, each id on
    the part its role says it is, and none from a style of the package's; no control of the two packages has a part the
    table lacks, and a host's control derived from one of them has its parts; a tooltip a host gives a control is the
    one over the part that stands for it, and the part is read with it, or with its error while it has one; a list's
    tooltip covers none of its items; what a host gives a part wins, in each of the ways it can give it; what is taken
    back leaves a part as though nothing had been given;
  - `Themes/HostEditorIdTests`, 35: the numbers, as controls come, go, move and are hidden; an id above a part; a row
    inside a row; one id for one control in a view of every standard control, and in a grid shaped like ClaudeForge's
    hooks view, with details and editing templates, where the parts under an id the host binds to its entry keep theirs
    as entries before them are added, removed and scrolled out of view; the headers of a tree, a grid's groups and a
    table;
  - `Themes/HostEditorEventTests`, 57: each event gives the parts it concerns anew and leaves the others alone, down to
    the number of values set, what an open popup shows among them; a row given another property; a row in no window; a
    calendar's days; and the helper is started by the first wrapper, the first control marked and the names' file, each
    the first of the three, and once; and nothing the helper keeps outlives a flyout, a control or a window the host is
    done with;
  - `Themes/HostEditorTurnTests`, 14: what two tabs, the pages of three kinds of page, the items of a list and of a
    carousel, and a control of the host's own show in turn has the ids of its place, shown for the first time and again,
    and the path and the words its row has been given meanwhile;
  - `Themes/TemplatePartAutomationNameTests` and `Themes/TreeChevronAutomationNameTests`, 49 more: the six names outside
    any row, given anew with a template and left to a host that names the part itself, which were red with the file's
    six styles put back;
  - `Themes/ThemePartTests`, 30 more: each part of the package's own rows, editable and locked, has it all from the
    package's styles, read in a row the test has unmarked, since in a marked one the helper gives what a style no longer
    does. A host's own controls in a row, whose parts 6d left to their theme, have the helper's now, and
    `HostEditorPartTests` reads them in place of two cases here.
  - `Themes/EditorsThemeTests`, 1 more: the names' file, as `Editors.axaml` does, gives a host's compiled include a
    public method that returns an internal root. One test there expects the six names in every window now, with the file
    in one window's styles.
- **Seen red** before the judge. Each of 429 planted breaks turned the tests aimed at it red, one at a time, in copies
  of the branch's tree, each green before its first and after its last. At first 415 of 428 came out as listed. Of the
  other thirteen, four were the list's own mistakes and nine were lines that no test held as it claimed to: seven tests
  were corrected, one break was added for one of them, and each is red since. None hid a defect of the package. Step
  6d's 113 were planted again over this step's tree, since in a marked row the helper gives what a style no longer does:
  90 turn 6d's own tests red, 20 the test added here alone, which reads an unmarked row, two that test once it read
  locked rows too, and one this step's tests of a host's editor.
- **The judge of 2026-12-16 refuted the first version.** Each build, test and check it ran again gave what was
  reported, and it found these, each put right since and held by a test that is red without the change:
  - what a tab, a page, a carousel or a list of controls holds asked for no pass as it was shown again, so that two
    parts could have one id, keep those of the property the row showed before, or have none;
  - the pages of a `CarouselPage` were passed over, since its list is not the parent of its items;
  - a host's own button in a carousel of its own template was read "Previous" or "Next" for the column it stands in;
  - an id that a host took away was followed by none of the package's;
  - what a flyout had shown was held after it closed while its row was in no window;
  - this record told of neither three of the changes now under "What breaks" nor five of the limits now above, and it
    had a control theme set later win at once;
  - of 34 breaks of its own, 17 left every test green: 14 in the package, each caught by a test now, and three that
    weaken what the tests themselves read, which shows only where the package is wrong as well.

  35 breaks were planted over the second version, those 14, two of them each in two ways, and 19 in what it
  changes, one at a time in copies of the tree: each turned red the tests aimed at it.
- **Verified on Windows**, after the judge's findings were settled. The solution's Release build, not incremental, with
  warnings as errors: 0 warnings. 2042 tests, 2026 passed and 16 skipped, the skips those of before by name.
  `repo-conventions check` conforms, and the rooted trimmed publish gives the 3 warnings of
  `trimcheck/expected-warnings.txt` and none new.

**Two defects of step 6e put right**, 2026-12-16, in a change of its own. The judge found both in 6e's second commit,
and 6e merged with them, its pull request naming both (JanusMael/Bennewitz.Ninja.AppKit#90). Nothing is released.
- **What a carousel shows beside its current item was passed over.** Its panel's `IndexFromContainer` gives -1 for the
  item that goes in a transition and for the one a swipe brings, which a pass took for hidden. So two parts had one id
  while a transition went on, and what a person swiped to from something with no part had neither an id nor a tooltip,
  or kept those of the property the row had shown before. What is shown and has no index is counted after the current
  item now, which so keeps its ids. 6e's first commit had this too.
- **Under Fluent the tooltip of a box's clear button shut as it opened**, the first time a person pointed at it after
  moving to its box. The button is given what it takes without a pass, and was counted in none. The tooltip's own text
  joins the row and asks for one, which took the button for new and gave it everything anew, its tooltip taken back for
  a moment. The button counts into the pass whose making it is given now. 6e's second commit brought this.
- **What an adorner holds is in the row**, where 6e's record had it in none: Avalonia makes the adorned control its
  logical parent (`AdornerLayer.cs`, 198 to 209), so it asks for a pass as it comes and as it goes. It is left alone, as
  what a tooltip shows is.
- **The tests**, 42 more: `Themes/HostEditorTurnTests`, 36, what a transition shows at once, what a person swipes to,
  forward, back and from something with no part, what gives way to something with no part, what missed one pass alone,
  and the text a header shows in turn; `Themes/HostEditorEventTests`, 6, the tooltip of a box's button, pointed at twice
  each time its box has the focus, a flyout that moves from one control to another, and what comes to a row while it is
  in no window.
- **Seen red.** 15 breaks, six in what this changes and nine of the judge's over 6e, each planted alone in a copy of the
  tree that was green before and after it: each turned red the tests aimed at it. Six of the judge's had left every test
  green at first, and five tests and one line of a sixth were written for them.
- **The judge of this change** found no defect in it, and one in its tests: the check that no two parts shown share an
  id passed over those a control hides, as a box's bars while its text fits, and so read no part at all in 178 of 216
  calls. It reads them now, fails where it reads none, and was seen red on the first of the two defects.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors: 0 warnings. 2084
  tests, 2068 passed and 16 skipped, the skips those of before by name. `repo-conventions check` conforms, and the
  rooted trimmed publish gives the 3 warnings of `trimcheck/expected-warnings.txt` and none new.
- **The maintainer's choices of 2026-12-16** stand where each was asked: 6e's two departures under "Drift from
  `plans/00010`", the pins, the order of the Templates sync, and the three small changes made on 2026-12-24 (below).

**What Avalonia 12.2.1 and Semi 12.1.0.2 broke in ScopedEditors' package**, put right 2026-12-21, between steps 6 and 7
of `plans/00010`, which names neither version. Nothing is released.
- **Why it was looked for.** The pins, Avalonia 12.1.3 and Semi 12.1.0, are the floor every consumer inherits, and the
  tests run on them alone. ClaudeForge ships Avalonia 12.2.1 with Semi 12.1.0.2 (its `main` at `ceb2fb12`, 2026-12-14),
  so the family's tests were run on those, the pins raised in a copy: 19 of 1041 were red, for two defects, a gap
  and two things that hold on the pinned versions alone. Avalonia 12.2.2 and Semi 12.2.0, out on 2026-12-15 and 16,
  break nothing more: with the change the same 4 of 1047 are red on them as on the two before.
- **The wheel could not leave a link that had the focus.** A text gives its link the focus back at each arrange, and
  stopped the request this makes of a scroll viewer, to bring the link into view. Avalonia 12.2 makes that request only
  once the layout is done, when nothing tells it from one for a link a person went to. So what stops is the focus's own
  event: nothing above the text hears the link's focus come back, as nothing there heard it go. On the pinned version a
  host's handler of `GotFocus` above the text is spared that event too ("Drift from `plans/00010`").
- **The button that reveals a password had no name, tooltip or id in the package's own box.** Semi 12.1.0 writes a
  `ToggleButton` there and 12.1.0.2 a `ToggleSwitch`, and the style picked the first by its type alone; it takes any
  kind of toggle of that name now.
- **In a host's editor the two buttons by which Fluent's command bar scrolls its popup had nothing.** Avalonia 12.2's
  Fluent puts the commands in a view it made for menus, with two buttons no theme names; they have what a menu's have.
- **Left for whoever raises the pins**, 4 tests, each true of the pinned versions: a button whose content is a control
  is named by the content's type, where 12.2.1 names it by the first text in that content; a tree item's chevron is
  the only way to expand it, where 12.2.1's item expands through its own peer; and the parts of a command bar, and the
  ids of a view of every control, which hold the two buttons more there.
- **One build serves them all.** The package's assemblies and tests, built on the pins and run with Avalonia 12.2.2 and
  Semi 12.2.0: the same 4 are red, and nothing else. AppServices' 1043 tests give no failure on Avalonia 12.2.2, the
  usual 16 of them skipped.
- **The tests**, 6 more: nothing above a text hears the focus its link is given back, the button that reveals a text has
  all of it whichever toggle a theme makes it, and a command bar's two buttons have what a menu's have, under both
  themes. They stand in for the later versions on the pinned ones, where each of the three is red without the change.
- **Seen red:** 7 planted breaks, each alone in a copy of the tree green before and after: the focus's event let
  past the text, the request stopped in its place, every link's focus stopped, the toggle picked by either type alone,
  and a command bar's view taken for a list's or every view for a menu's. Each turned red the tests aimed at it.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors: 0 warnings. 2090
  tests, 2074 passed and 16 skipped, the skips those of before by name. `repo-conventions check` conforms, and the
  rooted trimmed publish gives the 3 warnings of `trimcheck/expected-warnings.txt` and none new.

**What the review of that change found**, put right 2026-12-21 in a change of its own. It found the three fixes sound on
Avalonia 12.1.3, 12.2.1 and 12.2.2, and four things beside them. It merged with them, its pull request naming each
(JanusMael/Bennewitz.Ninja.AppKit#92). Nothing is released.
- **A move of the focus to another link of the text went unheard.** The text stopped the focus of any link while it was
  arranged, so where a host's own handler moved the focus on as it was given back, nothing above the text heard the link
  it went to. The text stops the one link it gives the focus back now.
- **A command bar that scrolls by a plain view lost that view's two bars.** Only a host's own template has one, and a
  menu's lost them before. Both have what any view's bars have now.
- **A test could no longer fail for what it is there for.** Where a host refuses a link the focus, the text is to stop
  nothing after that; the test asked for a link to be brought into view, which the text stops no more. It goes to the
  link again now, and sees it come into view.
- **A record was wrong**: Avalonia 12.2.1 does name a button whose content is a control, by the first text in it. It is
  corrected above, and what a host hears where the focus goes elsewhere in between, under "Drift from `plans/00010`".
- **The tests**, 8 more: a link the focus is moved on to, by a handler as it comes back and once it has, and a command
  bar and a menu that scroll by a plain view, each under both themes.
- **Seen red:** 3 planted breaks, each alone in a copy of the tree green before and after: every link's focus stopped
  during the arrange, the one link's stopped for good, and a menu's view without the two bars. Each turned red the tests
  aimed at it.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors: 0 warnings. 2098
  tests, 2082 passed and 16 skipped, the skips those of before by name. `repo-conventions check` conforms, and the
  rooted trimmed publish gives the 3 warnings of `trimcheck/expected-warnings.txt` and none new. On Avalonia 12.2.2 and
  Semi 12.2.0, the pins raised in a copy, the same 4 of the family's 1055 are red as before it.

**`plans/00010` step 7: the log lines**, written 2026-12-16 as decision 11 gives them and built over `main` on
2026-12-21. Nothing is released.
- **The line a failed copy writes is in the family's form**: `[Editor.CopyFailed] reason={Reason}`, a Warning as before,
  its reason the exception's type name. It was `Copying a cell's value to the clipboard failed: {Exception}` with the
  exception itself in the hole, which a host's sink writes whole, its stack inside the line. Avalonia's logger takes no
  exception, so neither the message nor the stack is carried, which the plan names as a limit. The package's other two
  lines, `[Editor.Strings]` (step 3) and `[Editor.LinkFailed]` (step 6a), were in the form already.
- **What holds the three.** `Logging/LogLineTests` makes each be written, by a word whose text fails in each of its four
  ways, a link whose opener throws and a cell whose text cannot be read, and reads it as Avalonia's logger is given it:
  one Warning, its template as the test spells it out, its values text. `LogLineForm` holds it to the form, and
  `LogLineFormTests` holds that to what it must refuse. Another test finds each call to Avalonia's logger in the
  package's sources, and fails on one that writes none of the three, or on a mention of `Trace`, `Debug` or `Console`,
  since CodeQuality's `BNCQ1012` reads no call to that logger.
- **What breaks**, so the commit is marked `!`: a host that looks for the old text in its log, or takes the exception
  from the line's value, finds neither. Step 9's upgrading note names it.
- **Seen red.** Each of 23 planted breaks turned the tests aimed at it red, one at a time, in copies of the branch's
  tree, each green before its first and after its last: among them the copy's old line, an exception in the hole of each
  line, a line no test makes be written, and the form with one of its rules taken away, eight of them in turn.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors: 0 warnings. 2138
  tests, 40 of them new, 2122 passed and 16 skipped, the skips those of before by name. `repo-conventions check`
  conforms, and the rooted trimmed publish gives the 3 warnings of `trimcheck/expected-warnings.txt` and none new.

**What the review of step 7 found**, put right on 2026-12-21, after JanusMael/Bennewitz.Ninja.AppKit#94 had merged with
it named in its text. The package's change was right, and all of it is in the tests. Nothing is released.
- **A second line beside the right one was seen only when it too began with `[Editor.`.** Each cause is now held to one
  line at Warning or above, whatever it says, and to the control it is written for.
- **A copy that did not wait for the clipboard would have passed**, since the copy's test failed at reading the cell. A
  clipboard that refuses the text is a cause of its own now, in a window whose platform answers with the test's
  clipboard (`Support/ServingPlatform`, which `RecordingLauncher` uses too). What a cause throws holds another
  exception, so that a line which said the inner one's type or message is seen.
- **`LogLineForm` took a template that ends in a line break**, since `$` matches before one, and so did AppServices'
  twin of it: both end in `\z` now. No line of either family ends so. Rows of their own hold the two to it, and to
  refusing a format inside quotes, and ScopedEditors' to refusing a guid, a date and a character.
- **The scan of the sources missed `TraceSource` and `Debugger.Log`**, and nothing held it to three of the four names it
  looked for. It reads templates and no values, so a second caller of a method that writes a line is not seen; its
  comment and `src/AGENTS.md` say so.
- **Seen red.** The four rows of a line break, in both families, before `$` became `\z`; and 13 planted breaks, each
  alone in a copy of the tree green before and after: seven in the package, among them those above, and six in what the
  tests read by.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors: 0 warnings. 2151
  tests, 13 of them new, 2135 passed and 16 skipped, the skips those of before by name. `repo-conventions check`
  conforms, and the rooted trimmed publish gives the 3 warnings of `trimcheck/expected-warnings.txt` and none new. On
  Avalonia 12.2.2 and Semi 12.2.0, the pins raised in a copy, 4 of the family's 1105 are red, the same 4 as before step
  7.

**`plans/00010` step 8: the tables, the sweeps and the walks**, written 2026-12-16 as decision 14 gives them and built
over the merged steps on 2026-12-22. Nothing is released.
- **What the package makes was read first**, from its IL, its compiled markup's included, every method body of it. All
  colours and brushes are the palette's markup's, `EditorColors.axaml`, but for the two decision 14 allows and for two
  `Transparent` fills step 6a wrote in a link's style, which take `EditorColors.NoFill` now and look as they did. All
  lookups are its markup's too, but for the helper's one, of Fluent's two button themes. Nothing builds a window or a
  flyout, requests a theme or reads the application. Eleven data templates are in the row's markup, the other four are
  the package's own. In C#, controls are built in `CopyValue`, `LinkifiedTextBlock`, `JsonHighlightBlock` and the four
  templates.
- **The sweeps hold it there**, in `AssemblyQualityTests`, `BNAQ1010` for each of these and `BNAQ1011` for the helper's
  keys. Each asserts through the rule's reading the uses it must go on seeing. For what the package never uses,
  `ConfinedUseCanary` in the tests uses each member a confinement names, but Avalonia's internal `KnownColors`, and a
  test reads that every one is reported.
- **The tables**, `CommonControls` and `CommonTemplates`, hold every control, every flyout and every data template class
  the package declares, by reflection, and `CopyValue`, which is no control and builds one. Each control is built,
  carries its style class, takes its standard control's theme and sets no template of its own; what each template builds
  has a root that is named, with no symbol.
- **The walks** read 21 views, `Scenes`, under both themes: each row of the two tables, a row of each of the eight
  editors with everything it may show, all eight at once, and a host's editor of every standard control, in the
  package's row and in one the host marks. `Walker` shows each part a theme hides, opens each menu, flyout, popup and
  tooltip, and says whose each control is. In each view the package's own controls are those the view names by their
  ids, and a theme's parts as many as the tables say; then each has a name with no symbol, a tooltip but for a scroll
  bar's, and an id no other there has; each glyph is in neither automation view and its word is read in its place; and
  each word is the host's. Each key of `WrapperStrings` is shown in a view, or is one of seven that a view model or a
  converter gives, which `WrapperStringsTests` reads.
- **They found nothing to put right in the package.**
- **What they pass over is counted**: the host's own controls, the days and months a calendar builds in its own code, a
  theme's context flyouts, the parts and the items of the host's grid and menu that `CopyValue` works on, and thirteen
  English texts in a host's editor, each of which has to be met: three that Avalonia's code sets and ten that both
  themes' templates write, a scroll bar's and a drawer page's.
- **What the plan leaves open, or has otherwise**:
  - a symbol is one Unicode calls `OtherSymbol`, or a mathematical one outside ASCII. AppServices' walker, by whose
    rules the plan has these read, takes `OtherSymbol` and the arrows, which misses two of this package's own glyphs, a
    danger's `⊗` and a remove button's `×`;
  - a text with a hand for its cursor is a control only where the hand is its own, or a panel's or a border's around it.
    A control inherits its cursor, into a popup too, so under Semi a menu's item's text and what an open combo box lists
    have the item's hand and the box's;
  - a part is met though its theme, or its control's own code, hides it once it is shown: a scroll bar's track hides its
    thumb while nothing scrolls, even in a bar set `Visible`;
  - that each colour is in each of the three dictionaries stays `EditorColorsTests`' to hold, from the palette as it is
    loaded. `ThemeResourceIntegrityTests` holds the keys: every one the markup asks for, C# names or the palette
    declares, whatever it is called, where it read those that begin with `LE.` alone and passed over the palette's other
    six.
- **`ScopedEditors.Tests` states its isolation**, `AvaloniaTestIsolationLevel.PerTest`, the level the headless platform
  gave it with none stated. That settled its `BNCQ3004` before the sync that brought the rule (above).
- **The guides**: ScopedEditors' column of the root `AGENTS.md`'s "Common controls" has no "not yet" left, and its
  invariants, `src/AGENTS.md`'s and `tests/AGENTS.md`'s rules name these guards.
- **Nothing breaks**: no public member, no key, no id and no look changes.
- **The tests**: 298 more, 17 of them the sweeps'. A view is walked once under each theme, and every rule reads that
  walk.
- **Seen red.** Each of 110 planted breaks turned the tests aimed at it red, one at a time, in copies of the branch's
  tree, each green before its first and after its last: every one row 8 of the plan's steps names, and others in the
  walker, the tables and the canary themselves, since a walk that stops reaching a place would leave the rest green. Of
  the first 109, 99 came out as listed. Five did not compile as they were planted and the helper hid two more, the
  list's mistakes; three showed two gaps in the walks, a content's type taken for a name and a theme of a walk that
  nothing held, and both are closed.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors: 0 warnings. 2449
  tests, 2433 passed and 16 skipped, the skips those of before by name. `repo-conventions check` conforms, the rooted
  trimmed publish gives the 3 warnings of `trimcheck/expected-warnings.txt` and none new, and CodeQuality `2026.4.1212`,
  its pin raised in a scratch copy, reports nothing in ScopedEditors' projects, where no suppression of a rule of its is
  left.
- **On Avalonia 12.2.2 and Semi 12.2.0**, the pins raised in a copy, 11 of the family's 1403 are red: the 4 that were
  before, and 7 of these, each true of the pinned versions alone and for two of the 4's reasons. Six are the walks of a
  host's editor under Fluent, which count the parts of a theme's and meet two more there, the buttons that scroll the
  menu of a command bar: the package gives both a name, a tooltip and an id, and with the two in the tests' table every
  walk and every test of a host's parts passes. The seventh reads that a button with an icon alone is named by the
  icon's type, which the walker takes for no name; 12.2 gives such a button no name itself.

**What the review of step 8 found**, put right on 2026-12-22, after JanusMael/Bennewitz.Ninja.AppKit#96 had merged with
it named in its text. The package was right and is unchanged: all of it is in the tests, of which five planted defects
had passed every one. Nothing is released.
- **The sweep of colours named no pen, no shadow, no effect and no converter that makes a brush**, nor
  `SolidColorBrush.Parse` or the casts of `HsvColor` and `HslColor`, so a `BoxShadow` with a colour of its own in the
  row's markup passed. Its members are now those by which Avalonia 12.1.3's public API gives a colour, or what holds
  one, from no other. AppServices' sweep had the same list and has the same members, each used in a canary of its own,
  `ColourCanary`. ScopedEditors' sweep of lookups names `StaticResourceExtension` too, allowed in the row's markup,
  which takes its converter by one.
- **A tooltip counted whatever it was**, a view model by its type's name. It counts for the text it shows, its own or
  that of the control it is.
- **A screen reader's item type and item status were not read for English**, and nothing held the walker to the help
  text. `WalkerTests` puts a word in each of nine places and asks for it back.
- **A hand for a cursor counted on a text alone**, so a border around an icon that a person presses was met by nothing.
  It counts on whatever it is set on, but for a control with a template, which counts by its type, since a theme gives a
  hand to the items a combo box lists.
- **A name that is only a symbol passed for a glyph's word.** It is told now.
- **Nothing held a view to show what it was given**, and two of the words given, "Set" and "inherited", were ones the
  package could write itself. Each word a host gives is in the marks «» now, and each view has its own list, every word
  of which it shows.
- **Each kind of row was read alone or beside other kinds, and locked.** The view of every editor holds two of each kind
  now, one locked and one not, so an id that two rows would share, and a word in an unlocked row alone, are seen.
- **What the walks still do not see**: a control pressed through a handler with no hand for its cursor and of no type
  they count; and, in a row, a boolean with a value, a severity but a critical one, a danger with no explanation, an
  empty list, an object with other than one setting, and a list's example, most of which the templates' and the view
  models' tests read.
- **Seen red.** Each of 32 planted breaks, those of the review among them, and 44 of step 8's that touch what changed,
  turned the tests aimed at it red, one at a time, in copies of the branch's tree, each green before its first and after
  its last. In AppServices, four more did.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors: 0 warnings. 2460
  tests, 11 of them new, 2444 passed and 16 skipped, the skips those of before by name. `repo-conventions check`
  conforms, and the rooted trimmed publish gives the 3 warnings of `trimcheck/expected-warnings.txt` and none new. On
  Avalonia 12.2.2 and Semi 12.2.0, the pins raised in a copy, 11 of the family's 1413 are red, the same 11 as before.

**`plans/00010` step 9: ScopedEditors' README**, written 2026-12-16 as decision 16 gives it, and held to `main` as steps
6f to 8 leave it on 2026-12-23. Nothing is released, and no code changes.
- **`docs/scopededitors.md`, which nuget.org shows for each of the three packages, tells a host what it gets and how to
  change it**: which theme file to include, with Semi, beside another theme or in one window alone; the palette, and a
  value of the host's own for each theme; the style classes, and which of the host's styles win; the four templates; the
  links in a description, and the contract by which a variable is one; each control's name, tooltip and id, with the
  table of roles; an editor and a row of the host's own, and what the package leaves alone there; every word, with its
  key and its default, and how Semi's own words are translated; and the log lines.
- **Its note on upgrading from `2026.4.1116`** has in a table what no longer compiles, or no longer does what it did,
  with what takes its place, and under it what a person, a screen reader, a UI test or a host's style finds otherwise:
  each change decision 16 lists, those the records of steps 2 to 8 add under "What breaks", and those their judges
  found.
- **It was held to the code in four ways.**
  - Its tables of colours, style classes and words were filled from the sources, each name described once and none
    besides. No test holds them there: `docs/AGENTS.md` names the files each row is kept in step with.
  - Its examples are an app, built against the three packages as `release.yml` packs them, and run headless under Semi,
    under Fluent and in one window that includes `Editors.axaml` alone: each of 51 readings is what the text says. They
    read what the text's examples show and not every sentence of it.
  - Package validation against `2026.4.1116` reports no break in `.Abstractions`, one in `.ViewModels` and ten in
    `.Avalonia`, each in the note.
  - A copy of ClaudeForge's sources, its `main` at `ceb2fb12` of 2026-12-14, was brought to these packages by the note
    alone on 2026-12-16, and built again on 2026-12-23 with the packages as they are now. The app compiles; what is left
    are five of its test files, each of which names a type the table lists as gone. None of its tests was run.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors: 0 warnings. 2460
  tests, 2444 passed and 16 skipped, the skips those of before by name. `repo-conventions check` conforms, and the
  rooted trimmed publish gives the 3 warnings of `trimcheck/expected-warnings.txt` and none new.
- **What its judge found, put right in a change of its own right after.** No code was wrong, and the text was in four
  places, each shown by a run or by the sources:
  - In the package's own rows a host's plain style wins for the six names of `AccessibilityNames.axaml`, which are
    given only where nothing has set one. The text said it loses, as it does for a tooltip and for an id.
  - A date picker's months follow the current culture. Semi's words are the "day", "month" and "year" of an empty one.
  - `[Editor.LinkFailed]` is written where the window's launcher throws. Avalonia's own for a desktop answers false
    instead, and writes an Error of its own.
  - A link that has opened takes the visited colour in its own text and in each text built later, and not in another
    already on screen.

  Ten more points were imprecise or missing. The text now has a section, "Showing a property", with the loop that loads
  and saves an editor, the row's markup, where the template of a host's own editor goes, and `CopyValue`,
  `JsonHighlightBlock` and `TipCell`. It says where an address ends, which words are links whatever `Describe` gives,
  that a context menu a host's style sets is taken for the theme's, and which two tooltips an upgrade changes.
- **The examples app reads the four, the new section, and what is said of links, menus, tooltips, selectors and
  templates,** under Semi and under Fluent: 123 readings with the 51 above, each as the text says. Writing the section
  showed that Avalonia takes an `xmlns` on a file's root element alone, so the README declares `vm` with its other
  namespaces.
- **Found on the way**: the package's row shows neither of two things its view model's comments say it does (changed on
  2026-12-24, below).

**What a row says of its editor, and four small fixes, in one change before ScopedEditors' release,** 2026-12-24, by the
maintainer's choices of 2026-12-16 and 2026-12-24. Nothing is released.
- **A row warns that no editor matches its value.** For a `Dictionary`, a `Complex` or an `Unknown` the factory gives a
  text box, empty where the value is a map or a list, and what is typed there is saved in the value's place. The view
  model said so in `UnsupportedShapeNotice`, whose comment gave the row a badge that no markup had. The row shows a ⚠
  now, after its name and its other badges, in the text's colour as ClaudeForge draws its own. It is read as "No matching
  editor", the new word `NameNoStructuredEditor`, and its tooltip is the notice. The package's notice now says that what
  is typed replaces the value.
- **A row shows its editor's action beside its name**, `HeaderActionText`, as a link in the theme's look for one, while
  there is a `HeaderActionCommand` too. Its id is `<path>#header-action`, and a locked row's is not disabled, since the
  lock is the value's. Its words are drawn whole, an underscore included, in the colour the theme gives a link in each
  state, whatever a host's style for every text block says.
- **Both can be pointed at between their letters.** Semi's link paints no fill, so in an application the pointer would
  find its letters alone, and between them a press would miss the link and its tooltip would shut. A style in
  `Themes/EditorControls.axaml` gives the link's words and the ⚠ the package's transparent fill, which a host's later
  style replaces. Drawn by Skia, each is found at every point of its box tried, but for 8 of the link's 3840 under
  Fluent.
- **A link in a description stands level with its line**, whose height it leaves alone: it tells its line where its words'
  baseline is. Drawn by Skia in Inter at 14, its words stand on the line's own baseline to a hundredth of a pixel and the
  line is 17.00 high, where one with no link is 16.94. In a font that asks for a gap between lines the line is taller by
  that gap, which Avalonia counts twice where a line holds a control.
- **An address ends before the punctuation, the quotes and the brackets a sentence puts after it**, and keeps a closing
  bracket that closes one opened in it. It ends before a tag and the full stop of a script that puts no space after one
  too, and a markdown link shown as its address is two links. The ids of the links that took more change with them.
- **`CopyValue`'s item copies from the keyboard the grid's current cell**, where it copied the one last right-clicked, or
  nothing. While that cell is scrolled out of sight, down or sideways, it copies nothing. The grid leaves such a cell
  visible and clips it, and keeps the row whose control had the focus marked as the current one, so the item could copy a
  cell nobody saw in place of the one pressed since.
- **A JSON text cut off right after a backslash is shown**, where `JsonHighlightBlock.Json`'s setter threw.
- **What breaks**: nothing in the public surface, which gains four constants of `EditorClasses` and one word. A host that
  shows the notice or the action beside the package's row shows it twice. The README's upgrading note says each change.
- **The tests**: 69 new ones, and the tables hold the new parts, so the walks read the ⚠ and the link in every row.
  38 planted defects, each alone in a copy of the tree, each turned red the tests aimed at it. An independent review
  found the cell copied out of sight sideways, the addresses that ran on, and five defects no test caught, each held now.
- **Seen with real fonts** on 2026-12-24, drawn by Skia under Semi and under Fluent, in Light and in Dark. A row with the
  link and the ⚠ is as high as one without.
- **Verified on Windows.** The solution's Release build, not incremental, with warnings as errors: 0 warnings. 2529
  tests, 2513 passed and 16 skipped, the skips those of before by name. `repo-conventions check` conforms, and the
  rooted trimmed publish gives the 3 warnings of `trimcheck/expected-warnings.txt` and none new.
- **On Avalonia 12.2.2 and Semi 12.2.0**, the pins raised in a copy, 11 of the family's 1482 are red, the same 11 as
  before. That run showed what no test on the pins does: a link's words are styled before the link says its baseline, and
  without that, on 12.2.2 alone, a link stood 16 pixels below its line once a host's style gave its words room while shown.
- **Found on the way**: 🔒 had no fill either, and the pointer found it at half the points of its box (measured by Skia the
  same day), so its tooltip opened over its strokes alone; 🕵 was built the same way (both changed on 2026-12-26, below).

**The tooltips of 🔒 and 🕵 open over their whole box,** 2026-12-26, by the maintainer's choice of 2026-12-24, before
ScopedEditors' release. Nothing is released.
- **Both badges take the ⚠'s transparent fill,** `EditorColors.NoFill`, from the same style in
  `Themes/EditorControls.axaml`. Drawn by Skia under Semi and under Fluent, each is found at 512 of the 512 points tried,
  where 🔒 was found at 260. A host's plain style for every `Border` no longer fills these two; one that names their class
  does, and the README's upgrading note says so.
- **The test**: `PropertyEditorWrapperBadgeTests.Pointed_at_its_glyph_each_badge_says_what_it_means` gave each glyph a fill of
  its own, which hid this. It gives none now, and was red under both themes before the fix.

**`plans/00010` steps 10 and 11: the release, and the messages**, on 2026-12-30, which complete the plan.
- **Released.** ScopedEditors `2026.4.1230`, on the maintainer's word of 2026-12-25, whose conditions were all met: the sync
  and the icons merged, `main`'s own eight checks green, and on Avalonia 12.2.2 with Semi 12.2.0, the newest that day, only
  the 11 known failures among the family's 1482 tests. Tag `scopededitors/v2026.4.1230` on `917d1d4`. Release run
  `52813916020` built, tested (2529 on Linux, 2514 passed and 15 skipped), packed, checked the packs against
  `packages.push`, logged in through trusted publishing, pushed the three ids at 18:35 UTC and made the GitHub Release,
  marked Latest, with the three packages. AppServices, last released at `2026.4.1210`, was not.
- **Rehearsed before the tag.** The three packages, packed from `917d1d4` at that version, went into a new application that
  takes them alone: it built with warnings as errors, loaded `Themes/SemiBundle.axaml` from its `App.axaml`, and had the
  four templates.
- **Verified against the feed.** The flat container listed `.Abstractions` and `.Avalonia` within 7 minutes of the push and
  `.ViewModels` within 9, and the registration index all three within 10. Each nuspec names AppKit at `917d1d4`, and the
  same application restored all three with nuget.org as its only source and no HTTP cache, built and ran.
- **Step 11.** ClaudeForge, Templates and the XamlQuality session were told the same day, each in the text the maintainer
  approved. ClaudeForge's names what it changes: a copy of its `main` at `5044a32`, on Avalonia 12.2.2 and Semi 12.2.0,
  builds with what the README's upgrading note says, but for five of its test files, which name types that are gone. None
  of its tests was run. Templates' names the one class that changed package. The XamlQuality session's holds twelve Avalonia
  findings for `docs/avalonia-gotchas.md`. None asks for an answer.
- **OpenForge2k was not told,** by the maintainer's choice that day: the checkout of that name on their machine is one of
  ClaudeForge's repository, at `912a36e` of 2026-10-13, which ClaudeForge's `main` holds.
- **ClaudeForge has made its change of 2026-11-30**, which was an item of Next: its `main` is on AppServices `2026.4.1210`, with
  its own words, its two colours and its classifier given to the package, and no handler of its own.

**`src/AGENTS.md` is divided by project,** 2026-12-30, by the maintainer's choice of 2026-12-26. No code changes.
- **Why.** It was 82,464 bytes long, and ScopedEditors' rules started past its 41,000th, where the Templates session gives
  40,000 characters, from Claude Code's documentation, as all that a session with a 200K context window loads of one file.
- **Where a rule went.** One about a single project's files is in that project's own `AGENTS.md`, which a session loads once
  it opens a file there, beside a `CLAUDE.md` that imports it. One about several projects, or about every project of a
  family, stays, as do the tables of what each project ships and the lists to read before a change. 68 rules moved and 19
  stay:

  | Folder | Rules | Bytes |
  |---|---|---|
  | `src/` | 19 | 17,594 |
  | `src/AppServices.Abstractions/` | 3 | 1,642 |
  | `src/AppServices.EntryPoint/` | 5 | 4,396 |
  | `src/AppServices.Logging/` | 1 | 496 |
  | `src/AppServices.AvaloniaUI/` | 24 | 23,469 |
  | `src/ScopedEditors.ViewModels/` | 2 | 746 |
  | `src/ScopedEditors.AvaloniaUI/` | 33 | 37,371 |

  `AppServices` and `ScopedEditors.Abstractions` have no rule of their own, and no file.
- **No rule was reworded.** A script finds each of the old file's 129 lines with words in them once in the new ones, as it was
  and in its order, but for the tables' heads, and refuses a copy with a rule left out and one with a word changed.
- **The recorded size for `src` is gone** from `.github/repository.json`, every folder in it being within the 40 KB.
  `src/ScopedEditors.AvaloniaUI/` has 2,600 bytes left: past that, its rules are divided by its own folders, `Controls/` first.
- **A slip put right**: the root `AGENTS.md` cited a `UI` group in `Directory.Packages.props`, which is called `Avalonia`.
- **Verified on Windows**: the Release build with warnings as errors, 0 warnings; 2529 tests, 2513 passed and 16 skipped, the
  same 16 by name; the trimmed publish against its baseline; `check` conforms; and each of the eight packages holds its
  `README.md` and no other markdown. Opening a file of `src/AppServices.Logging/` in Claude Code loaded that project's rules.

**`Bennewitz.Ninja.CodeQuality` moves from `2026.4.1224` to `2026.4.1230`,** 2026-12-30, on the maintainer's word of that day. It is an
analyser, so no package changes.
- **Five new rules**, `BNCQ1020` and `BNCQ3009` to `BNCQ3012`, all at their default, and none reports anything here. That they run was
  shown by a dispatch planted in a copy, whose body's task nobody awaits: `BNCQ3011` failed the build on it alone.
- **With it, a comment put right** in `HostEditorEventTests`: a border held after its window closed keeps the controls that were inside
  it, by `Border._borderVisual`, and not, as it said, all it last drew. Measured on Avalonia 12.1.3 and 12.2.2, and again by the
  XamlQuality session, whose Avalonia gotchas hold it now with the other eleven findings of `plans/00010`.

**`Bennewitz.Ninja.XamlQuality` moves from `2026.4.1224` to `2026.4.1230`,** 2026-12-31, on the maintainer's word of that day. The
tests alone reference it, so no package changes.
- **Its new rule, `BNXQ1023`, is adopted,** in `Accessibility/AxamlTooltipOffsetTests`: a tooltip placed above or below its control sets
  its `ToolTip.VerticalOffset`, since the default of 20 can move it over the control. It came of a finding of `plans/00010`. It
  inspects one tooltip in ScopedEditors' markup, a suggestion list's, and reports nothing; with that one's offset taken out it reports
  it. The other rules from `BNXQ1012` on are still not run.

**`plans/00012`, the parts a theme writes in the dialogs, was approved on 2026-12-31** and committed on its own
(JanusMael/Bennewitz.Ninja.AppKit#105). The maintainer chose that day what goes beyond the parts: the three questions scroll and can be
resized, the bar off when it is not needed; they and the two alerts fit their screen; and the other long texts, a prompt, a header or a
title, stay as they are, with `InputDialog`'s size.

**Its step 1, the questions scroll, can be resized and fit their screen,** 2026-12-31:
- **`DialogLayout`** holds it: the body of `ConfirmDialog`, `MessageConfirmDialog` and `UnsavedChangesDialog`, their sizes, and the room on
  the owner's screen, which `AvaloniaDialogService.ShowFittedAsync` gives those three and the two alerts. `ConfirmDialog`'s message is
  selectable text, so it has an id and a tooltip in the tables.
- **`DialogLayoutTests`** hold it, under Semi: every button whole in its window as it opens and dragged as small as it goes, the bar off and
  on, Tab's order, Page Down to the message's end, and each of the five within a screen that has less room than 720.
- **A message is in a panel in its scroll viewer,** by a finding of the step's judge. Without it a 📋 or a ↗ that Tab scrolled into view
  lost the focus, which started over and never reached a question's buttons; Enter then pressed the dialog's default button, which
  confirms or saves; and one half in view lost its first click. Avalonia 12.1.3's text block takes the buttons in its lines out of the
  window and puts them back whenever it is arranged, as a scroll does. The alert of a `DialogMessage` had these faults in
  `2026.4.1210`; the questions, which did not scroll, had none. Each of its three tests fails without the panel for all three dialogs.
- **Measured on Windows too**, by an app that shows no window, since the headless platform's windows have no frame: on a screen 1440 high
  at 100% the room was 1353, the taskbar's 48 and the frame's 39 taken off. A screen at 150% was not at hand. The room is a pixel less
  since the judge: Avalonia rounds a window up to whole pixels, so a height that filled the area exactly could come out a pixel over,
  as on 900 pixels at 175%, and the window was then not moved onto its screen.
- **Left as it is, read in Avalonia's source and not seen**: on macOS and on X11 a window has no frame size until it is shown, so
  Avalonia keeps its content on the screen and not its title bar as well, and a fitted dialog may hang below the working area by as
  much as a title bar. So did every dialog before.
- **On Avalonia 12.2.2 and Semi 12.2.0** AppServices' tests pass as on the pins.

**Its step 2, the parts a theme writes have names, ids and words of the host's,** 2026-12-31:
- **`DialogParts`** names them, by styles built in C# that the scroll viewer or the text box holds itself: `DialogLayout.Scrolled`'s
  for a message, and those of `FatalErrorDialog`, `NonFatalNoticeDialog` and `InputDialog`. The ids are the control's and ScopedEditors'
  roles, and the thirteen keys have ScopedEditors' names and defaults.
- **`ShownWalker`** reads every row of the three tables shown under Semi and under Fluent, and `ShownWalkTests` hold what it meets: 126
  parts under Semi and 120 under Fluent, where the plan counted 90 and 84 before its step 1 gave the three questions a scroll viewer
  each. It opens each menu, flyout and tooltip of the package's, counts a theme's menu and passes it over, and a mathematical symbol
  counts as a symbol. Avalonia's `Fluent` theme is referenced by `AppServices.Tests` for it.
- **Six rules moved, word for word, from `tests/AGENTS.md` to `tests/AppServices.Tests/Dialogs/AGENTS.md`**, since the step's own took the
  first past the 44 KB recorded for it: those on `DialogAccessibilityTests`' ids and its tooltips, on a row of `CommonControls` and of
  `CommonTemplates`, on `DialogColorTests.Colours`, on `ShownWalker`, and on `DialogStringsTests.KeysShown`. The rule on how a dialog
  test presses a key or clicks stays, since the theme button's tests go by it too.
- **What the planted breaks taught:** a bar's `:horizontal` or `:vertical` is an activator as the match of the id is, so either alone lets
  a style's name win over the theme's, and with neither the theme's stays. Semi calls its thumb `thumb` and Fluent gives it no name, so it
  is told by its type.
- **Verified on Windows**: a break planted for each of the thirteen names and ids, and for each place the walk reaches, each turned a
  test red; the five packages packed and validated against `2026.4.1210`, and a key made internal was refused; the whole solution's
  2668 tests, 16 of them skipped as before, the trim baseline and `check`; and AppServices' tests on Avalonia 12.2.2 and Semi 12.2.0,
  where Semi's reveal button is a `ToggleSwitch`, pass as on the pins.
- **Its judge found the walk blind to a swap:** with the names and the ids of two buttons exchanged, each still agreed with the other,
  and every test passed. `ShownWalkTests.Roles` ties each role to its part now, and up for down, a bar for the other and clear for
  reveal each turn it red. The code had none wrong: all eight buttons moved the view as their names say, under both themes.
- **Three things keep what Avalonia gives them**, as they did before. The handles that select text by touch, which come with the focus in
  a text box, have no name and no id. Where Avalonia draws a window's title bar itself, as its Wayland backend does where the server
  leaves it to the app, the title bar's buttons have English names Avalonia's code sets on each, which no style replaces, and no tooltip;
  the headless platform never draws one. And the details box's own bars never show, since the view it is in scrolls for it.

**A button in a dialog's message keeps the focus as the window is resized,** 2026-12-31, a fault of step 1's found after it merged:
- A 📋 or a ↗ that had the focus lost it when the window was made wider, or higher where the message fits, and Enter then confirmed or
  saved. The questions gained the fault with being resizable; the alert of a `DialogMessage` had it in `2026.4.1210`, without the answer.
  The panel of step 1 keeps a scroll from arranging the text, and does nothing for a resize, which does arrange it.
- `DialogMessageContent.KeepTheFocus` gives the button the focus back as it returns to the text, as ScopedEditors' `LinkifiedTextBlock`
  does for its links, which never had the fault. The panel stays: it is what saves a click on a button half in view.
- **Its judge found it too ready to take the focus:** a control that a host's handler gave the focus as the button lost it, or one a
  person went to while the button's line was out of the window, lost it again. No dialog does either by itself. It gives the focus back
  only while nothing has it now.
- Its four tests, for all three dialogs, hold that the button keeps the focus, that the message stays scrolled, that a button pressed by
  the mouse shows no focus, and that a control given the focus meanwhile keeps it. The fix left out, for a path or for a link, the focus
  never shown or always shown, heard above the text, or taken from another control: each planted, and each turned at least one red.
- **Left as it is:** a host's style that follows `:focus-within` on the text or above it, and changes how the text is measured or
  drawn, has Avalonia arrange the text until it stops and warns of a layout cycle, 20 times a drag where 2 would do. It ends with the
  focus on the button. Read, not run: `LinkifiedTextBlock` should do the same.
- **Verified on Windows**: the whole solution's tests, the trim baseline and `check`; and AppServices' tests on Avalonia 12.2.2 and Semi
  12.2.0. Nobody dragged a real window, and no screen reader was listened to.

**`plans/00012` step 3, the release,** on 2026-12-31, which completes the plan.
- **Released.** AppServices `2026.4.1231`, on the maintainer's word of that day: tag `appservices/v2026.4.1231` on `971d616`. Release run
  `53090271679` built, tested (2680 on Linux, 2665 passed and 15 skipped), packed, checked the packs against `packages.push`, logged in
  through trusted publishing, pushed the five ids at 04:48 UTC on 2027-01-01, still 2026-12-31 here, and made the GitHub Release, marked
  Latest, with the five packages. ScopedEditors, last released at `2026.4.1230`, was not.
- **Rehearsed before the tag.** The five packages, packed from `971d616` and validated against `2026.4.1210` with no breaking change, went
  into a new application that shows the fatal-error dialog under Semi on the headless platform: its 16 parts each had a name and an id of
  its own, and with a resolver set each name was the resolver's. The same application on `2026.4.1210` found none of them, as it should.
- **Verified against the feed.** The flat container listed the first ids within 4 minutes of the push and the last within 6, and the
  registration index all five within 8 minutes. Each nuspec names AppKit at `971d616`, and the same application restored all five with
  nuget.org as its only source and no HTTP cache, built, ran, and read the same parts.

**A description's link no longer takes the focus back from a control that was given it,** 2027-01-01, released the same day in ScopedEditors `2027.1.101` (below):
- Where a host's handler gave another control the focus as a link lost it to an arrange of its text, the link took it back. It had been
  so since `LinkifiedTextBlock` first gave a link its focus back, ScopedEditors `2026.4.1230` included. It gives it back now only while
  nothing has the focus, as `DialogMessageContent.KeepTheFocus` does. No host is known to have such a handler.
- Found by running the sample in the gotchas list's entry on controls inline in a text, which has the same fault. The Templates
  session was sent that and three more measurements for the entry the same day, in a text the maintainer approved.
- Two of the three are of our own controls too. What was read and not run above holds: under a host's `:focus-within` style that sets a
  description's foreground or padding, `LinkifiedTextBlock` is arranged 20 times at a resize, where 2 would do, with Avalonia's warning
  of a layout cycle. And with no such style and no focus, a resize that wraps the words of a link anew has its text arranged 11 times,
  with the same warning. A plain Avalonia text with a button whose words wrap does so as well. Both end as they should, and both are
  left as they are. The probes and their output are in `artifacts/inline-probe-20270101`, which git ignores.
- `LinkifiedTextBlockFocusTests.A_control_a_host_gives_the_focus_as_a_link_loses_it_keeps_it` was red under both themes without the fix.
  The links' tests pass on Avalonia 12.2.2 and Semi 12.2.0 too, as on the pins.

**ScopedEditors `2027.1.101`,** 2027-01-01, on the maintainer's word of that day, for the fix above. It changes nothing else in a package.
- **Released.** Tag `scopededitors/v2027.1.101` on `b059ba2`, the first version dated in a January: its month loses its leading zero.
  Release run `53110404462` built, tested (2682 on Linux, 2667 passed and 15 skipped), packed, checked the packs against
  `packages.push`, logged in through trusted publishing, pushed the three ids at 08:05 UTC and made the GitHub Release, marked
  Latest, with the three packages. AppServices, last released at `2026.4.1231`, was not.
- **Rehearsed before the tag.** The three packages, packed from `b059ba2` and validated against `2026.4.1230` with no breaking change,
  went into a new application that loads `Themes/SemiBundle.axaml` and resizes a window whose link has the focus. The link keeps it,
  and where a handler gives it to a button, the button does. The same application on `2026.4.1230` found the link had taken it back.
- **A first rehearsal failed by its own script.** It packed the projects one after the other, each pack building again, and
  AutoVersioning puts the minute of a build in an assembly's version: the theme's asked for a sibling of 01:57 where the package held
  the one of 01:56, and the application could not load it. A release builds the solution once and packs with `--no-build`, so it
  cannot do this.
- **Verified against the feed.** The flat container listed all three ids within 6 minutes of the push, and the registration index
  within 7. Each nuspec names AppKit at `b059ba2`, and the same application restored all three with nuget.org as its only source and
  no HTTP cache, built, ran and found the same.

**The open decisions, settled on 2027-01-01,** the maintainer's choices, one at a time:
- the dialogs are checked in real windows, on the maintainer's PC: done (below);
- the tests hold a flyout class and a data template that is an instance: done (below);
- headless isolation per assembly is off the list (Next, by family);
- an automation id is unique among hidden controls too, so a free-form enum's box has an id of its own: done (below).

**AppServices' dialogs in real windows,** 2027-01-01: what `plans/00012` had left unchecked, on `2026.4.1231` from nuget.org, under
Semi, on Windows at a scale of 200%.
- **Off the screen.** The maintainer asked for that while it ran. An application that shows the dialogs was driven on a desktop of its
  own, which Windows never shows, so neither their screen nor their mouse was used. Seven dialogs were read: a plain confirmation, a
  destructive one with 30 paths and one with two, the unsaved changes question, an error alert, the input and the fatal error.
- **Every one is right in what it was checked for.** Each opens inside the screen's working area. To UI Automation, which a screen reader
  reads, each button, link, box and part of a scroll bar has a name and an id, and no id is there twice. The wheel and a press of a
  scroll bar's page buttons scroll a long message, and a short one has no bar. Made wider, narrower, shorter and higher, step by step as
  a drag is, each dialog that resizes stops at its least size with its buttons whole, and a 📋 that has the focus keeps it. Avalonia
  wrote no warning.
- **Two things it showed:** the input opened with nothing focused, and in the alerts and the fatal error the buttons came before the
  message. Both are done (below).
- **Not checked:** a mouse's own drag, since the sizes were set through Windows between the messages a drag sends, and a screen reader
  that speaks. The sources are in `artifacts/real-window-20270101`, which git ignores.

**A flyout and a data template instance pass the tests' tables no more,** 2027-01-01, in tests alone. It was the last of the three caveats
of `plans/00006` step 5's judge.
- A flyout is no `Control`, so a flyout class the Avalonia package declared was missed by the table of controls. It is asked for now, by
  `DialogAccessibilityTests.Every_control_and_flyout_class_the_package_declares_is_in_the_table`, renamed for it.
- A flyout or a data template made where it is used, as a static `FuncDataTemplate`, is no class a table could ask for. So the package may
  make neither but of a class of its own: `AssemblyQualityTests.BNAQ1010_no_flyout_and_no_data_template_is_made_but_of_a_class_of_the_package_s`,
  read from its IL as ScopedEditors' sweep is. The package makes neither, so the rule is run over `FlyoutAndTemplateCanary` too.
- **Seen red:** the two guards with a flyout class, a `new Flyout()` and a static `FuncDataTemplate` planted in the package, which the
  sweep reported each at its line; and the canary's test with the rule no longer matching a class derived from `FlyoutBase`.

**A free-form enum's box has an automation id of its own,** `<path>#free-form`, 2027-01-01, by the maintainer's choice of that day. It is
not released.
- An enum's row holds a combo box and an auto-complete box and shows one of them, and both had the path. `plans/00010` counted what a
  window shows, by their word of 2026-12-07, and was to be looked at again at the end of the backlog. Each id is now one among all a row
  holds.
- **It breaks a UI test that finds that box by the path,** or a part in it: the box a person types in is `<path>#free-form#text`, where
  it was `<path>#text`, and its list `<path>#free-form#suggestion-list`. `docs/scopededitors.md` says so under "Upgrading from
  2027.1.101". The choice was put with `#text` as an example, which that inner box has already, so the id says `#free-form`. The combo box
  keeps the path, and the ▾ beside the box `<path>#suggestions`.
- **The walks count what a view hides,** `Walk.Hidden`, in `WalkTests.Each_control_has_an_id_no_other_in_its_view_has`, over every view
  under both themes. With the old id planted it was red for the row of a strict enum too, whose second box is never shown, and 31 tests
  were red in all.
- **Verified on Windows**: 2685 tests, 2669 passed and 16 skipped; the trim baseline and `check`. On Avalonia 12.2.2 and Semi 12.2.0 the
  family's tests have the 11 red they had before it, of 1486.

**The dialogs say what they have to say before their buttons, and the input opens ready to type in,** 2027-01-01, by the maintainer's
choice of that day, of fixing the input alone, both, or neither. It is not released.
- **The input dialog** gives its box the focus as it opens. Avalonia gives nothing the focus as a window opens (12.1.3, `Window.cs`), so
  what a person typed went nowhere.
- **The two alerts, `FatalErrorDialog` and `NonFatalNoticeDialog`** are laid out in rows, as the questions are, and no longer in a dock
  panel, whose buttons have to be added before what fills it. So Tab and a screen reader meet the message or the details first. `plans/00012`
  measured that of `MessageAlertDialog` and left it. Nothing moved: every text, button, box and view of the four is where it was, under Semi
  and Fluent, with three lengths of message and in four sizes.
- **Enter and Escape close an alert,** whose OK comes after every 📋 in its message now. Before, Enter did only while OK had the
  focus, and Escape never. A 📋 or a ↗ that has the focus still takes Enter itself.
- **The walks of shown windows met Avalonia's handles that select text by touch,** which come with the focus of a text box and have no name
  and no id. They are counted and passed over, and none is shown as the input opens.
- **Left as it was:** in the fatal error and the notice Tab reaches Close before Copy, which stands to its left.
- **Seen red:** against the dialogs as released, 16 tests: each alert, error and notice for its order, the two keys, the input's focus, and
  a 📋 that Tab reached one press later. With the two keys taken from the alert of a `DialogMessage` alone, the 4 that press them.
- **Seen in real windows,** off the screen, under Semi at a scale of 200%, beside `2026.4.1231`: what was typed as the input opened was its
  answer; Enter and Escape closed the alert as it opened and from its text, where the released one stayed open; and UI Automation lists the
  message's buttons or the details before OK, Close and Copy.
- **Verified on Windows**: 2722 tests, 2706 passed and 16 skipped; the trim baseline and `check`; and AppServices' tests on Avalonia
  12.2.2 and Semi 12.2.0, which pass as on the pins.

**Next, in order:**
1. **`plans/00006`, a theme switch for every Avalonia app, was approved on 2026-12-02** and committed on
   its own (JanusMael/Bennewitz.Ninja.AppKit#64). It was revised to build on `plans/00007` to `plans/00009`,
   and put to the maintainer through a step back. Its steps 2 to 8 are above: step 7 released AppServices
   `2026.4.1203` on his word of 2026-12-03, and step 8 told DiffView and the XamlQuality session, each in a text
   he approved. His choices of 2026-12-02 are recorded in it:
   - ScopedEditors' fixes, sweeps and release are a plan of their own (Drift from `plans/00007`);
   - the switch's words are `DialogStrings` keys (Drift from `plans/00008`), and the button is named by its
     action, "Switch to dark theme";
   - the package puts its template in the application itself, as it merges its colours;
   - `AppServices.Tests` opts into Avalonia's private APIs, so that a test can change the headless
     platform's colours.

   By his choice of 2026-12-03, ScopedEditors' plan started once step 6 had merged, designed against CodeQuality
   `2026.4.1203`, so that ScopedEditors' public converters change once. That plan, `plans/00010`, holds
   ScopedEditors to all twelve rules of the root `AGENTS.md`'s "Common controls", breaking what it must. **It was
   approved on 2026-12-11, at its fourteenth draft,** and committed on its own (JanusMael/Bennewitz.Ninja.AppKit#79),
   its status line holding the maintainer's choices of 2026-12-02 to 2026-12-10. Until then each request for approval
   brought another review first, and each review's findings made the next draft:
   - Draft 11's review left three questions. The first was answered on 2026-12-08, "Leave the host's value alone":
     in an editor a host's template shows in a row, no style of the package's reaches a part, and the editor's wrapper
     gives a part a name, a tooltip, an id and words only where nothing has set them, so a value a theme's template
     writes, as a scroll bar's parts', stays the theme's, and a host's control theme stays the host's; the package's
     own rows and controls keep their styles. The other two were answered on 2026-12-10: a button in a Fluent text
     box is Fluent's clear or reveal button only when it holds, by reference, the control theme Fluent gives that
     button; and the ids of a host's parts, numbered by their owners' places where nothing above them has one, move
     as the items before them come and go, added, removed or scrolled out, which the plan states as a limit, a host
     keeping them stable by giving its own controls ids.
   - Draft 12's review left three more, answered on 2026-12-10. The reading by Fluent's control theme stays, and a
     host's own button that holds that theme, Fluent's reused or one the host declares under its key, is read as
     Fluent's, taking Fluent's words wherever it sets none of its own. This record said on 2026-12-10 that the package
     never gives a host's button Fluent's words, which was wrong. A host's own copy of the wrapper that marks itself a
     row through a public attached property, `PropertyEditorWrapper.IsRow`, is covered as an editor a host's template
     shows in a row is. And the wrapper's helper, in place of `AccessibilityNames.axaml`'s styles, gives the six names
     that file gives a theme's parts wherever they are, only where nothing has set them.
   - Draft 13's review found six objections, each verified against the sources and settled in draft 14. The largest:
     neither theme file takes an `x:Class`, which would take away the `Build:` method through which a host's own
     include of the file builds it, so the root of each names an internal `Styles` of the package's own, which steps 3
     and 6 measure first.

   XamlX's source, in `reference/` since 2026-12-11 (above), reads as the plan expects on each path an internal root
   takes:
   - the package's own build resolves an internal type of its own, refusing only a nested private one
     (`CecilAssembly.cs` 66-78), and builds it through a public constructor, the only kind it picks (`TypeSystem.cs`
     496-517);
   - a file with no `x:Class` gets a `Build:` method that returns its root's type, public, as every file is unless an
     `x:ClassModifier` says otherwise, on the public class `CompiledAvaloniaXaml.!AvaloniaResources`
     (`XamlImperativeCompiler.cs` 47-54; Avalonia's `XamlCompilerTaskExecutor.cs` 283-290, 319-335, 367-373 and
     394-398);
   - a host's compiled include finds that method by its name and its visibility, checks only that the include's
     `Loaded` type, `IStyle`, is assignable from what it returns, and emits a call to it, whose result the adder of
     `Application.Styles` takes with no cast and no local of its type, so the host's code names the internal type in
     the signature of the method it calls (Avalonia's `StyleInclude.cs` 53 and `XamlIncludeGroupTransformer.cs` 36-37,
     112-116 and 148-166; `ValueWithManipulationsEmitter.cs` 16-24, `ResolvePropertyValueAddersTransformer.cs` 18-21
     and 74-85, `PropertyAssignmentEmitter.cs` 48-53 and 94-97, `ILEmitContext.cs` 70-91 and `ILEmitHelpers.cs`
     116-118);
   - a run-time include goes through the loader in the package's own assembly, which holds an entry for every public
     file with a `Build:` method and returns the object it builds (Avalonia's `StyleInclude.cs` 61,
     `AvaloniaXamlLoader.cs` 79-87 and `XamlCompilerTaskExecutor.cs` 583-625).

   Whether the runtime accepts a call whose signature names a type the caller cannot see is the runtime's, which these
   sources do not hold: step 3 measured that it does, before its code, and step 6 measures its own root first, as the
   plan says. Its steps run in order, each in a change of its own with a judge: step 1 ended with this record, steps 2,
   the words, 3, `Themes/Editors.axaml` with the bundle including it, 4, the palette, and 5, the templates, are
   recorded above, and so is step 6, the controls, in its five parts: 6a, the links, 6b, the JSON block and the item
   that copies a value, 6c, the row's own parts, 6d, the parts a theme writes in them, and 6e, the wrapper's helper.
   What Avalonia 12.2.1 and Semi 12.1.0.2 broke is recorded there too, and so are step 7, the log lines, step 8, the
   tables, the sweeps and the walks, step 9, the README, and steps 10 and 11, the release and the messages.
   The pins stay where they are, by the maintainer's word of 2026-12-16, and the tests run on the newest versions too
   before each release. His choices of 2026-12-04:
   - `EnvVarNameToBrushConverter` recolours in place the one brush it hands out, so that a name it converted follows
     a change of theme. A binding runs its converter again only when the value it reads changes, never when a
     property of the converter's changes (Avalonia 12.1.3, `BindingExpression.cs`), and a brush changed in place
     reaches every element holding it, as `BrushHelper`'s shared brushes did until step 5.
   - A Templates sync that brings CodeQuality `2026.4.1203` need not wait for the plan: it was to suppress the seven
     findings in `ScopedEditors.AvaloniaUI` where each was, with its reason, and the plan to remove each suppression
     with what it suppressed. None came before step 5 took out what all seven reported, so the sync of
     2026-12-30 had none of them to suppress.

   On 2026-12-04 the XamlQuality session was sent two findings of the plan's measurement of Semi 12.1.0, in a text
   the maintainer approved: a style replaces a value a control template sets only when its selector has an
   activator, and the interactive parts Semi's templates write have no name, tooltip or id of their own. The text
   asked for no reply. The session reported the same day that both landed as measured, in
   JanusMael/Bennewitz.Ninja.Inspections#180: the entry on template bindings now says that a value a template writes
   itself is held at `Template`, so a style needs an activator to replace it, and a new entry lists the interactive
   parts Semi's templates leave unnamed, the scroll bar the exception. It found no new rule to propose, and its
   report asks nothing.

   Three of the step 5 judge's caveats go beyond the plan. By his choice of 2026-12-03 all three are to be done,
   each in a change of its own after the release, and `plans/00010` holds ScopedEditors' sweeps to the same. The
   first, a canary for the theme sweep, is done (above). The maintainer chose on 2026-12-30 to do the walks next, which
   were `plans/00012` (above), and on 2027-01-01 the tables. All three are done:
   - walks that read context menus, flyouts, a tooltip that is a control, a control template's parts and the
     controls inside a template's content, for words and for names, tooltips and ids. By his choice of 2026-12-03,
     for both families, a part a theme's template writes is held as fully as the package's own: the package gives
     each it can reach a tooltip, an id and words as well as a name, through styles, as under Semi a text box's
     clear and reveal buttons. A value a theme's template sets itself, as the English names inside Semi's scroll
     bar, is replaced by a style whose selector has an activator (measured on 2026-12-03 under Semi 12.1.0), so in
     the package's own controls it is no limit: the scroll bar's parts take a name and an id and no tooltip, as
     `plans/00010` gives ScopedEditors' own. ScopedEditors' `Walker`, of step 8, and AppServices' `ShownWalker` reach all
     of these, and count a mathematical symbol as one: done;
   - tables that hold a flyout class, which is no `Control`, and a data template that is an instance rather than a
     class, such as a static `FuncDataTemplate`: done (above).
2. **The family moves to .NET 11 alone, and AppKit after everything that uses it.** Templates' `plans/00016`, which
   the maintainer approved on 2026-12-16, gives every project one target, `net11.0`, and never two; whatever uses a
   library moves before it. DiffView moved on 2026-12-25 (JanusMael/Bennewitz.Ninja.DiffView#76, `882f3b6`), so AppKit
   stays on `net10.0` until ClaudeForge has moved and, as the Templates session says, AgentForge, and then moves on the
   maintainer's word; ScopedEditors `2026.4.1230` went out on `net10.0` first. Tried on 2026-12-23 in a
   throwaway copy, on Windows with SDK 11.0.101: with `Directory.Build.props`' target, `global.json`'s SDK and
   `Microsoft.AspNetCore.Mvc.Testing` at 11.0.1, and nothing else changed, 0 warnings, the tests, the trim baseline,
   the native AOT probe and the pack are as on .NET 10, and Templates' `repo-conventions.cs` of 2026-12-16 conforms;
   the sync (above) brought a later one here, which takes either. Linux and macOS were not tried. One thing
   behaves otherwise: where a `BackgroundService` fails under `AppMain.RunHostAsync`, the app exits 0 with no report
   on .NET 10, and 1 with the fatal report on 11, which is worth a line in AppServices' README once it moves. The
   Templates session was told this the same day, in a text the maintainer approved.
3. **A release of each family waits for the maintainer's word:** AppServices' for the dialogs, and ScopedEditors' for the
   free-form enum's id, which breaks a UI test that finds that box by the path (both above).

## Drift from `plans/00002`

- **"Never shown twice" is one dialog for each failure.** A failure is offered its dialog at its
  first occurrence, or, when another dialog is open then, at its first repeat after that dialog
  closes: as the maintainer's choice of 2026-11-11 put it, a different exception still gets its
  dialog, one at a time. A dialog that fails to show counts as offered, so a dialog that cannot open
  is not tried, and its failure logged, again on every repeat.
- **Avalonia's second report of a UI-thread exception is not reported again.** The plan did not know
  of it. By the maintainer's choice of 2026-11-11, `UiThreadExceptions` remembers, weakly, each
  exception it handles and what an aggregate among them flattens to; the filter `EntryPointOptions()`
  passes on calls that second report benign, and its callback skips it. An exception another handler
  dealt with first is left alone, its second report included. One case still reaches stderr: an empty
  `AggregateException` thrown on the UI thread flattens to nothing, and the entry point's rule calls
  that not benign before any filter runs.
- **The throw site is the first line of the exception's stack trace, as text.** The plan does not say
  how a repeat's throw site is read. `TargetSite` and `StackFrame.GetMethod` need metadata a trimmed
  app may not keep, and the trim analyser fails the build on them.
- **What the plan leaves open, settled here:** a repeat's count line is logged at Error, as the
  failure it counts; a benign exception is logged at Debug every time, since the repeat rule governs
  what is reported; the handler logs a filter's throw at Warning beside the Error line, and not again
  for a repeat; a dialog that fails to show is logged at Error. On stderr, a filter's throw follows the
  exception's own report as `warning: <app>: the IsBenignException filter threw`.

## Drift from `plans/00003`

- **A repeat's count line begins "An exception repeated"**, where `2026.4.1112`'s began "A UI-thread
  exception repeated": a failure may now come either way. The plan does not say what the line reads;
  the upgrading note does.
- **More tests changed than the plan names.** Besides `False_installs_nothing` and the last assertion
  of `An_exception_another_handler_already_handled_is_left_alone`, two tests in
  `AvaloniaDiagnosticsEntryPointTests` pinned `2026.4.1112`'s Warning: each asserts Error now, a twin
  asserts Warning with the switch off, and the table's theory runs every row both ways.
- **Every row is raised for real, both ways**, where the plan asks for one: each is abandoned in a task
  and collected inside one `Session.Dispatch` inside an `AppMain` run, with the switch on and off. The
  second-report tests collect and run the dispatcher's jobs inside the dispatch as well, so that a
  dialog posted in error would be requested and seen.
- **What the plan leaves open, settled here:** before `ConfigureLogging` has run, the switch reads its
  default, on, though nothing can be shown before `InstallAvaloniaHooks()`; the Error line carries the
  exception as the runtime raised it, wrapped, and the dialog the failure; a filter's throw is logged
  at Warning beside it, as on the UI thread; a dialog that cannot be posted is logged at Error; a
  dialog posted for a failure that has been offered one since opens nothing; and the cancellation
  rule asks the host's filter nothing about a cancellation and lives in `EntryPointOptions()`' filter,
  in neither copy of `BenignExceptionRule`.
- **`bbavalonia`'s smoke line came in JanusMael/Bennewitz.Ninja.Templates#95**, where the plan's
  "What exists" has #94: both merged on 2026-11-12, and Templates has released neither.
- **The 120 s smoke hang in the plan's "What exists" was most likely not the dialog.** `bbavalonia`
  ends a smoke run by posting `desktop.Shutdown(0)` from an `Opened` handler that `App` subscribes
  after the window is built, and an explicit shutdown ends a run whatever windows are open; the
  `FatalErrorDialog` is modeless, so it never stops that shutdown from running. A throw from the
  window's own handler most likely ended the event before `App`'s ran (read in
  JanusMael/Bennewitz.Ninja.Templates#97's `App.axaml.cs`, not measured). Templates' canary of
  2026-11-13, an unobserved exception with the switch forced on, exited 0 in 3 s.
  `docs/appservices.md` said an open dialog keeps a smoke run alive; it now says which runs one holds
  open.

## Drift from `plans/00004`

- **More is tested than the plan names.** Every row of the shared table runs with
  `ShowUnobservedTaskExceptions` on and off, which decision 2's "whatever it says" asks for. A test
  proves the second round of collection: an object whose finalizer abandons a faulted task, found
  only by that round, and both one round and the request's three steps turn it red. The count is
  shown to run from before `ConfigureLogging` as well as before `InstallAvaloniaHooks()`.
- **The switch subscribes the UI-thread handler too, handling nothing, so that decision 2 holds under
  a smoke run's switches.**
  - **The gap.** With `HandleUiThreadExceptions` and `ShowUnobservedTaskExceptions` both off, nothing
    else remembers what the dispatcher reported. So the second report of an exception an app's own
    handler dealt with was counted, and failed the run. An independent judge of the first commit found
    it, on 2026-11-16.
  - **Now.** `InstallAvaloniaHooks()` installs nothing only with all three switches off.
  - **Guarded.** The second-report test runs every row with the package's handler and with an app's
    own handler under a smoke run's switches; with the subscription reverted, the 8 rows whose
    unobserved verdict is not benign fail.
- **That nothing is hooked with the switch off is shown in process, not by the probe.** The handler
  reads the switch itself, so the probe's run with it off would exit 0 either way. The Warning test
  with the switch off shows it: a hook installed with the switch off turns it red.
- **That the handler is subscribed once is guarded by its code alone.** No test can see a lifetime's
  subscribers without reading Avalonia's private field, and a second subscription would change only
  the pause: the second call finds the code already 1.
- **What the plan leaves open, settled here:**
  - the handler reads the switch itself as well, so a call with it off changes nothing;
  - the count's line is logged at Error, with the count as `UnobservedCount`, and nothing is logged
    when the app's own code is kept;
  - the Warning names the lifetime's type, or `none`;
  - the tests and the probe abandon a task faulted through a `TaskCompletionSource`, never run, so
    that no pool thread still holds it when the handler's collection comes.
- **The probe takes its switches as arguments**, `fail`, `drop` and `collect`, and times the handler
  between two `Exit` handlers of its own, subscribed before `InstallAvaloniaHooks()` and after it.
- **CI's order hung the first run** (2026-11-16, run `43912835872`), where the local order passed:
  - **What blocked.** The second-report test blocked on `Session.Dispatch` right after an async
    headless test.
  - **Why.** Avalonia 12.1.3's headless session completes a dispatch's task on its own consumer
    thread, without `RunContinuationsAsynchronously`, so that test ran on the session's thread and
    waited for a dispatch only that thread could run.
  - **How it was found.** In a worktree at the Windows runner's path, where xUnit orders the tests as
    CI does, read with `dotnet-stack`.
  - **The fix.**
    - The two tests that need the UI thread await `AppMain.RunHostAsync` now.
    - The class suppresses the native fatal dialog.
    - Both run helpers fail when the work threw.
  - **Recorded.** `tests/AGENTS.md` has both rules, and the finding went to the XamlQuality session for
    `docs/avalonia-gotchas.md`.
  - **Proved.** In the same order AppServices' tests then passed, none failing: 439 at that fix, and
    455 with the change above.

## Drift from `plans/00005`

- **The `BNXQ1011` count is pinned exactly, at 12.** Decision 2 pins it "as the BNXQ1002 test pins its
  twelve", but that test asserts at least ten, with twelve in its comment. Pinned exactly, a new input
  control raises it, as the decision asks.
- **`Skipped` is asserted before the count.** A control the rule skips is not counted as inspected:
  with a tooltip removed and a style's setter planted, `Inspected` fell to 11, and the count's message
  called it a control the scan stopped seeing. Asserted first, the skipped control is named.
- **What the plan leaves open, settled here:**
  - the converter is `FirstNonBlankConverter`, public beside the package's other converters: a
    `MultiBinding` lists `Description` and then `DisplayName`, and a description that is empty or white
    space counts as none;
  - `BNXQ1011` runs as Templates runs it, without the four element names the naming and id tests add;
    none occurs in this markup;
  - the four keys read "Pick the path instead of typing it", "Remove this item from the list", "Type an
    item to add to the list" and "Add the typed item to the list";
  - the four fixed controls do not set `ShowOnDisabled`, which decision 3 asks of the value inputs
    alone, so on a locked row, where they are disabled, their tips do not show;
  - the rendered rows take a blank description as well as a missing one, and assert that a locked
    row's input is disabled, so `ShowOnDisabled` is read where it matters;
  - in the two dialogs, Copy's and the details box's tooltips are each control's help text, kept as
    one string, and Close's, which has no help text, reads "Close this window";
  - the dialogs' tooltip check is a test of its own for each dialog, beside the naming test, so a
    missing tooltip and a missing name fail apart; it asserts the walker's count first, and takes a
    tooltip that is not a string as one.
- **`tests/AGENTS.md`'s ScopedEditors section** also said its project references all of `src/`; it
  names the family's three projects now.

## Drift from `plans/00006`

- **What the service does beyond the plan.** Step 2 settled three things the plan left open, each in the
  service's doc comments and held by a test of its own:
  - a mode that is none of the three is refused with `ArgumentOutOfRangeException`, by the constructor and by
    `Mode`, and changes nothing;
  - a disposed service refuses a mode and a toggle with `ObjectDisposedException`, and the theme it requested
    stays requested;
  - setting `Mode` requests its variant again even when the mode is unchanged, raising nothing for `Mode`, so
    a toggle still switches the theme after a host requested one itself, the Limit that leaves `Mode` stale.
- **`HeadlessTestApp` exposes the headless platform's options**, as `PlatformOptions`, so that the popup test
  can open its popups in top levels of their own, as a desktop does, and restore the option after it.
  `tests/AGENTS.md` holds the rule.
- **What the template does beyond the plan.** Step 3 settled two things the plan left open, each in the doc
  comments:
  - the template matches the three modes alone, so any other value finds no template in it, and `Names` gives
    a mode that is none of the three its own text, held by a test of its own;
  - a refused mode adds no template, as it requests no theme, held by a line of the refused-mode test.
- **What the button does beyond the plan.** Step 4 settled seven things the plan left open, each in the doc
  comments:
  - it reads its service's `Next` when it is given the service, attached or not, so a button not yet shown has
    its content and its name, and it listens only once attached, held by the listening test;
  - its peer names it by the mode its content shows rather than by reading `Next` again, so its name and its
    label never disagree; while it is attached the two are one, and detached its name keeps the theme it
    shows, held by a line of the listening test;
  - it looks for a template again each time what it shows changes, as well as each time it is attached, so a
    host's template for one mode alone shows that mode and the defaults the other, held by a test of its own;
  - a content template the host gives it, on the instance or through a style, is left alone, as a host's name,
    tooltip and id are, held by a test of its own;
  - it follows a change its service raises for every property at once, under no name or an empty one, as
    `INotifyPropertyChanged` allows, held by a test of its own;
  - a label the host names it by wins as a name does, as Avalonia names any control, held by a line of the
    test of the host's name;
  - without a service it shows nothing, and a click throws nothing, held by a test of its own.
- **The rows of `src/AGENTS.md` and `tests/AGENTS.md` for what steps 2 to 5 add changed with them**, and with
  step 5 the root `AGENTS.md`'s invariants for names, strings and the IL sweeps, ahead of step 6, which does the
  rest with `docs/appservices.md`: the types each package ships, the `Theming/` folder and the strings' tests,
  the rules for Avalonia's private APIs and for the overlay option, and step 5's guards and tables.
- **The strings walk reads the table of templates too**, beyond decision 9, by the maintainer's choice of
  2026-12-03: the content each template builds for each of its sample values shows no word but the host's, so a
  template the package adds is walked for its words the day it is added, as its root's name is. Held by
  `DialogStringsTests.Every_string_a_template_shows_for_each_of_its_sample_values_is_the_host_s`, red with a word
  the resolver does not give planted in `ThemeModeTemplate`'s label.
- **A test of step 6 wires a menu item to the service.** The plan's Scope has `docs/appservices.md` show a
  menu item built and wired as a test of step 3 or 4 builds and wires it, and step 3's tests built a menu item
  showing a mode but wired none to the service. So step 6 adds
  `ThemeModeTemplateTests.A_menu_item_wired_to_the_service_shows_the_theme_a_click_switches_to_and_a_click_toggles`,
  which wires one as the docs show it, red with each of five breaks planted alone.
- **The switch takes the theme from a handler, not a command.** Step 3 bound the switch's `Command` to `Toggle`, as
  its record says, and step 6's docs showed it so. A drag of its knob turns the switch on or off without a click, so
  the command never ran and the switch showed the theme not in effect, which step 6's judge found. The docs and
  step 3's test now wire it through a handler of `IsCheckedChanged` that toggles the theme whenever the switch no
  longer shows it, and the test drags the knob each way and taps it.

## Drift from `plans/00007`

- **A button has a template on the headless platform with no theme loaded.** The plan's "What exists"
  says a test's button has none. Avalonia 12.1.3 gives every `ContentControl`, a window and a button
  among them, a default template holding a `PART_ContentPresenter` (`ContentControl.cs`, 47 to 63).
  So a shown window puts its content in the visual tree, and a button's `IsDefault` and `IsCancel`
  hear Enter and Escape on it with no theme. A text box has no template and still takes focus and typed
  text (measured 2026-11-19). Step 2's tests run on `HeadlessTestApp` as it is, and `Semi.Avalonia`
  joins the test project with step 3, which measures under it.
- **Measured first, as step 2 asks.** On the headless platform, a dialog shown with `ShowDialog` over a
  shown window is listed among that window's `OwnedWindows` and reports `IsDialog` while it is open, and
  the task `ShowDialog` returns completes as it closes. So the owner seam does not take the show step,
  and every method is driven end to end. Enter on such a dialog presses its default button, never the
  owner's, though the owner's had focus.
- **"No window built" is tested as no window opened.** A class handler on `Window.WindowOpenedEvent`
  sees every window shown. Nothing a test can read sees a window constructed and never shown, short of
  replacing the windowing platform.
- **The input box answers Enter twice.** With focus in the box, Enter runs the box's own handler, which
  takes the trimmed text and closes the window, and then the OK button's default, which does the same.
  So a break planted in the box's Enter branch survives, and one in OK's handler fails the Enter test
  too. Escape runs the box's branch and then the cancel button, which closes with no answer: only a
  break that gives Escape an answer is seen. Step 2 moves code without changing it, so both branches
  stay.
- **The seam's default is guarded by its code alone where it reads the running application.**
  `DesktopMainWindow`, which takes the application, is tested with one that was never set up. The
  headless application's lifetime cannot be set once it is set up, and `AvaloniaLocator`, which would
  swap the application, is Avalonia's private API. So a planted default that finds nothing survives.
- **What the plan leaves open, settled here:**
  - the seam is `FindOwner`, a `Func<Window?>` on each service, named as `UiThreadExceptions.OpenDialog`
    is; the pickers and the Save Changes factory ask it too, since they read the same main window
    before;
  - `icon ?? DialogAppIcon` stays in the service, and each class takes the icon it shows;
  - each class exposes the controls a test drives as internal properties, and its answer as `Result`;
  - the two helper classes are internal and static, their bodies unchanged;
  - the tests press a button through its automation peer's invoke, as UI Automation presses it.
- **The 📋 and ↗ have a transparent fill, where decision 5 says no background.** On the headless
  platform the mouse finds only what paints a fill. Text takes no pointer and neither does a null fill,
  so neither today's text glyph nor a button with no fill takes a click there; on a screen a null fill
  takes the pointer only where the glyph is drawn. A transparent fill takes it over the whole button and
  paints nothing (measured 2026-11-19).
- **The window's styles clear a theme's fills to transparent, not to null.** Cleared to null, a glyph
  pointed at no longer takes the pointer, so the press that follows never reaches it: planted, that
  turned every click red.
- **Tab reaches a glyph with nothing set.** A text block's tab navigation is `Continue` by default and
  its inline controls are its visual children, so Tab goes from the block, a tab stop of its own as
  before, to each glyph in its line, under Semi and with no theme (measured). The step's "where its text
  block's tab navigation is otherwise set" did not arise.
- **"No taller than its line" is read against a line of the same text block that holds no glyph.** A
  line grows to hold what is in it, so a glyph is never taller than its own. Under Semi on the headless
  platform a glyph is 14 high and a line of text 15.3; a line that holds glyphs is 18.1, the same as one
  that holds today's text glyphs (measured).
- **"The click selects no text" is tested with two clicks.** One click never selects text, and on the
  headless platform a drag across text selects nothing either, since text takes no pointer. With a
  glyph's press let through to its text block, planted, two clicks select the glyph's own U+FFFC.
- **The glyph is drawn at the text's weight**, which the plan does not name: Semi draws a button's label
  at 600, and the text glyph took the text's. A test holds it.
- **What the plan leaves open for step 3, settled here:**
  - the ids are `DialogAutomationIds`' constants, numbered by one `Sequence` for each message;
  - the new tooltips are `DialogTips`' constants until `plans/00008` step 2 routes them through
    `DialogStrings`;
  - the input box is named through `AutomationProperties.Name`;
  - the opener is a static `DialogMessageContent.OpenLink` with `ResetForTests`, as
    `UiThreadExceptions.OpenDialog` is, and its default, the platform shell, is guarded by its code
    alone, since a test that ran it would open a browser;
  - the message renderer adds the fill styles to the window it renders into, so no window that shows a
    message lacks them;
  - the walker still walks each window unshown, and the table of windows is `DialogWindows`, which
    `plans/00008`'s marker walk reads.
- **The transparent fill comes from the dictionary's type**, as `DialogColors.NoFill`, since step 4.
  Step 3 read `Brushes.Transparent` in a glyph's fill and in the styles, which decision 8's sweep forbids
  outside that type.
- **A destructive button's label is painted pointed at and pressed, beside its fill.** Decision 6 names
  the presenter's fill. Fluent's button paints its presenter's label as well in both states (its
  `Button.xaml`, 48 and 58), dark on the destructive red. `AppServices.Tests` references no Fluent, so a
  test adds a style that paints a button's label as Fluent's does; with the label's setter removed, that
  test alone turned red, since Semi leaves the label alone.
- **That a destructive button's colours follow a change of theme is shown with a host's colours.** The
  package gives its four keys one value in both themes, so a fill read once, never followed, passes every
  test of the package's own values. A host's colours differ between the themes for every key, and a fill
  read once turned that test red.
- **`docs/appservices.md` changed with step 4, ahead of step 6.** The root `AGENTS.md` gives a breaking
  change its line in the family's README in the commit that makes it, so "Dialog colours" and "Upgrading
  from 2026.4.1116" came with the keys' rename; step 6 adds what is left.
- **More is tested than the plan names:** a press by Space as well as the mouse; each window under a theme
  variant that inherits neither Light nor Dark, which decision 6 gives the Default dictionary for; and
  every window that reads no key merging nothing, the internal ones among them.
- **What the plan leaves open for step 4, settled here:**
  - the dictionary is `DialogColors`, internal and sealed, a `ResourceDictionary` holding the keys as
    constants, the helper `Brush` and `NoFill`; its brushes are immutable;
  - the helper merges on its first call in an application, so the first window that reads a key merges,
    while it is built; with no application it merges nothing;
  - a destructive button carries the class `dialog-destructive`, which its window's two styles select;
  - the stand-in windows and the thresholds are the tests' constants, and the contrast is WCAG 2's.
- **Step 5 waits for an IL reader in AssemblyQuality**, by the maintainer's choice of 2026-11-19. Decision 8
  reads the sweeps from the package's IL, and AssemblyQuality had no IL reader. His words, of
  AssemblyQuality: "we should make that have an IL reader if it does not already have one", and "I would
  like to include the most feature rich, rather than the lightest in that case". He chose
  ICSharpCode.Decompiler, over Mono.Cecil and dnlib, and the Inspections session, which keeps
  AssemblyQuality, to plan it there for his approval, with step 5's four cases as its first consumer:
  windows, colours, lookups and keys. Step 5 raises the pin and builds the sweeps on it once it is released,
  and `plans/00008` step 2 came first.
- **The reader is Inspections' `plans/00011`**, approved there and merged as
  JanusMael/Bennewitz.Ninja.Inspections#151 on 2026-11-23. It gives AssemblyQuality two rules on
  ICSharpCode.Decompiler 11.2.0.10050: `BNAQ1010`, uses confined to named types or methods, and
  `BNAQ1011`, keys passed to a marked helper, each with a reading through which a consumer asserts its
  positive controls. Decision 8's keys are followed through an attribute the code carries, by the
  maintainer's decision of 2026-11-19 there, which decision 8 does not name: step 5 declares
  `Bennewitz.Ninja.ResourceKeyAttribute` internal in the Avalonia project, and marks `DialogColors.Brush`'s
  key with `[ResourceKey(typeof(DialogColors))]`. A literal equal to a key's value reads as the key, so
  that one defect cannot be planted.
- **Step 6 came before step 5**, which waits for the reader. Step 5 writes `src/AGENTS.md`'s rule for
  windows with its sweeps.
- **The root `AGENTS.md` holds the colours as an invariant too.** The plan names its row on names,
  tooltips and ids alone; the colours' row stands beside the strings', which `plans/00008` names.
- **Package validation against `2026.4.1116` reports one break, not none**: `CP0002` for
  `FatalErrorDialog.DefaultMessage`, which `plans/00008` removes by its decision 8 as approved, in the same
  release. The commit that removed it is marked `!`, as is the one that stopped reading the old keys.
- **A key declared in one dictionary only is `DialogColorTests`' to catch, not a sweep's.** Decision 8 lists
  it among what the sweeps hold, but the three theme dictionaries are built at run time from one table,
  which the IL does not show key by key. Planted, it turned the dictionary's test red, and the sweeps stayed
  green.
- **The lookups are confined to `DialogColors.Brush` by place**, as decision 8 reads, not by
  AssemblyQuality's `KeyParameter`, which would allow a lookup anywhere whose key traces to the marked
  parameter; `BNAQ1011` follows the keys.
- **Decision 8's names, as Avalonia 12.1.3 has them.** `TryGetResource` is both `IResourceNode`'s, which a
  control, a style and the application each implement, and an extension method of `ResourceNodeExtensions`,
  so the sweep names both. `KnownColors` is internal to Avalonia, reached by its name. The sweep counts a
  `default(Color)` as a construction, an `initobj`, which decision 8 does not name.
- **The sweeps hold the members decision 8 lists, not its headline.** "Nothing outside the dictionary's own
  type constructs a colour or a brush" reads wider than the list after it. Another brush type, such as a
  `LinearGradientBrush`, a colour from `HsvColor.ToRgb` or `HslColor.ToRgb`, and a dictionary read by its
  indexer or `TryGetValue` pass unseen, planted on 2026-11-30 by the step's judge. The tests, their names
  and the rows say what they hold. In that measurement, `ConfinedUse.Constructing("Avalonia.Media.IBrush")`
  with `IncludingSubtypes` caught the gradient brush, and the two `ToRgb` members the HSV colour; no
  widening was measured for the lookups. Widening the sweeps is the maintainer's to choose.
- **The colour sweep holds more than decision 8 lists**, by the maintainer's choice of 2026-12-01: every brush
  type, through `IBrush` and its subtypes, in place of the two solid brushes, and `HsvColor.ToRgb` and
  `HslColor.ToRgb`. A dictionary's indexer and `TryGetValue` still pass the lookups sweep unseen.
- **ScopedEditors is held to the sweeps by a plan of its own, not by `plans/00006`.** Decision 8 had
  `plans/00006` extend the sweeps to ScopedEditors. Measured on 2026-12-02, ScopedEditors' fixes change
  public converters that CodeQuality's `BNCQ3006` reports. So, by the maintainer's choice that day, those
  fixes, its sweeps and its release go to a plan of their own, designed against `BNCQ3006` as released
  (`plans/00006`, decision 11).

## Drift from `plans/00008`

- **Step 2 came before `plans/00007` step 5**, which the plan puts it on top of, by the maintainer's choice
  of 2026-11-19: step 5 waits for an IL reader in AssemblyQuality (Drift from `plans/00007`).
- **Measured first, as step 2 asks: a test cannot read a picker's options from the headless platform.**
  - **What the platform gives.** On Avalonia 12.1.3's headless platform a window's storage provider is
    `NoopStorageProvider`. It cannot pick a folder, and it answers every picker at once with nothing,
    whatever its options (measured 2026-11-19).
  - **Why a test cannot replace it.** `TopLevel` takes a provider from `AvaloniaLocator`, which is
    Avalonia's private API, or from the platform, and `IStorageProvider` is `[NotClientImplementable]`.
  - **So.** `AvaloniaDialogService` builds each picker's options in an internal step, which its test reads.
    That the method opens its picker with them is guarded by its code alone.
- **`docs/appservices.md` changed with step 2, ahead of step 3**, as it did with `plans/00007` step 4: the
  root `AGENTS.md` gives a breaking change its line in the family's README in the commit that makes it.
- **More is tested than the plan names:**
  - each window's keys are pinned, so a string read from the wrong key fails as a string left English does;
  - every key is shown in a window of the table or held by a test of its own;
  - a confirmation's labels are read through the contract as well as the service, since a call compiles
    the contract's defaults into itself;
  - decision 2 is tested: a change of the host's words reaches the next window, and an open one keeps its
    own, a 📋's "Copied!" included.
- **What the plan leaves open, settled here:**
  - `DialogStrings` is in the namespace `Bennewitz.Ninja.AppServices.AvaloniaUI.Localization`;
  - a string that carries a value is filled by an internal method beside its property, such as
    `TipCopyPathFor`;
  - the Warning reads "DialogStrings.Resolver {Failure} for {DialogStringKey}, so its default is shown",
    its failure "threw", "gave null", "gave blank text" or "gave text whose placeholder cannot be filled";
  - a window reads each string once, so a help text and the tooltip that repeats it are one string, and a
    📋's "Copied!" is read when its window is built;
  - step 3's `DialogTips` went into `DialogStrings`, and `DialogWindows` names each string its rows pass,
    listed as `Given`.
- **`plans/00006`'s controls take their words from `DialogStrings`.** The plan's Dismissed (line 105) and
  its Out (line 165) had them take their strings as properties. By the maintainer's choice of 2026-12-02 a
  host instead translates every word the package shows in one place. The switch adds nine keys:
  `LabelThemeLight`, `LabelThemeDark` and `LabelThemeSystem`; `NameThemeLight`, `NameThemeDark` and
  `NameThemeSystem`; `NameThemeToggleLight` and `NameThemeToggleDark`; and `TipThemeToggle` (`plans/00006`,
  decisions 5 and 6).

## Drift from `plans/00009`

- **Avalonia's own text can carry what a person typed, which decision 8 did not foresee.**
  - **What Avalonia writes.** A binding whose converter throws in `ConvertBack`, as a
    `FuncValueConverter` given no way back does, makes Avalonia 12.1.3 log a Warning in its `Binding`
    area. Its message holds the text it could not convert twice, once in Avalonia's words and once in the
    converter's: "Could not convert 'typed-text-2' (System.String) to 'System.Double' using
    'ParseConverter': The input string 'typed-text-2' was not in a correct format." Measured 2026-11-24
    (`UntypedBindingExpressionBase.cs`, 351 to 358; 309 to 316 for `Convert`).
  - **Why it went back to the maintainer.** Forwarded as decision 8 has it, the text lands in
    `[Avalonia.Log] area=Binding text="…"`, which `plans/00014`'s decision 6 bars, and which decision 7
    already keeps out of the binding validation line.
  - **What he chose**, on 2026-11-24: the line leaves the value out. For a `Binding` line that reports a
    failed conversion, the package writes Avalonia's text up to the conversion message, which holds the
    value and the converter's own message; a test pins 12.1.3's wording.
  - **What logs nothing.** The same text typed with no converter, or bound through a `StringFormat`.
    Avalonia's `Property` area also writes every value set, typed text included, at Verbose, which
    `SerilogAvaloniaSink` mutes below Warning unless a host passes its own areas.
- **No test reaches nine of the 25 lines, where What exists names five.** It leaves out the event file's
  line, `SerilogAvaloniaSink`'s two writes, and `UiThreadExceptions` 189. 189 is behind `Write`, so step 4
  gives it a test, as that step's verification asks; step 4 pins an Avalonia line already.
- **Nine places read the old text or properties, not eight**: `LaunchResultTests` 120 also reads
  `ShellLauncher`'s sentence, "opening a file in the default editor", which its new text replaces.
- **CA2254 is a suggestion under the templates' analysers**, so the lambdas a method group replaces build
  clean too. It reports one over `LogInformation`, and one over `ILogger.Log` given the line as its message,
  as a suggestion, and as an error only where it is raised; it reads no Serilog call. Decision 1's method
  groups show nothing at either level. Until the CodeQuality rule arrives, nothing in a build tells the
  two apart.
- **`{Message:lj}` quotes a `TimeSpan` too**, beside the enum, the date and the guid decision 8 names:
  Avalonia's "Layout pass finished in {Time}" reads `"00:00:00.0022525"` today, and the package's own
  rendering writes it bare.
- **Avalonia's templates use more of Serilog's syntax than named holes**: `{$Value}`, positional `{0}`,
  and an exception passed as a value, whose own text spans lines. Step 4 parses them as Serilog does.
- **Through an `ILogger`, a sink's line is not its own template**: Serilog.Extensions.Logging writes it as
  `{State:l}` with the line as its `State`, where `Log.Write` makes the line the template. Both render the
  line as it is under `{Message:lj}`.
- **The Serilog.Extensions packages were measured at 10.0.0**, pinned in neither repository, as decision
  5 has it.
- **Templates measured the Trace sink's default** on 2026-11-24, for its `plans/00014` step 1:
  Serilog.Sinks.Trace 4.0.0 renders `{Message}`, so a hand-quoted value prints with its quotes doubled,
  which is why decision 7 gives that sink a template that renders `{Message:lj}`. It also measured that an
  enum hole carrying `:l` writes no line at all through a Serilog sink; neither of the packages' two `:l`
  templates takes an enum.
- **A report cannot throw now, which the plan did not name and step 3 needed.**
  - **Why.** `AppMain`'s `finally` reads a run with no code decided as a design-time stop. The one other
    way a code went undecided was a report that threw: `Error` read the exception's text outside its own
    guard, so an exception whose `ToString` throws escaped `AppMain` in place of exiting 1, which the
    root `AGENTS.md`'s exit-code invariant does not allow. With the exit line, that run would also have
    ended as `reason=hostAborted`.
  - **What changed.** The report writes the exception's type when its text cannot be read, so such a run
    exits 1 and its exit line says `code=1`.
  - **What holds it.**
    `AppMainTests.An_exception_whose_text_cannot_be_read_is_reported_by_its_type_and_its_run_exits_1_with_its_code`,
    which went red with the guard taken out.
- **ScopedEditors writes one line, through Avalonia's logger**, where the plan's Scope says it writes
  none: `DataGridCopyValueBehavior.cs` 120 and 121 log a Warning in Avalonia's `Control` area when copying a
  cell's value fails, as `Copying a cell's value to the clipboard failed: {Exception}`. Through
  `SerilogAvaloniaSink` it reaches an Avalonia app's log as an `[Avalonia.Log]` line in the form, the
  exception's whole text in its text, so nothing in ScopedEditors changes. Found 2026-11-26, by step 4's
  search for the packages' old text. Step 7 of `plans/00010` has since put that line in the form itself.
- **Serilog.Extensions.Hosting's inline overloads close the logger with the host**, beside the
  `dispose: true` step 2 measured. In step 2's web app, `AddSerilog(configuration => …)` and
  `UseSerilog((context, configuration) => …)` each left `Log.Logger` silent by the time `AppMain`'s
  `finally` wrote the exit line, which was lost, where `AddSerilog()` and `UseSerilog()` with no arguments
  kept it; the package's own doc says the inline `UseSerilog`'s logger "will be shut down when application
  services are disposed". Measured 2026-11-26 at 10.0.0. They are Serilog's usual ASP.NET Core setups, so
  Templates' `bbweb` and `bbapi`, which take Serilog.Extensions.Hosting under its `plans/00014` decision 2a,
  keep their exit line only with the logger set up in `Main` and wired with no arguments.
  `docs/appservices.md` says so.
- **The start line quotes the app's name**, `app="{App}"`, which no step foresaw, by the maintainer's
  choice of 2026-11-30, through `choices`. Bare, as decision 2 and Templates' `plans/00014` decision 5 write
  it, the name of a program whose project file is named with a space, `My App`, ran into the next pair;
  `plans/00014`'s decision 3 quotes a name as free text. `version`, the `PublicVersion` or `unknown`, and
  `pid` stay bare. Templates is told, its conventions' example being `app=Tally`. Found 2026-11-26 by step
  6's review.
- **The events file's line is in the form**, by the maintainer's choice of 2026-11-30, through `choices`,
  where decision 8 wrote it as it came. Two plans he approved disagreed: decision 8, and Inspections'
  `plans/00014` decision 8, approved 2026-11-23, which makes the text a host forwards through
  `AvaloniaDiagnostics` a value of a line in the form. Inspections' `PROGRESS.md` records, beside its note
  that this plan suppressed both lines, that he chose the latter on 2026-11-24, and its session told this
  one on 2026-11-26 that he chose it there. `EnqueueEvent` writes `[Avalonia.Event] text="{Text}"`, and
  `EventListener` still gets the text as it came. BNCQ1012 reached this repository on 2026-12-01, and is
  suppressed at the rolling file's `{RawLine}` and at three relays besides (the last bullet below). A host
  whose text is itself a line in the form gets it nested, its quotes inside the value's, which the form
  does not escape.
- **`LogRedaction` splits a key on a colon and a double underscore as well as a dot**, by the maintainer's
  choice of 2026-11-30, through `choices`, where decision 6 took ClaudeForge's rule whole, its segments
  split on a dot alone. A configuration key, `Credentials:User`, and an environment variable's name,
  `Credentials__User`, name the same section as `credentials.user`, so everything under a sensitive segment
  is redacted in all three; a single underscore still separates nothing. The two lists and the two passes
  are ClaudeForge's as before, and ClaudeForge's own `SensitiveKeys` is untouched.
- **`BNCQ1012` is suppressed at four places in the packages, not at the rolling file's `{RawLine}`
  alone**, in the sync of 2026-12-01. The rule reads Serilog's and Microsoft.Extensions.Logging's calls by
  their template parameter, and reports a template that is not a constant as well as one out of the form.
  So it reported the entry point's two relays in `AvaloniaDiagnostics`, `WriteEntryPointLine` and
  `WriteHeldStartLine`, and `UiThreadExceptions`' guarded `Write`, each of which hands Serilog a template it
  was given. Each passes on a line already written, so each is suppressed where it is with that reason, as
  the rule's documentation prescribes. The rule reads no call through `WriteLogLine`, so the entry point's
  two templates were never its to hold, as two rows of `src/AGENTS.md` had it: `AppMainTests` holds them, as
  `LogLineFormTests` holds the templates behind the guarded `Write`, this plan's own answer for those.

## Drift from `plans/00010`

- **A banner with no explanation is read by its severity's word.** Decision 6 keeps the roots of three of the four
  templates in neither automation view, "the words each shows being text blocks the views read". An assessment whose
  `Explanation` is null shows its glyph and no word, so a screen reader would find nothing in its banner. Step 5's
  `DangerAssessmentTemplate` puts that one root in the content view as text, read by the severity's word, as
  `AppSeverityTemplate`'s root is. Held by
  `StateTemplateTests.Each_value_is_read_once_by_its_word_or_its_text_and_no_glyph_is_in_a_view`, red with the root left
  in neither view.
- **A link's look is in a theme file of its own.** Decision 7 takes a link back to text "through the palette's styles for
  the two classes". Since step 4 each of the palette's styles sets one colour and nothing else, which
  `EditorColorsTests.Each_style_of_the_palette_sets_its_row_s_property_and_nothing_else` holds, so step 6a puts the font,
  the padding, the border, the fill, the press and the underline in `Themes/EditorControls.axaml`, and the palette keeps
  the colours. `Editors.axaml` includes both, so a host sees no difference; one that includes `EditorColors.axaml` alone
  gets the theme's look for a link, in the palette's colours. Step 6d's styles for a theme's parts go there too.
- **`LinkifiedTextBlock` gives a focused link its focus back at each arrange**, which no decision foresaw: without it a
  link "reached by the keyboard" (step 6's row) loses the focus as soon as its text moves (the record of step 6a). It
  hands it back as the link comes back into the tree, shown as it was, and handles its `GotFocus` there, so that
  nothing above the text hears it come, as nothing heard it go: a scroll viewer that did would bring the link into
  view, and pull back whoever scrolled the text away from it. Three things stay so, measured 2026-12-15 and 2026-12-16:
  a host that listens above the text for `GettingFocus`, or for handled events too, hears the link again at each such
  arrange, with no `LostFocus` between; in a popup, each such arrange gives the focus to the control of the window that
  had it before and takes it back, so that control hears both, and what is above the two hears that control lose the
  focus last and not the link have it again, as it does where a host's handler of the link's `LostFocus` sends the
  focus elsewhere; and a line built again, by a new text or another contract, holds new links, to which the focus of
  an old one does not pass. Held by `LinkifiedTextBlockFocusTests`.
- **The package writes a third line, `[Editor.LinkFailed] reason={Reason}`**, where decision 11 names two: an opener that
  throws is caught in the click's handler, since an exception that escaped it would end the process over a link, and is
  said in one Warning. `main` left it in a task nobody observed. Step 7's test of the package's lines holds it too.
- **An object's expander has a help text in place of a tooltip.** Decision 9 gives the expander a tooltip and its
  header the same, and does not say where either shows. Avalonia shows the tooltip of the nearest control above the
  pointer that has one, so the expander's would show over whatever inside it has none, a nested setting's description
  among them, and say of it what is true of the object; and one cancelled as it opens keeps a host's, given to the row
  or to what the row is in, from showing there. So the words are the expander's help text and its header's, and the
  header's tooltip, through a style in `Themes/EditorControls.axaml`, and the header has none while a host gives the
  expander one, which then shows over it. Held by `ObjectEditorTests`, in the three tests of these tooltips.
- **`NEW` has no text block of its own.** Decision 9 reads 🔒 and 🕵 from a border named by the word, and `NEW` from its
  own text block beside ✨, and the plan's scope leaves out any change of look beyond decision 3. The two cannot both be
  had: of three ways to place two texts side by side, none drew what the one text `✨ NEW` draws in every font. One text
  takes its line's height from the glyph's font too, and a text block cuts its letters at its own edges (measured
  2026-12-15 with Skia, in Inter and eight other fonts, at 100 to 300 percent). So the look stays, and `NEW` is read
  from its border, as the other two words are. Held by `PropertyEditorWrapperBadgeTests`.
- **A part that stands for its control has no tooltip of its own.** Decision 9 has the box inside a numeric, an
  auto-complete or an editable combo box take its control's tooltip, and in a host's editor a calendar date picker's
  box, an expander's header, a date or a time picker's button and a split button's first one too. Avalonia shows a
  control's tooltip over each part of it that has none, so the part shows it already, where and when the control's is to
  open. A copy would open at the part's place and after the part's delays, whatever a host gives the control's, and a
  host's handlers of the control's would not hear it, as step 6c's judge found of an expander's header. So the part
  takes the control's name and its help text, with which a screen reader reads the part, since it has the focus and the
  control has not. In a host's editor, whose controls seldom have a help text, it takes what the control's tooltip says
  where that text is blank. It gives both up while it has an error, which would not be read beside them. The maintainer
  chose on 2026-12-16 that it stays so. Held by `ThemePartTests`' three tests of the box inside an
  input, and by `HostEditorPartTests.A_tooltip_a_host_gives_its_control_is_the_one_over_the_part_that_stands_for_it` and
  `The_part_that_stands_for_its_control_is_read_with_its_error_while_it_has_one`.
- **A value that a style's binding gives late is not held back.** Decision 9 and a Limit have one that arrives after the
  helper has written stay behind the helper's until its next event. In Avalonia 12.1.3 a binding in a style or a control
  theme counts as set from the start, with the property's default until it has a value
  (`UntypedBindingExpressionBase.cs`, 172 to 182), so the helper gives nothing there: the host's value shows as it
  arrives, and until then the part has no name of the package's. A tooltip a host sets to null stays none, for the same
  reason. The maintainer chose this over the plan's on 2026-12-16. Held by
  `HostEditorPartTests.What_a_host_s_style_gives_late_shows_as_it_arrives_and_a_tooltip_it_sets_to_null_is_none`.

- **An id is unique among all a row holds, hidden controls included.** Decision 9 counts the controls a window shows at once, and two lines
  of the plan leave an enum's two inputs one id. The maintainer chose otherwise on 2027-01-01: the free-form one takes `<path>#free-form`
  (the record of that day). Held by `WalkTests.Each_control_has_an_id_no_other_in_its_view_has` and
  `PropertyEditorWrapperAutomationIdTests.An_enumeration_s_two_inputs_and_the_parts_in_each_have_ids_of_their_own`.

## What the merge changed for consumers

Shipped at `2026.4.1110`, each family's first release from here. Against `2026.4.1103`, the packages'
dependencies and files are identical; only these change:

| Family | Change at `2026.4.1110` |
|---|---|
| AppServices | `RepositoryUrl` and `PackageProjectUrl` name AppKit, and the packed README is `docs/appservices.md` |
| ScopedEditors | `RepositoryUrl` and `PackageProjectUrl` name AppKit, and the packed README is `docs/scopededitors.md` |

## Published

### AppServices

All five ids ship together at every version.

| Version | Tag | Verified |
|---|---|---|
| `2026.4.1231` | `appservices/v2026.4.1231` | `plans/00012`, on the maintainer's word of 2026-12-31; release run `53090271679`. All five ids listed by the nuget.org flat-container and the registration index with a nuspec naming AppKit at `971d616`, and an application with nuget.org as its only source restored them, built, ran and read the fatal-error dialog's parts |
| `2026.4.1210` | `appservices/v2026.4.1210` | `plans/00011`, on the maintainer's word of 2026-12-10; release run `48592432450`. All five ids listed by the nuget.org flat-container with a nuspec naming AppKit at `6a0c3bd`, and a project with nuget.org as its only source restored them |
| `2026.4.1203` | `appservices/v2026.4.1203` | `plans/00006`, on the maintainer's word of 2026-12-03; release run `47219692012`. All five ids listed by the nuget.org flat-container with a nuspec naming AppKit at `c789dfe`, and a project with nuget.org as its only source restored them |
| `2026.4.1130` | `appservices/v2026.4.1130` | `plans/00007`, `plans/00008` and `plans/00009`, and the maintainer's choices of 2026-11-30; release run `46533917639`. All five ids listed by the nuget.org flat-container with a nuspec naming AppKit at `ff863e4`, and a project with nuget.org as its only source restored them |
| `2026.4.1116` | `appservices/v2026.4.1116` | `plans/00004` and `plans/00005`; release run `43931579532`. All five ids listed by the nuget.org flat-container with a nuspec naming AppKit at `31e9c7a`, and a project with nuget.org as its only source restored them |
| `2026.4.1113` | `appservices/v2026.4.1113` | `plans/00003`; release run `43448071372`. All five ids listed by the nuget.org flat-container with a nuspec naming AppKit at `d14b1c5`, and a project with nuget.org as its only source restored them |
| `2026.4.1112` | `appservices/v2026.4.1112` | `plans/00002`; release run `43253366608`, after GitHub failed to start the 2026-11-11 preflights (`startup_failure`, an internal error). All five ids listed by the nuget.org flat-container with a nuspec naming AppKit at `44438c7`, and a project with nuget.org as its only source restored them |
| `2026.4.1110` | `appservices/v2026.4.1110` | First from AppKit; release run `42842847404`. All five ids listed by the nuget.org flat-container with a nuspec naming AppKit at `a1f42db`, and a project with nuget.org as its only source restored them |
| `2026.4.1103` | `v2026.4.1103` | All five ids listed by the nuget.org flat-container, and a project with nuget.org as its only source restored them |
| `2026.4.1031` | `v2026.4.1031` | Listed; release run `41231829335` |
| `2026.4.1001` | `v2026.4.1001` | Listed; a console app restoring from nuget.org alone built and ran through `AppMain` |
| `2026.3.924` | `v2026.3.924` | Listed |
| `2026.3.923` | `v2026.3.923` | Listed |

### ScopedEditors

The three ids ship together at every version.

| Version | Tag | Verified |
|---|---|---|
| `2027.1.101` | `scopededitors/v2027.1.101` | A description's link leaves the focus with a control that was given it, on the maintainer's word of 2027-01-01; release run `53110404462`. All three ids listed by the nuget.org flat-container and the registration index with a nuspec naming AppKit at `b059ba2`, and an application with nuget.org as its only source restored them, built, ran and found the focus where it was given |
| `2026.4.1230` | `scopededitors/v2026.4.1230` | `plans/00010`; release run `52813916020`. All three ids listed by the nuget.org flat-container and the registration index with a nuspec naming AppKit at `917d1d4`, and an application with nuget.org as its only source restored them, built and ran |
| `2026.4.1116` | `scopededitors/v2026.4.1116` | `plans/00005`; release run `43931579797`. All three ids listed by the nuget.org flat-container with a nuspec naming AppKit at `31e9c7a`, and a project with nuget.org as its only source restored them |
| `2026.4.1110` | `scopededitors/v2026.4.1110` | First from AppKit; release run `42842847901`. All three ids listed by the nuget.org flat-container with a nuspec naming AppKit at `a1f42db`, and a project with nuget.org as its only source restored them |
| `2026.4.1103` | `scopededitors/v2026.4.1103` | All three ids listed by the nuget.org flat-container, and a project with nuget.org as its only source restored them |
| `2026.4.1031` | `scopededitors/v2026.4.1031` | Listed; release run `41231920267` |
| `2026.3.924` | `scopededitors/v2026.3.924` | Listed. OpenForge2k consumes it from nuget.org |
| `2026.3.923` | `scopededitors/v2026.3.923` | Listed |

## Next, by family

**AppServices**
1. `LiveLogWindowSink` and its windows stay in OpenForge2k until they can ship together; nothing here
   is scheduled for them.

**ScopedEditors**: nothing of its own.

**Headless isolation per assembly is off both lists** since 2027-01-01, by the maintainer's choice. Under per-test isolation, which both
test assemblies state, every dispatch sets the session's application up again, and a background thread that reads
`Dispatcher.UIThread` in that window makes the set-up throw.
- **It has not happened here.** Of this repository's last 200 CI runs 16 failed, and none so. OpenForge2k has not seen it again since its
  move to xUnit (measured 2026-09-25).
- **The change is no drop-in.** With one application for the whole process it failed three of ClaudeForge's tests outright (2026-11-16),
  in an assembly that also holds tests that are not headless, as both of these do.
- **It comes back with its symptom:** a headless test that fails as it is set up with "The calling thread cannot access this object
  because a different thread owns it". The failing test is a victim. The fix is then the one in the Avalonia gotchas: the headless tests
  in an assembly of their own, `AvaloniaTestIsolationLevel.PerAssembly`, and one warm-up dispatch.

## The merge

Built on a branch, in a fresh clone of AppServices at `0c2dfae`, importing ScopedEditors at `8128f90`.

**What the plan did not foresee:**

- **AppServices and ScopedEditors run on Windows and macOS in CI for the first time**, in the one
  `build` matrix.
- **`git filter-repo` strips commit signatures**, so ScopedEditors' commit hashes changed although only
  its tags were renamed. Its archived repository keeps the original commits.
- **nuget.org's policy cannot change its repository.** The rename needed a new policy naming AppKit,
  and AppServices' old one deleted.
- **Lines from before the merge still said the root `README.md` is packed.** Each family packs its
  own `docs/<family>.md` as `README.md`. The root `AGENTS.md`, `docs/AGENTS.md` and `src/AGENTS.md`
  say so since 2026-11-11, and `docs/AGENTS.md` names AppKit as the policy's repository, where it
  still named ScopedEditors' old one.
