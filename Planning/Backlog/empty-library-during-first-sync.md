# Empty library during a long first sync

- **Status:** Design open, not built
- **Origin:** user, 2026-09-25 ("not right now, not yet sure how we would like to design that")
- **Related:** [central-progress-service.md](central-progress-service.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [reload-library-after-sync.md](reload-library-after-sync.md)

## What

The library reloads when a sync ends, but on the first sync of the full catalog (138 mods, about 2 minutes to download
2.9 GB) an open library stays empty until the very end, although the mods are already in the local catalog after the
sync's catalog step.

## Options to consider

- Reload after the catalog step (before the file downloads).
- And/or show the mods as they arrive.
- How a card whose files are still downloading should look: a progress state, greyed out, not installable yet.
