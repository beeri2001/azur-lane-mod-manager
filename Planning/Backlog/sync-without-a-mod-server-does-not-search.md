# "Tap to retry" on the library sync does not search for the mod server

- **Status:** Built (2026-12-03), tried in the app
- **Origin:** found 2026-12-03, while writing the feature pages
- **Related:** [sync-when-the-api-host-is-off.md](sync-when-the-api-host-is-off.md)

## What

When the Android app has no mod server, its library sync card says "No mod server found · tap to retry". A tap fails the
same way at once: only the mod server card starts a new search. Read in the code.

## Cause

The sync card's command (`MainViewModel.SyncAsync`) runs `ModSyncService.SyncAsync`, which fails with `NoApiFound`
without a connected mod server. `MobileApiDiscovery.Start` is only called by the mod server card and at the start.

## Done

- `MainViewModel.TapSyncCardAsync` starts a new search when the last one ended without a mod server. A mod server found
  then starts the sync by itself.
