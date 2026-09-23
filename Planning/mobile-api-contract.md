# MobileApp <-> Api contract

How `MobileApp` and `Api` talk, on top of the entities in [domain-model.md](domain-model.md) and the
discovery/trust decisions in [architecture-overview.md](architecture-overview.md).

## Direction of communication

`MobileApp` always initiates. `Api` never calls out to `MobileApp` - it doesn't need to discover it, run a
server on it, or push anything. This keeps the mobile side a plain HTTP client and matches it being the
intermittently-connected side (phone leaves the LAN, app isn't open, etc.). "What Api needs from MobileApp"
in practice means "Api needs MobileApp to eventually call back and report state", not a reverse channel.

## Local storage

- **Api**: SQLite, single file. Easy to manage, fast enough for this scale (one catalog, one or a handful
  of clients). Decided 2026-09-23 (user).
- **MobileApp**: also SQLite, but for a different purpose - a *local cache* of the catalog plus the
  device's own last-known install state, not a second source of truth. Lets the app show the catalog and
  what's installed even when the Api is unreachable (phone off the LAN), and gives it something concrete to
  diff against when it reconnects, rather than re-deriving everything from a live rescan every time.
  Decided 2026-09-23 (user).

This also answers the "does MobileApp cache a local copy" open question from
[architecture-overview.md](architecture-overview.md)'s sync model section: yes.

## What MobileApp needs from Api

1. **Catalog** - `GET /mods`: full list of `Mod` metadata (no file bytes), including each mod's current
   `DesiredInstalled`/`ActualInstalled` state. `MobileApp` diffs this against its local SQLite cache to find
   what changed.
2. **File content** - `GET /mods/{modId}/files/{fileId}`: streams one `ModFile`'s bytes (addressed by its
   own `Id`, not its path - see [domain-model.md](domain-model.md)), so `MobileApp` can write it to
   `TargetPath` via the existing `AzurLaneFileWriter_Shizuku`. Fetched on demand per file, not bundled into
   the catalog response.
3. **Preview image** - `GET /mods/{modId}/preview`: streams the mod's preview image if `HasPreviewImage` is
   true (see [domain-model.md](domain-model.md)). Same on-demand shape as file content.
4. **Discovery** - not HTTP; mDNS/DNS-SD as decided in [architecture-overview.md](architecture-overview.md).

## What Api needs from MobileApp

1. **Reconcile reports** - `POST /mods/{modId}/state` (or similar): after `MobileApp` applies or removes a
   mod's files, it reports back what actually happened (`ActualInstalled`, the hashes it wrote, when). This
   is what keeps `DesktopApp`'s view of "what's installed" honest instead of optimistic, and is also what
   `MobileApp` writes into its own local SQLite cache.
2. Nothing else - `MobileApp` doesn't need to expose anything to `Api`, since `Api` never initiates.

## What DesktopApp needs from Api

Included here since it shares the same catalog rather than a separate surface:

- `GET /mods` - same endpoint `MobileApp` uses, for browsing.
- `POST /mods` (import: metadata + upload each file's bytes), `PUT /mods/{id}`, `DELETE /mods/{id}` -
  manage the catalog.
- `PUT /mods/{id}/preview` - upload/replace the preview image.
- `PUT /mods/{id}/desired-state` - toggle install/uninstall; this is the only piece `MobileApp` later has to
  notice and act on.

## Sync flow (typical)

1. User marks a mod "installed" in `DesktopApp` -> `PUT /mods/{id}/desired-state` -> Api records
   `DesiredInstalled = true` (in its SQLite database).
2. `MobileApp` (next time it's on the LAN and open, or on a periodic check) calls `GET /mods`, diffs the
   result against its local SQLite cache, and finds a mod where desired != actual.
3. `MobileApp` downloads that mod's files (`GET /mods/{id}/files/...`) and writes them via the Shizuku
   writer.
4. `MobileApp` reports back (`POST /mods/{id}/state`) with what it actually wrote and the hashes it
   confirmed, and updates its own local SQLite cache to match.
5. `Api` updates `ActualInstalled`; `DesktopApp`'s next `GET /mods` reflects it.

Uninstall is the same shape with `DesiredInstalled = false` and `MobileApp` deleting the target files
instead (already idempotent - see the Shizuku writer's delete behavior).

## Open questions

- Push vs poll on the MobileApp side: does it check for pending desired-state changes only when the user
  opens the app, or on some background schedule? Affects how "live" the desktop -> mobile direction feels.
- Partial failure handling - a mod with 3 target files where 2 write successfully and 1 fails (disk full,
  permission, etc.). Needs a state richer than a single bool eventually, or an explicit failure state.
- Whether `GET /mods` needs to be paginated/filterable once a real catalog exists, or whether the whole
  thing is small enough to always fetch in full.
- Exact schema for MobileApp's local SQLite cache (mirrors the Api's `Mod`/`ModFile`/install-state shapes,
  but not necessarily identical - e.g. it may not need to cache file bytes at all, only hashes) - not
  designed yet.

Related: [domain-model.md](domain-model.md), [architecture-overview.md](architecture-overview.md),
[mobile-app.md](mobile-app.md), [api.md](api.md).
