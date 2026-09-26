# Reload the mod library when a sync finishes

- **Status:** Done (2026-09-25); the scroll position is kept since 2026-09-26, see [keep-scroll-position-on-reload.md](keep-scroll-position-on-reload.md)
- **Origin:** user, 2026-09-25
- **Related:** [empty-library-during-first-sync.md](empty-library-during-first-sync.md)

## What

The library page used to read the local catalog only when it appeared, so mods that a sync added, changed or removed while
it was open only showed the next time.

## Done

`ModListViewModel` subscribes to `SyncStateChanged` on the event bus and reloads when the sync ends (`Synced` or
`Failed`); the search and filters are kept. Verified on MuMu and on the phone (an open library went from 5 to 4 mods when
the sync ended).
