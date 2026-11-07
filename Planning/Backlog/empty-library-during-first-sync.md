# Empty library during a long first sync

- **Status:** Decided (2026-09-26): stays as it is; the floating progress window of the UI redesign (2026-10-13) shows
  the sync's progress meanwhile
- **Origin:** user, 2026-09-25 ("not right now, not yet sure how we would like to design that")
- **Related:** [central-progress-service.md](central-progress-service.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [reload-library-after-sync.md](reload-library-after-sync.md)

## What

The library reloads when a sync ends, but on the first sync of a large catalog (several gigabytes, which take minutes to
download) an open library stays empty until the very end, although the mods are already in the local catalog after the
sync's catalog step.

## Decision (user, 2026-09-26)

For now it is fine for the mod library to be empty (or to say something like "Syncing mods...") while the first sync runs.
Telling the user how far the sync is comes from the central progress service
([central-progress-service.md](central-progress-service.md)), which is planned separately; nothing is built for this item.

## Options that were considered (not done)

- Reload after the catalog step (before the file downloads).
- And/or show the mods as they arrive.
- How a card whose files are still downloading should look: a progress state, greyed out, not installable yet.

Pick this up again together with the central progress service and the main-form redesign, if the empty library turns out to
bother users.

Update 2026-10-08: the UI redesign shows the sync's progress in the floating progress window on every page, the library
included ([main-form-ui-redesign.md](main-form-ui-redesign.md)), which covers telling the user how far the first sync is.
The mod cards themselves show no download progress.
