# AGENTS.md — `src/AppServices.Abstractions/`

The rules for this project's files alone. [`../AGENTS.md`](../AGENTS.md) holds the ones several projects
share, what each project ships and may reference, and the lists to read before a change.

| Rule | Why | Guarded by |
|---|---|---|
| **`AppServices.Abstractions` has no references at all** | It is the package a test or a non-UI host consumes; a reference here quietly undoes the split | `LayeringTests.Abstractions_compiles_against_nothing_but_the_framework`; the comment in its csproj |
| A doc comment in `AppServices.Abstractions` names an implementation with `<c>`, never `cref` | The implementation is in a package it cannot reference, so the `cref` fails the build | `GenerateDocumentationFile` with warnings as errors |
| `LogRedaction` keeps ClaudeForge's two passes and its two lists as its `SensitiveKeys` has them, but splits a key's segments on a colon and a double underscore as well as a dot, and is never named `SensitiveKeys` | The lists are what ClaudeForge's audit arrived at, and the family has one rule. A configuration key's colon and an environment variable's double underscore separate sections as a JSON path's dot does, the maintainer's choice of 2026-11-30. ClaudeForge's `EnvironmentEditorViewModel.cs` imports both its own namespace and this package's, so a second `SensitiveKeys` would make the name ambiguous there, CS0104, the day it upgrades | `LogRedactionTests`, which holds every entry of both lists each way and each segment entry with each separator, the class to the lists, and ClaudeForge's examples with their verdicts; the name, this row alone |
