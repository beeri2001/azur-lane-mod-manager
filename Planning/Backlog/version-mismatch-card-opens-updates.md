# The mod server card opens the updates on "Version mismatch"

- **Status:** Open (2026-11-17)
- **Origin:** user, 2026-11-17 ("when the android app's mod-server card says 'version mismatch' tapping it should go to
  the 'updates' page, not retry")
- **Related:** [mobile-app-ui.md](../mobile-app-ui.md)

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
