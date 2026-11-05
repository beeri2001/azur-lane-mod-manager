# Phone storage limits and sync optimization

- **Status:** Deferred
- **Origin:** user, 2026-09-25 ("handle later")
- **Related:** [mobile-app-ui.md](../mobile-app-ui.md)

## What

The phone syncs the full library, which can be several gigabytes. Limits, eviction
and free-space handling are explicitly left for later.

## Known limits today

- No resume of partial downloads.
- A same-size corruption of a local file is not detected.
- No check of free space before a big sync.
