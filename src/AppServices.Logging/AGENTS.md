# AGENTS.md — `src/AppServices.Logging/`

The rules for this project's files alone. [`../AGENTS.md`](../AGENTS.md) holds the ones several projects
share, what each project ships and may reference, and the lists to read before a change.

| Rule | Why | Guarded by |
|---|---|---|
| `AppServices.Logging` holds sinks that need no window | A sink that calls into a window is a UI type; `LiveLogWindowSink` stayed in OpenForge2k for that reason | `LayeringTests.Tiers`; the comment in its csproj |
