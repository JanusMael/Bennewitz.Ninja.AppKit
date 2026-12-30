# AGENTS.md — `src/`

The shipped projects of the two families, each folder named for its family. Each family's packages are published together from that
family's tag, so everything here is permanent once its family releases.

## Where a rule is

A project with rules of its own has them in its folder's `AGENTS.md`, which a session loads once it opens
a file there. This file holds the rules about more than one project, what each project ships, and what to
read before a change.

| Folder | What its `AGENTS.md` holds |
|---|---|
| [`AppServices.Abstractions/`](AppServices.Abstractions/AGENTS.md) | What the contracts may reference and name, and the lists of `LogRedaction` |
| [`AppServices.EntryPoint/`](AppServices.EntryPoint/AGENTS.md) | A run's ends, its two log lines, and the writer each of its reports takes |
| [`AppServices.Logging/`](AppServices.Logging/AGENTS.md) | Which sinks belong there |
| [`AppServices.AvaloniaUI/`](AppServices.AvaloniaUI/AGENTS.md) | The dialogs, their names, colours and words; the common controls, their templates and the theme; the handlers of exceptions that escape or that nobody observed |
| [`ScopedEditors.ViewModels/`](ScopedEditors.ViewModels/AGENTS.md) | The view models' independence of any UI framework, and the defaults of `WrapperStrings` |
| [`ScopedEditors.AvaloniaUI/`](ScopedEditors.AvaloniaUI/AGENTS.md) | The markup and its palette, links, templates, names, ids and tooltips; the parts a theme writes; `CopyValue`; the lines it logs |

A new rule goes with the files it is about: in its project's `AGENTS.md`, beside a `CLAUDE.md` that holds
`@AGENTS.md`, or here when it is about more than one project. `repo-conventions check` holds each folder's
to 40 KB; one that nears it is divided by its own folders.

## Before you change code here

List the entries of the list that covers the change, then read the ones that bear on it. Much of what
they hold builds, passes its tests and fails without a word.

