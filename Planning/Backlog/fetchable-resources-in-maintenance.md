# Show the fetchable resources in maintenance

- **Status:** Open (idea, not planned yet)
- **Origin:** user, 2026-11-16, while testing a release: its mod server had no ship or character list, because the
  fetch from GitHub failed, and nothing said so except that the import had no ships
- **Related:** [../api.md](../api.md) ("Fetchable resources"), [../desktop-app.md](../desktop-app.md),
  [library-storage-in-maintenance.md](library-storage-in-maintenance.md),
  [apps-follow-the-mod-servers-ship-list.md](apps-follow-the-mod-servers-ship-list.md),
  [release-structure.md](release-structure.md)

## What

The desktop app's maintenance page gets a section for the mod server's fetchable resources (the ship list and the
character list), showing for each:

- the version the mod server holds, or that it holds none yet;
- when it was last fetched, and how that fetch ended: updated, already current, not reachable, not valid, or too new
  for this version of the suite;
- possibly a way to fetch them again now, instead of waiting for the next refresh (every six hours).

## Why

A fetch that fails is only logged by the mod server. The user sees it only indirectly: the import has no ships to
choose from, or the update check says GitHub cannot be reached. A new mod server that never fetched its lists (no
internet, a firewall, or the repository not reachable) cannot import well, and the user has no way to tell why.

## Now

- `GET /fetchable-resources/versions` lists the version each resource holds (empty while it holds none).
- `FetchableResourceRefresher` logs each fetch's `FetchableResourceOutcome`, but keeps neither the outcome nor its time.
- `GET /latest-version` lists the resources that were too new at their last fetch (`TooNewResources`).

## To decide

- Whether the mod server keeps the last outcome and its time per resource (in memory, or stored), and which route
  serves it: the versions route, or a new one.
- Whether a "fetch now" belongs in the apps at all, or only in the mod server's tray.
- Whether the Android app shows any of it.
