# Central progress service (sync progress, later shared with the desktop app)

- **Status:** Done: the service, the UI throttle, and the sync, installs and the check reporting to it, built
  2026-10-07; the floating progress window shows it in the mobile app since the UI redesign (2026-10-13), and in the
  desktop app, where the import's uploads report to it, since 2026-10-18
- **Origin:** user, 2026-09-25
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md), [empty-library-during-first-sync.md](empty-library-during-first-sync.md), [mobile-api-contract.md](../mobile-api-contract.md)

## What

One central service that operations report their progress to, and any UI reads: the phone's sync, installs and the
check of installed mods now, later the desktop app's imports. It is a project of its own, `AzurLaneModManager.Progress`
(plain `net10.0`, referencing Events for the event bus), so the MobileApp, the DesktopApp and the Api can all use it; only
the UI differs.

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
- **Each feature brings its own kind enum; the service takes any `Enum`.** One enum of kinds in the service would make
  it list every feature of every app. The user is not fully convinced by this either, but has no better alternative;
  look at it again when the desktop app reports progress.
- **The value is called the kind** (`Kind`, enums `...ProgressKind`), "for now" (user). It was first called the area.
  Rejected: `Task` (clashes with `System.Threading.Tasks.Task` all through the async code), `Operation` (already the
  root, `ProgressOperation`), `Stage`/`Phase` (implies an order), `Category`/`Type`/`Activity` (taken). `Job` was the
  other candidate.

## Design

In `AzurLaneModManager.Progress` (the user preferred its own project over a directory in Core):

- `IProgressService` / `ProgressService` (one per app, thread-safe, one lock):
  - `StartOperation(Enum kind, Guid? modId)` returns a `ProgressOperation`, the root group of one running
    operation. Disposing the operation ends it and removes it from the service, so `using` ends it on every path,
    including a failure.
  - `GetOperations()` and `GetOperation(Guid operationId)` return immutable `ProgressSnapshot`s.
- `ProgressGroup`: `AddGroup(Enum kind, Guid? modId)` and `AddStep(Guid? modId, string? filePath)`. Steps and groups
  can be added while the operation runs (the downloads are only known after the mod list is fetched), so a total can
  grow. The file path (since 2026-10-15) is for the progress window's detail line, see
  [progress-step-details.md](progress-step-details.md).
- `ProgressStep`: `Start()` and `Finish()`. Finishing a step that was never started is allowed (a quick step).
- The kind: a value of the reporting feature's own enum (explicit, grouped values) that names what a group is, for
  example `ModSyncProgressKind.Downloads` in ModSync or `ModInstallProgressKind.Install` in ModInstall. The service
  knows none of them. Services report facts: groups carry no display text, and the view model turns a kind into text.
- `ProgressSnapshot`: the operation's id, kind and mod id, its counts (planned, in progress, done, total) and its
  groups as snapshots in the same shape. A percentage is done / total, worked out by the UI. Each step's snapshot has
  its state, mod id, file path and the kind of its group; `CurrentStep` is the first step in progress (since 2026-10-15).
- `ProgressChanged` (an `AppEvent` on `IEventBus`): the operation's id and kind, and whether it ended. While the
  operation runs it carries no snapshot: a UI reads the snapshot when it refreshes, so building one per change is
  avoided. The event that ends it carries its last snapshot (`FinalSnapshot`, since 2026-10-15), taken under the lock
  that removes it: the service no longer lists it, and a refresh that folded the last step and the end together would
  otherwise never see how far it got (the progress window ended a sync on "234 of 235 files").

In `AzurLaneModManager.Mvvm` (plain `net10.0`, used by both apps' view models): a throttle that subscribes to
`ProgressChanged` on the publishing thread and keeps at most one main-thread refresh waiting. It is given the way to
run an action on the main thread, the same way `EventBus` is. The refresh reads the latest snapshot. However many events
arrive while it waits, the UI updates once per main-thread turn. No timers, so it is tested without delays.

The texts live in each app, next to its view models: a `readonly` dictionary from kind to text ("Downloading files"
for `ModSyncProgressKind.Downloads`). Mvvm cannot hold them, since it does not reference the features. A group with a
mod's id is shown with the mod's name, which the view model looks up in its catalog; the service never knows names.

## Where it is used

- **Sync** (`ModSyncProgressKind` in ModSync): an operation `Sync` with the groups `ModList` (one step), `Catalog` (one
  step) and `Downloads` (a step per preview and file, all added before the first download starts). The download counts
  left `ModSyncStatus`, which keeps the state, the result and the failure. Built 2026-10-07.
- **Install and uninstall** (`ModInstallProgressKind` in ModInstall): an operation per mod (`Install` or `Uninstall`,
  with the mod's id) and a step per file. Each method that does the work reports it (user): the install's operation
  starts in the install itself, once the mod is known to be fully synced, and the shared uninstall and the writing and
  deleting plan their own file steps into the group they are given. So an install that replaces conflicting mods has
  an `Uninstall` group per conflict (with its id and a step per file), and its total grows as each part starts. The
  card's activity (`ModInstallActivity`:
  Checking, CleaningUp) and its install status stay as they are; progress adds the counts. Built 2026-10-07.
- **Check of installed mods:** an operation `VerifyInstalled` with a step per mod it checks (installed, or marked as
  being installed or uninstalled), each with the mod's id. None while the game is not installed. Built 2026-10-07.
- **Later:** the desktop app's import and upload.

## Tests

`ProgressService` in `AzurLaneModManager/Tests/Shared/AzurLaneModManager.Progress.Tests` (counts, nesting, growing totals, ending, concurrent steps, the
events, two enum types with the same number told apart); the throttle with a fake main thread in
`AzurLaneModManager.Mvvm.Tests`; the sync's progress test reads the service instead of `ModSyncStatus`; install,
uninstall and the check get a test each in the ModInstall tests.

## Open points

- How the home page shows an operation (one bar, a bar per group, the plan as a list) belongs to the UI redesign
  ([main-form-ui-redesign.md](main-form-ui-redesign.md)).
