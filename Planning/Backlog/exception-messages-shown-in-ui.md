# Don't show exception messages directly in the UI

- **Status:** To do, deferred
- **Origin:** user, 2026-09-27, noticing it while testing the "close Azur Lane first" message ("It seems that
  exception messages are being displayed in the UI. This is a no-go, but we can fix this later.")
- **Related:** [[feedback-services-no-ui-coupling]] (memory: services report facts, never UI text/decisions -
  this item is that rule caught in a place it was not yet applied), [install-mods-on-the-phone.md](install-mods-on-the-phone.md)

## The problem

`ModListViewModel.SelectModAsync` and `ModDetailsViewModel.ReplaceAsync` both catch `ModInstallException` (and, since
2026-09-27, `RequiresAzurLaneInstalledException`/`RequiresAzurLaneClosedException`) and show `exception.Message`
directly as the mod's "problem" text (`ModDetailsViewModel.Problem`). That means every message these exceptions carry
is really UI copy written inside `ModInstaller`/`GameLauncher` (a service), not the view model - exactly the coupling
[[feedback-services-no-ui-coupling]] says services must not have. It works today because the messages happen to already
read like user-facing sentences, but the service layer should not be the one deciding wording, capitalization, or
phrasing the user sees.

## Direction

Map the exception **type** to a display message owned by the frontend, not the exception's own `.Message`:
- A lookup (or a `switch` on exception type) in the view model, or a small shared helper, turning
  `RequiresAzurLaneInstalledException` -> "Azur Lane is not installed.", `RequiresAzurLaneClosedException` -> "Close
  Azur Lane before installing or uninstalling mods.", a generic `ModInstallException` -> either a per-case message keyed
  by some structured reason, or (simplest) still its own message for now if `ModInstallException` stays a catch-all with
  many distinct causes - worth deciding whether `ModInstallException` itself should split into more specific types first.
- If the same mapping is useful for `DesktopApp` later (once it has its own install-adjacent flows), keep it somewhere
  shared rather than duplicated per app - flagged in the origin note ("can be shared between mobile & desktop, if
  useful"), not decided yet since `DesktopApp` has no such flow today.

## Still open

- Whether `ModInstallException` (the multi-cause catch-all used for sync/lock/write-failure messages) should be split
  into several typed exceptions first, the same way `RequiresAzurLaneInstalledException`/`RequiresAzurLaneClosedException`
  were split out, or whether it keeps a message for now and only the newer single-purpose exception types get mapped.
- Where the mapping should live (the view model itself, a small shared `Mvvm`-level helper, or per-app).
