# Central progress service (sync progress, later shared with the desktop app)

- **Status:** Design open, not built
- **Origin:** user, 2026-09-25; to be done on its own branch later
- **Related:** [main-form-ui-redesign.md](main-form-ui-redesign.md), [empty-library-during-first-sync.md](empty-library-during-first-sync.md), [mobile-api-contract.md](../mobile-api-contract.md)

## What

One central service that operations report their progress to, and any UI reads: the phone's sync now, later the desktop
app's imports and installs. It lives in `AzurLaneModManager.Core` (no UI or platform dependencies), so the Api, the phone
and the desktop app share it; only the UI differs (or even that can be shared).

**Progress is counted in files/steps, not bytes** (user). The sync's initial part, which only says "Syncing..." today,
must report progress too.

## Option A: phases

The service holds operations, each with a state and a current phase (a name, with an optional "done of total"). Simple, but
the total is only known inside a phase.

## Option B: planned steps in groups (the user's idea, preferred by me)

Every unit of work is registered with the service up front as a *planned* operation (each file download, each Api call,
each catalog step), inside a *group* (groups can nest: Sync, then Catalog / Library / Downloads).

- An operation goes planned, then in progress, then done. Only these three states: the user decided that a "skipped" state
  is not needed and that progress does not report the end result, only how far along things are.
- The result and any error stay with the operation that owns them, for example the sync's own message. A step that fails
  counts as finished for the progress, so the bar can still reach 100%, unless the user decides otherwise.
- The service calculates the percentage per group and in total from the leaves.
- The user sees the whole plan at the start and watches it fill up.

Option A is a special case of B (a group of identical steps).

## Open points

- Work that is only known later (the download list exists only after the catalog is fetched) is added to its group when it
  becomes known, so the total can grow.
- Every step counts the same by default (a 400 MB file weighs like a preview), with an optional weight per step as a later
  extension (not bytes for now).
- Whether a step may also report a fraction ("50%") while in progress, in addition to planned / in progress / done (the user
  is unsure; it can be added later without changing the rest).
- The service must be thread-safe and coalesce events (hundreds of steps per second must not flood the UI). Hundreds of
  step objects per sync is fine at this size.
- The user was "not really sure" that B is better, so confirm the choice before building.

## Where it would be used

The home page chip would read the service instead of a text string. Today `ModSyncService` only counts finished files
(correct, verified on the real catalog) and exposes a text message. The event bus (`IEventBus`) is the way progress changes
would reach the UI.
