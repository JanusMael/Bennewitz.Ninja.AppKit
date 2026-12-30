# AGENTS.md — `src/ScopedEditors.ViewModels/`

The rules for this project's files alone. [`../AGENTS.md`](../AGENTS.md) holds the ones several projects
share, what each project ships and may reference, and the lists to read before a change.

| Rule | Why | Guarded by |
|---|---|---|
| `ScopedEditors.ViewModels` takes no Avalonia or Semi reference, not even for a `Dispatcher` | A control reference being a build error is what makes an editor safe to build off the UI thread | `LayeringTests.ViewModels_compiles_without_any_UI_framework`, `No_project_declares_a_package_its_tier_forbids` |
| `WrapperStrings` defaults name no product | A host that never sets `WrapperStrings.Resolver` renders them verbatim | `WrapperStringsNeutralityTests` |