- **Before changing a view or a binding,** the
  [Avalonia gotchas](https://github.com/JanusMael/Bennewitz.Ninja.Inspections/blob/main/docs/avalonia-gotchas.md):
  `curl -fsSL https://raw.githubusercontent.com/JanusMael/Bennewitz.Ninja.Inspections/main/docs/avalonia-gotchas.md | grep -n '^### '`
- **Before changing code that handles events, timers, tasks, files or Rx,** the
  [resilience list](https://github.com/JanusMael/Bennewitz.Ninja.Inspections/blob/main/docs/exception-resilience.md):
  `curl -fsSL https://raw.githubusercontent.com/JanusMael/Bennewitz.Ninja.Inspections/main/docs/exception-resilience.md | grep -n '^### '`

Run in Bash, each command prints from GitHub and saves nothing. With `sed -n '<first>,<last>p'` in
place of the `grep`, it prints an entry. Where the `grep` prints nothing, the file is a table of files:
list the entries of those it names for what you are changing. A checkout of
[Inspections](https://github.com/JanusMael/Bennewitz.Ninja.Inspections) serves as well. A tool that
reads web pages does not: it answers with a summary, and cuts a long file short.

## AppServices

The shipped projects. Everything here becomes a package, so everything here is permanent once
released.

| Project | Package id | May reference | Ships |
|---|---|---|---|
| `AppServices.Abstractions` | `Bennewitz.Ninja.AppServices.Abstractions` | nothing | `IShellLauncher`, `IShareService`, `IDialogService`, `IEnvironmentProvider`, `IPermissionPathPicker`, `ISaveChangesPrompt`, `IThemeService` with `ThemeMode` and `ThemeModes`, `LaunchResult`, `ShareOutcome`, `DiagnosticSink`, `LogRedaction`, and `DialogMessage` under `Dialogs/` |
| `AppServices` | `Bennewitz.Ninja.AppServices` | `AppServices.Abstractions` | `ShellLauncher`, `DefaultShareService`, `DefaultEnvironmentProvider`, `NativeErrorDialog` |
| `AppServices.Logging` | `Bennewitz.Ninja.AppServices.Logging` | Serilog only | `BucketedRollingFileSink` |
| `AppServices.AvaloniaUI` | `Bennewitz.Ninja.AppServices.Avalonia` | its sibling projects, Avalonia, Serilog | `AvaloniaDialogService`, `AvaloniaThemeService` with `ThemeModeTemplate` and `ThemeToggleButton`, `FatalErrorDialog`, `NonFatalNoticeDialog`, `DialogStrings` under `Localization/`, `AvaloniaDiagnostics` with `AvaloniaDiagnosticsOptions` and `EntryPointOptions`, `SerilogAvaloniaSink`, `BindingValidationErrorLogger`, and the UI-thread exception handler `InstallAvaloniaHooks` installs, through which a task exception nobody observed is shown too (internal `UiThreadExceptions`; `HandleUiThreadExceptions`, `ShowUnobservedTaskExceptions` and `IsBenignException` on the options), and the exit handler `FailOnUnobservedTaskExceptions` subscribes for a smoke run |
| `AppServices.EntryPoint` | `Bennewitz.Ninja.AppServices.EntryPoint` | nothing | `AppMain` with `AppMainOptions`, a record whose `Out` and `Error` take a run's answer and its own reports, `LogLineWriter`, and `UsageException` |

### Rules

| Rule | Why | Guarded by |
|---|---|---|
| `AppServices` and `AppServices.Abstractions` take no logger; diagnostics go through a `DiagnosticSink` passed in | Neither package may reference Serilog | `LayeringTests.Tiers`; `LayeringTests.No_project_declares_a_package_its_tier_forbids` |
| `AssemblyName` equals the project file name; namespaces are `Bennewitz.Ninja.<AssemblyName>`, but for `Bennewitz.Ninja.ResourceKeyAttribute` | The layering guards match assemblies by name, so a mismatch drops a project from its own scan; AssemblyQuality's `BNAQ1011` finds the attribute by that full name | `PackageMetadataTests.Every_assembly_name_matches_its_project_file`; `RootNamespace` in the root `Directory.Build.props` |
| Every `CancellationToken` parameter is required, and no public overload leaves it out | A default, or an overload that passes `CancellationToken.None`, lets a caller skip cancellation without noticing | `AssemblyQualityTests.BNAQ1001_no_public_method_takes_a_defaulted_cancellation_token` |
| No public signature names a `Microsoft.Win32`, `System.Runtime.InteropServices` or `System.Diagnostics` type | The contracts stay platform-neutral and fakeable; a registry key or safe handle in one binds every consumer to Windows plumbing, and a `Process` in one makes a test seam API | `AssemblyQualityTests.BNAQ1002_no_platform_or_leak_prone_type_appears_in_the_public_surface` |
| No project declares a grant of its own: every one compiles the generated `AssemblyInfo.InternalsVisibleTo.cs`, which grants every assembly this repository builds, and `AssemblyInfo.InternalsVisibleTo.External.cs`, the hand-written grants to the maintainer's other repositories | `internal` means solution-internal, so a seam between two projects stays internal, and a member no other assembly may reach is `private`. None of it is a security boundary: nothing here is strong-named | `scripts/repo-conventions.cs check`; `AssemblyQualityTests.BNAQ1005_every_friend_grant_names_an_allowed_assembly` |
| `src/Directory.Build.props` imports the root props explicitly | MSBuild applies only the closest `Directory.Build.props`; without the import every project here silently loses the target framework, nullable settings, package metadata and AutoVersioning | the import line; `PackageMetadataTests.Every_shipped_assembly_is_marked_trimmable` fails if the file stops applying |
| `IsTrimmable` and `EnableTrimAnalyzer` stay on; `IsAotCompatible` stays off everywhere but `AppServices.EntryPoint` | The trimmable mark travels in the package; the analyser runs here or nowhere. AOT compatibility is claimed only where something measures it, and only `AppServices.EntryPoint` is measured: CI's `aot-linux` and `aot-windows` jobs publish it with native AOT | `PackageMetadataTests.Every_shipped_assembly_is_marked_trimmable`; `src/Directory.Build.props`, comment; `AppServices.EntryPoint.csproj`, comment |
| The benign rule (`plans/00002`, decision 3) is an internal `BenignExceptionRule` in each of `AppServices.EntryPoint` and `AppServices.AvaloniaUI`, and the Avalonia package never calls EntryPoint's through the friend grants | The two packages can resolve at different versions, so an internal renamed in one would fail the other at run time, not at build time. A public helper would be permanent API for an implementation detail | `BenignExceptionRuleTests`, which holds both copies to `BenignExceptionTable` |
| The cancellation rule (`plans/00003`, decision 7) lives in `EntryPointOptions()`' filter alone, never in either copy of `BenignExceptionRule`, and asks the host's filter nothing about a cancellation; the UI-thread handler never reads it | It is the unobserved path's rule: a cancellation that escapes on the UI thread stays the host's filter's to call benign. In `AppServices.EntryPoint`'s copy it would change every app's stderr, which `plans/00003` leaves alone, and in the Avalonia copy alone the two copies would be two rules | `UiThreadExceptionHandlerTests.Every_row_of_the_shared_table_is_logged_and_shown_as_its_verdict_says`; `AvaloniaDiagnosticsEntryPointTests.The_filter_calls_a_cancellation_benign_without_asking_the_host_s_filter`; `BenignExceptionRuleTests` |
| Every line the packages write takes the family's form (Templates' `plans/00014`, decisions 2 and 3): an `[Area.Kind]` tag, then camelCase pairs, each hole named for its key in PascalCase, free text quoted by hand as `key="{Key}"`, an enum passed as its name, no format such as `:l`, the exception in the call's exception argument, a Warning's, an Error's or a Fatal's cause in `reason=`, and `unknown` for a value the package does not have. Every sink the package configures renders `{Message:lj}`. Avalonia's text is a value, which `SerilogAvaloniaSink` renders itself, each value as its own text; a host's event text is the value of an `[Avalonia.Event] text="…"` line in the events file, and the rolling file's rendered lines are written as they came; `ShellLauncher` hands its sink a line in the form, its values in its text | An agent greps a line by its tag and reads its pairs without parsing prose. CodeQuality's `BNCQ1012` reads every template passed to Serilog here at build time, but for the four places that pass on a line already written, each suppressed where it is with its reason: the rolling file's rendered line, the entry point's two relays and `UiThreadExceptions`' guarded `Write`. `{Message:lj}` writes a value quoted by hand with one pair of quotes, where `{Message}` doubles them; Serilog's own rendering quotes an enum, a date, a time span and a guid, which would nest quotes inside `text="…"`; a `DiagnosticSink` takes text, not a template | CodeQuality's `BNCQ1012`, at build time; `LogLineForm`, through which every test that reads a line reads it (`tests/AGENTS.md`), and `LogLineFormTests`; `SerilogAvaloniaSinkTests.Each_message_is_one_line_in_the_family_s_form_at_Avalonia_s_level`, `Each_value_is_its_own_text_an_enum_by_its_name_and_the_rest_in_the_invariant_culture`; `ShellLauncherDiagnosticsTests`; `AvaloniaDiagnosticsHookTests.The_Trace_sink_writes_a_value_quoted_by_hand_with_one_pair_of_quotes_as_the_rolling_file_does`, `The_event_file_quotes_the_host_s_text_in_an_Avalonia_Event_line_and_the_listener_gets_it_as_it_came` |

⚠ **The trim analyser cannot see compiled XAML.** Every dialog here is built in C#, so it sees all of
them today. A project that adds `.axaml` files needs an ILLink pass as well; `src/Directory.Build.props`
explains how.

## ScopedEditors

The shipped projects. Everything here becomes a package, so everything here is permanent once
released.

| Project | Package id | What it ships | May reference |
|---|---|---|---|
| `ScopedEditors.Abstractions` | `Bennewitz.Ninja.ScopedEditors.Abstractions` | Editor schemas, scopes, values, workspaces, `IDangerClassifier`, the severity model, and `IEnvVarLinks`, what a host knows of the environment variables its descriptions name | nothing |
| `ScopedEditors.ViewModels` | `Bennewitz.Ninja.ScopedEditors.ViewModels` | `PropertyEditorViewModel` and its typed subclasses, `BooleanStatus`, the status of a boolean's value, `DefaultPropertyEditorFactory`, `CompositePropertyEditorFactory`, `NavigationNodeViewModel`, `Messages/`, `Localization/WrapperStrings.cs` | `.Abstractions`, `CommunityToolkit.Mvvm` |
| `ScopedEditors.AvaloniaUI` | `Bennewitz.Ninja.ScopedEditors.Avalonia` | `Controls/` (`PropertyEditorWrapper.axaml`, a property's row; `LinkifiedTextBlock`, a description that shows its addresses, and its variables' names, as links; `JsonHighlightBlock`, a scrolling view of highlighted JSON; `TipCell`), `Converters/`, `Behaviors/`, `Templates/` (the four data templates by which any control shows a severity, a danger, a boolean's status or a scope, and the internal `TemplatePlacement`, which keeps them last in a list), `Themes/` (`SemiBundle.axaml`, which includes `Editors.axaml`, which a host on another theme includes alone; its root, the internal `EditorsStyles`, sets `WrapperStrings.ReportFallback` where none is set and has the templates placed among those of the application or control whose styles it joins, and it includes `EditorColors.axaml`, `EditorControls.axaml` and `AccessibilityNames.axaml`; `EditorColors.axaml`, the palette, whose keys are `EditorColors`' constants and whose styles colour the classes of `EditorClasses`; `EditorControls.axaml`, whose styles take back what else a theme gives a part of the package's own controls, and give the parts a theme's templates write in those controls and in a row a name, a tooltip and an id, in the words the internal `EditorPartWords` reads; `AccessibilityNames.axaml`, which holds no style and starts the internal `EditorParts`, the helper that names six parts of a theme's templates wherever they are and gives each part in a host's editor in a row what nothing else has), `Assets/Fonts/` | both of the above, Avalonia, DataGrid, Semi |

### Rules

| Rule | Why | Guarded by |
|---|---|---|
| Namespaces are `Bennewitz.Ninja.<AssemblyName>`; assembly names are unprefixed | The family's naming convention | the root `Directory.Build.props`, `RootNamespace` |
| Semi.Avalonia is referenced only by `ScopedEditors.AvaloniaUI`, with `PrivateAssets=""` | Its package, `Bennewitz.Ninja.ScopedEditors.Avalonia`, is the one id in the family that binds a consumer to Semi, by design | `LayeringTests.Tiers`; the csproj comment |
| No project here references `Avalonia.Themes.Fluent` or `Avalonia.Headless`, which the tests alone take | A consumer of the Avalonia package would take a second theme or a test platform with it | `LayeringTests.Tiers`, `No_project_declares_a_package_its_tier_forbids`; `AssemblyQualityTests.BNAQ1003_no_assembly_references_what_its_tier_forbids` |
| Every word the family shows, names or reads that no host passes is read through `WrapperStrings`, in `.ViewModels`, one public property for each key, its name the key; a word with a value in it has a `…For` method that puts the value in. A view model reads one as it computes the property that holds it, a converter each time it converts, the row's markup as it is built, and a part of a theme's as it is named. Glyphs stay outside the words, and a text a host passes is shown as given | A host replaces every word a person reads or hears, and a row keeps the words it was built with. A word a theme file took with `x:Static` would be read once, as the file loads, so `EditorPartWords` reads each part's anew | `WalkedWordsTests.Each_word_the_package_gives_is_the_host_s`, over every view in the tests' `Scenes`, and `Each_key_is_shown_in_a_view_or_by_a_view_model_or_a_converter`; `WrapperStringsTests` |
| A host's text that throws, or comes back null, blank or with a placeholder it cannot fill, gives that word its default; the first failure of each key goes to `WrapperStrings.ReportFallback`, whose own throw is swallowed, and which the bundle sets to a Warning through Avalonia's logger where the host has set none; a key given back gives the default, unreported. `WrapperStrings.Resolver` and the report may be called on any thread | A host's broken strings must never cost it a row. A host maps only the keys it translates, so a report for each key it leaves would fill every run's log. A view model is built on whichever thread its host likes, and a converter may format on it | `WrapperStringsTests`; `EditorsThemeTests` |
| Every project's internals are visible to every assembly this repository builds, through the root `AssemblyInfo.InternalsVisibleTo.cs` that `Directory.Build.targets` links in; no project declares a grant of its own. `internal` means solution-internal, not test-only | A hand-written grant can name an assembly that does not exist and fail silently, as this one did twice before the family's grants | `repo-conventions check`, `grants`; `AssemblyQualityTests.BNAQ1005_every_friend_grant_names_an_allowed_assembly`; `FileDropTests`, which calls `FileDrop.ParseExtensions` and `FileDrop.HasAcceptedExtension` |
| All markup lives in `ScopedEditors.AvaloniaUI` | The markup guards read that project alone (`PackageSources.Project`) | `AxamlAccessibilityCoverageTests.The_scan_covers_all_the_markup_not_one_hardcoded_folder` |
| `src/Directory.Build.props` imports the root props explicitly, and keeps `IsTrimmable` and `EnableTrimAnalyzer` on | MSBuild applies only the closest props file; the trimmable mark travels in the package, and the analyser runs here or nowhere | `PackageMetadataTests.Every_shipped_assembly_is_marked_trimmable` |
| `IsAotCompatible` stays off | It would switch on the AOT and single-file analysers, a claim nothing has measured | `src/Directory.Build.props`, comment |
