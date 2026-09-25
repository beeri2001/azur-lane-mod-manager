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
   `TargetPath` via the existing `AzurLaneFileWriter_Shizuku`. Downloaded per file during sync (the phone
   keeps the full library locally, see the sync flow below), not bundled into the catalog response.
3. **Preview image** - `GET /mods/{modId}/preview`: streams the mod's preview image if `HasPreviewImage` is
   true (see [domain-model.md](domain-model.md)). Same per-file shape as file content, also downloaded during
   sync and cached on the phone.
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
2. `MobileApp` (next time it's on the LAN and open, or on a periodic check) calls `GET /mods` and syncs
   **everything**: it diffs the result against its local SQLite cache and downloads every new or changed
   file (`GET /mods/{id}/files/...`, checked against `ContentHash`) and preview image into its own local mod
   storage, and removes local copies of mods deleted on the Api. Decided 2026-09-25 (user): the phone holds
   the full library so it can switch mods with the Api unreachable - see [mobile-app-ui.md](mobile-app-ui.md).
3. For each mod where desired != actual, `MobileApp` applies it from its **local** copy via the Shizuku
   writer - no Api needed for this step.
4. `MobileApp` records the result in its local SQLite cache immediately, and reports it back
   (`POST /mods/{id}/state`, what it actually wrote and the hashes it confirmed) as soon as the Api is
   reachable - possibly later than the change itself.
5. `Api` updates `ActualInstalled`; `DesktopApp`'s next `GET /mods` reflects it.

Steps 2 and 4's report need the Api; step 3 does not. A toggle made on the phone while offline sets
`DesiredInstalled` locally and is applied immediately, then pushed to the Api on the next connection - which
makes "who wins" if the desktop changed the same mod meanwhile a real conflict question (see below).

Uninstall is the same shape with `DesiredInstalled = false` and `MobileApp` deleting the target files
instead (already idempotent - see the Shizuku writer's delete behavior). A character's "default" state needs
no stored file: deleting the modded file makes the game re-download its own genuine copy.

## Built so far (2026-09-25)

The Api-to-phone direction of the sync: `ModSyncService` on the phone finds the Api (see [api.md](api.md)), reads
`GET /mods`, adds/updates mods whose `Revision` differs and removes mods the Api no longer has (the phone's own install
state is kept when a mod is updated), then downloads every preview image and every mod file that is not on the phone yet.
Previews and mod files go through one download path: the request object (from `AzurLaneModManager.Core/Requests`, the
same route definitions the Api maps its endpoints from), streamed to a temporary file, checked against `ContentHash`
when there is one (previews have none), and moved into place. Files live in the app's own storage
(`ModLibrary/<mod name> [<short id>]/...`, the same per-mod folder layout as the Api's library, see [api.md](api.md)). A failed download does not stop the others and is tried again by the next
sync. A file already on the phone only counts as present when its size matches `ContentLength`, and a failed or
interrupted download deletes its temporary file. Verified on the MuMu emulator with a small test catalog (37 checks,
all passing): fresh sync with matching hashes; a second sync that changes nothing; a mod removed and one added on the
Api; a changed mod (new revision and file content); a file the Api cannot serve (404) and one whose bytes do not match
its hash (refused, nothing left behind, the retry completes); a truncated local file downloaded again; the Api stopped
in the middle of a 400 MB download; the Api stopped altogether (the cached library still shows); repeated taps on the
chip; and 12 mods with 14 MB previews (they render, scrolling is fine, about 85 MB Java heap). Not verified: the real
phone, and a full-size catalog (about 2.75 GB). Known limits: a same-size corruption of a local file is not noticed,
there is no resuming of a half-downloaded file, and full-size previews are downloaded and decoded as they are (a
thumbnail from the Api would be lighter). Not built yet: pushing changes from the phone, the reconcile report,
conflicts, progress in bytes, a manual "sync now" outside the home page chip.

## Open questions

- Push vs poll on the MobileApp side: does it check for pending desired-state changes only when the user
  opens the app, or on some background schedule? Affects how "live" the desktop -> mobile direction feels.
- How **Broken install** (some of a mod's files written, some failed) is represented in the reconcile report
  (`POST /mods/{modId}/state`): the state itself is decided (see [domain-model.md](domain-model.md)), but the
  report needs to carry which files succeeded/failed.
- Whether `GET /mods` needs to be paginated/filterable once a real catalog exists, or whether the whole
  thing is small enough to always fetch in full.
- MobileApp's local SQLite cache: the catalog part is built (the shared `Mod`/`ModFile`/install-state models
  mapped by `ModCatalogDbContext` in the shared `AzurLaneModManager.Data`; file bytes and preview images live as
  files on the phone, not in SQLite). Still open: the sync markers per mod and real schema migrations
  (`EnsureCreated` is used for now).
- How changes flow in each direction and how conflicts are detected: `Mod.LastChangedAt` for display, the
  last-known file hashes, and an `Api` revision counter (decided) - see "Change tracking and conflicts" in
  [domain-model.md](domain-model.md). Conflicts are never resolved silently; the user chooses. Still needs
  concrete endpoints: a phone-to-Api way to push a changed mod (metadata and file bytes), and a way for the
  Api to reject a push whose base revision is stale (which is what surfaces the conflict).
- Sync size/progress/resume behavior for a full-library sync - storage limits and optimizations are
  explicitly deferred (2026-09-25, user), see [mobile-app-ui.md](mobile-app-ui.md).

Related: [domain-model.md](domain-model.md), [architecture-overview.md](architecture-overview.md),
[mobile-app.md](mobile-app.md), [api.md](api.md).
