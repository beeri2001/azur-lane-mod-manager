# Review the whole project

- **Status:** Open: a first pass for unused code is done (2026-11-07); workarounds and rarely used services are not
  looked at yet
- **Origin:** user, 2026-10-28, after a workaround for a MAUI list (`ListItemNamer`) felt like bloat
- **Related:** [replace-collection-views.md](replace-collection-views.md)

## What

Go through the whole solution, both apps, the Api and the shared projects, looking for code that is not worth what it
costs: workarounds for a control or library that could be replaced instead, services that only exist for one rare
case, and code that is no longer used. Each find becomes a backlog item, or is removed straight away when it is small.

## Done

- **Unused code (2026-11-07):** the solution built with the analyzers for unused types, members, fields and `using`s,
  and a search for types and members nothing outside the tests refers to. No dead types or constants were found; one
  unneeded `using` was removed (the unused `Tween.ScaleTo` stays, as part of the tween's set of moves: user). Methods only the tests used are moved out of the code into spies in the
  tests, classes derived from the real ones (user): the catalog store's lookups and the metadata reader's check. Properties only the tests used,
  on objects the code creates (`ProgressChanged.HasEnded`, `ModMetadataFileReading.IsValid`), are extension properties
  in the tests instead. `AsyncRelayCommand.LastExecution` stays: a spy could only reach the running task if `Execute`
  were virtual.

## Open points

- When: after the desktop app's branch is done, before sharing the apps with others.
- How: project by project, with the user deciding what goes.
