# Phone storage limits and sync optimization

- **Status:** Deferred
- **Origin:** user, 2026-09-25 ("handle later")
- **Related:** [mobile-app-ui.md](../mobile-app-ui.md)

## What

The phone syncs the full library (the test library is about 6.3 GB; the real catalog is 138 mods, 2.9 GB). Limits, eviction
and free-space handling are explicitly left for later.

## Known limits today

- No resume of partial downloads.
- A same-size corruption of a local file is not detected.
- No check of free space before a big sync.
