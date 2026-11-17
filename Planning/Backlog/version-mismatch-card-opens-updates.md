# The mod server card opens the updates on "Version mismatch"

- **Status:** Done (2026-11-17)
- **Origin:** user, 2026-11-17 ("when the android app's mod-server card says 'version mismatch' tapping it should go to
  the 'updates' page, not retry")
- **Related:** [mobile-app-ui.md](../mobile-app-ui.md), [update-check.md](update-check.md),
  [version-match-check.md](version-match-check.md)

## What

When the mod server card on the Android app's home page says "Version mismatch · Update apps", a tap should open the
settings scrolled to the Updates row, the way it already does when the update check has a notice. Today the tap
searches for the mod server again, which finds the same server with the same other version.

## Where

`MainViewModel.TapApiCardAsync` in the mobile app: it opens the settings only for `ApiDiscoveryState.Found` with a
notice from the update check, and otherwise starts a new search. `ApiDiscoveryState.OtherVersion` should take the
first path (`UpdateCardViewModel.RequestShow`, then the settings page).

## Things to check

- What the Updates row says when the update check has nothing newer: the mismatch can also come from a mod server that
  is older than the app, or one built from another commit during development.

## Done (2026-11-17)

- What the Updates row said was the catch: the update check asks GitHub through the mod server, and the search kept no
  Api of another version, so the row stayed on "Not checked yet". The user: the routes an update needs work across
  versions ([version-match-check.md](version-match-check.md)), and the search comes up with a single Api and says when
  it is of another version.
- The search state keeps the Api that answered (`ApiSearchState.AnsweringApi`, also on `IApiDiscovery` and
  `ApiDiscoveryStateChanged`): on `Found` it is also the `Api`, on `OtherVersion` only the answering one, so nothing
  that uses `Api` (the library, the sync, an upload) ever uses a mod server of another version. Both discoveries keep
  the first Api of another build that answered a search, and report it with `TryReportOtherVersion` (and a typed
  address with `ReportOtherVersion`).
- The update check (`UpdateCheckService`, and the Updates row's "check again" in `UpdateCardViewModel`) asks the
  answering Api.
- The mod server card, in both apps (user, 2026-11-17: the desktop card too), opens the settings scrolled to the
  Updates row on "Version mismatch" (`MainViewModel.TapApiCardAsync`, `ModServerCardViewModel.OpenAsync`), instead of
  searching again.
