# Central progress service (sync progress, later shared with the desktop app)

- **Status:** Designed (2026-10-07), not built
- **Origin:** user, 2026-09-25
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md), [empty-library-during-first-sync.md](empty-library-during-first-sync.md), [mobile-api-contract.md](../mobile-api-contract.md)

## What

One central service that operations report their progress to, and any UI reads: the phone's sync, installs and the
check of installed mods now, later the desktop app's imports. It lives in `AzurLaneModManager.Core`, so the MobileApp,
the DesktopApp and the Api can all use it; only the UI differs.

**Progress is counted in steps, not bytes** (user). The sync's first part, which only says "Syncing..." today, reports
progress too.

## Decisions (user, 2026-10-07)

- **Planned steps in groups** (was "option B"). Every unit of work is registered as a step inside a group, groups nest
  (Sync, then Mod list / Catalog / Downloads), and the service counts done of total per group and in total from the
  steps. The user sees the whole plan as soon as it is known and watches it fill up. The rejected alternative was one
  current phase per operation with its own done of total, which gives no total across phases.
- **A step is planned, in progress or done.** No "skipped" and no "failed": progress says how far along things are, not
  how they ended. A step that fails counts as done, so the progress still reaches the end; the result and the error stay
  with the operation that owns them (for example `ModSyncStatus`).
- **Every step counts the same**, a 400 MB file as much as a preview. A weight per step can be added later.
- **No fractions for now:** a step does not report "50%" while in progress. It can be added later without changing the
  rest.
- **An event per change.** The service publishes an event on every change and does not throttle; each UI throttles for
  itself (below).
- **First users:** the sync, install and uninstall, and the check of installed mods.

## Design

In `AzurLaneModManager.Core.Progress`:

- `IProgressService` / `ProgressService` (one per app, thread-safe, one lock):
  - `StartOperation(ProgressArea area, Guid? modId)` returns a `ProgressOperation`, the root group of one running
    operation. Disposing the operation ends it and removes it from the service, so `using` ends it on every path,
    including a failure.
  - `GetOperations()` and `GetOperation(Guid operationId)` return immutable `ProgressSnapshot`s.
- `ProgressGroup`: `AddGroup(ProgressArea area, Guid? modId)` and `AddStep(Guid? modId)`. Steps and groups can be added
  while the operation runs (the downloads are only known after the mod list is fetched), so a total can grow.
- `ProgressStep`: `Start()` and `Finish()`. Finishing a step that was never started is allowed (a quick step).
- `ProgressArea`: an enum (explicit, grouped values) that names what a group is, for example `Sync`, `SyncModList`,
  `SyncCatalog`, `SyncDownloads`, `Install`, `Uninstall`, `VerifyInstalled`. Services report facts: groups carry no
  display text, and the view model turns an area into text.
- `ProgressSnapshot`: the operation's id, area and mod id, its counts (planned, in progress, done, total) and its
  groups as snapshots in the same shape. A percentage is done / total, worked out by the UI.
- `ProgressChanged` (an `AppEvent` on `IEventBus`): the operation's id and area, and whether it ended. It carries no
  snapshot: a UI reads the snapshot when it refreshes, so building one per change is avoided.

In `AzurLaneModManager.Mvvm` (plain `net10.0`, used by both apps' view models): a throttle that subscribes to
`ProgressChanged` on the publishing thread and keeps at most one main-thread refresh waiting. It is given the way to
run an action on the main thread, the same way `EventBus` is. The refresh reads the latest snapshot. However many events
arrive while it waits, the UI updates once per main-thread turn. No timers, so it is tested without delays.

Also in `AzurLaneModManager.Mvvm`: the text for every `ProgressArea` ("Downloading files" for `SyncDownloads`), a
`readonly` dictionary like `ExceptionMessages`, so both apps word the same operations the same way. A group with a mod's
id is shown with the mod's name, which the view model looks up in its catalog; the service never knows names.

## Where it is used

- **Sync:** an operation `Sync` with the groups `SyncModList` (one step), `SyncCatalog` (one step) and `SyncDownloads`
  (a step per preview and file, added once the mod list is known). The download counts leave `ModSyncStatus`, which
  keeps the state, the result and the failure.
- **Install and uninstall:** an operation per mod (`Install` or `Uninstall`, with the mod's id) and a step per file. The
  card's activity (`ModInstallActivity`: Installing, Uninstalling, Checking, CleaningUp) stays as it is; progress adds
  the counts.
- **Check of installed mods:** an operation `VerifyInstalled` with a step per installed mod.
- **Later:** the desktop app's import and upload.

## Tests

`ProgressService` in `AzurLaneModManager.Core.Tests` (counts, nesting, growing totals, ending, concurrent steps, the
events); the throttle with a fake main thread, and that every `ProgressArea` has a text, in `AzurLaneModManager.Mvvm.Tests`; the sync's progress test reads the service instead of `ModSyncStatus`;
install, uninstall and the check get a test each in the ModInstall tests.

## Open points

- How the home page shows an operation (one bar, a bar per group, the plan as a list) belongs to the UI redesign
  ([main-form-ui-redesign.md](main-form-ui-redesign.md)).
