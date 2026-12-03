# "Tap to retry" on the library sync does not search for the mod server

- **Status:** Open
- **Origin:** found 2026-12-03, while writing the feature pages
- **Related:** [sync-when-the-api-host-is-off.md](sync-when-the-api-host-is-off.md)

## What

When the Android app has no mod server, its library sync card says "No mod server found · tap to retry". A tap fails the
same way at once: only the mod server card starts a new search. Read in the code.

## Cause

The sync card's command (`MainViewModel.SyncAsync`) runs `ModSyncService.SyncAsync`, which fails with `NoApiFound`
without a connected mod server. `MobileApiDiscovery.Start` is only called by the mod server card and at the start.

## Open points

- Let a tap search first when the last sync failed with `NoApiFound`. A found mod server starts the sync by itself.
- Or leave "tap to retry" out of that text, and point to the mod server card instead.
