# Don't show exception messages directly in the UI

- **Status:** Done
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

## Done (2026-09-27)

Both open questions were decided by the user and built:

- `ModInstallException` was split into typed exceptions, the same way `RequiresAzurLaneInstalledException`/
  `RequiresAzurLaneClosedException` were: `ModConflictException` (carries the conflicting `Mod`s), `ModBusyException`,
  `ModNotFullySyncedException`, `ModInstallFailedException` and `ModUninstallFailedException` (write/delete failures,
  cancellation mid-operation, and a failed "is the game running" check). An initial version used one
  `ModOperationFailedException` with a `ModOperationKind` enum instead of the last two - the user asked whether
  splitting it further would let the enum go, and it did cleanly: every throw site already statically knew which
  operation it was for except the shared "is the game running" check, which moved its wrapping into `InstallAsync`/
  `UninstallAsync` themselves instead of taking the kind as a parameter. None of these exceptions carry their own
  display text in `.Message` anymore - it exists only for logs/diagnostics. Every one of them also carries the `Mod`
  it happened for (a follow-up the user asked about: without it, nothing about the exception says which mod failed,
  which matters for logging and for any future caller outside a screen already scoped to one mod). `EnterExclusiveAsync`
  took the one change needed to make this always available: it locks a list of `Mod`s now instead of bare `Guid`s, so
  the busy one can be named too. All of MobileApp's exceptions (including the two `Requires*` ones) live in a new
  top-level `Exceptions/` directory, sibling to `Services`/`ViewModels`/`Pages` - the user asked for this once they were
  no longer directly under `Services/`.
- The mapping lives in a new shared type, `ExceptionMessages` (`AzurLaneModManager.Mvvm`): a small registry from
  exception type to display text (or a `Func<TException, string>` for text built from the exception's own properties),
  with a fallback message for anything unregistered. `MobileApp` owns one instance of it,
  `ModInstallExceptionMessages.Map` (`MobileApp/Services`), listing every exception `ModInstaller` can throw. Both
  `ModListViewModel.SelectModAsync` and `ModDetailsViewModel.ReplaceAsync` now call `.Describe(exception)` instead of
  reading `.Message`. `ModConflictException`'s conflicts are also now threaded through to the mod-details page's
  "Replace ... and install" offer even on the rarer path where the installer's own check (not the view model's
  pre-check) is what caught the conflict - previously that path showed the problem text but not the replace button.

Wording was picked quickly since [review-all-texts.md](review-all-texts.md) covers a proper pass over every string
in the app later - not final.

## Still open

- `ModListViewModel.InstallAsync` still builds its own "not fully synced" and "conflict" text directly (not through
  `ModInstallExceptionMessages.Map`) for the common path where it checks these itself before calling `ModInstaller`,
  rather than waiting to catch `ModNotFullySyncedException`/`ModConflictException`. That is legitimately
  view-model-owned text, not the coupling this item was about, but it means the same situation can show slightly
  different wording depending on which of the two code paths caught it. Worth unifying through the same map later,
  not done now.
