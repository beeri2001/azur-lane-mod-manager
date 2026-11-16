# Show the fetchable resources in maintenance

- **Status:** Done (2026-11-16)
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

## Before

- `GET /fetchable-resources/versions` listed the version each resource holds (empty while it holds none).
- `FetchableResourceRefresher` logged each fetch's `FetchableResourceOutcome`, but kept neither the outcome nor its time.
- `GET /latest-version` lists the resources that were too new at their last fetch (`TooNewResources`).

## Decided (user, 2026-11-16)

- The mod server keeps each resource's last outcome and its time in memory, and the versions route serves them.
- The desktop app's maintenance has a "Fetch now" button.
- The Android app shows none of it: maintenance is a desktop page.
- The mod server's client is renamed `GitHubFetchableResourceClient`, to tell it from the desktop app's
  `FetchableResourceClient`.

## Done

- `FetchableResourceFetchService` fetches every resource, one round at a time (a fetch asked for during a round waits
  for it, then fetches again), and keeps each resource's last fetch (`LastFetch`: outcome and time) in memory.
  `FetchableResourceRefresher` has it fetch at the start and every six hours. A resource that fails otherwise (such as
  an unusable database) is recorded as `FetchableResourceOutcome.Failed`.
- `GET /fetchable-resources/versions` also answers `LastFetches` (`FetchableResourceFetch`), and
  `POST /fetchable-resources/refresh` fetches now and answers the same once the fetches have ended.
- The desktop app's maintenance page has "Ship and character lists": each list's version and its last fetch since the
  mod server started (time and outcome, in the warning colour when the list was not taken in), and "Fetch now", after
  which the app reads the lists that changed.
- Tested in the Windows Sandbox: a fetch that could not reach the address, then "Fetch now" with the address
  reachable (one list updated, one already up to date).
