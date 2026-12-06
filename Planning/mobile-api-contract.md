# MobileApp <-> Api contract

How `MobileApp` and `Api` talk, on top of the entities in [domain-model.md](domain-model.md) and the
discovery/trust decisions in [architecture-overview.md](architecture-overview.md).

## Direction of communication

`MobileApp` always initiates. `Api` never calls out to `MobileApp` - it doesn't need to discover it, run a
server on it, or push anything. This keeps the mobile side a plain HTTP client and matches it being the
intermittently-connected side (phone leaves the LAN, app isn't open, etc.). The traffic is one-directional:
`MobileApp` reads the catalog and its files; it never reports anything back. **Install state is entirely the
phone's own** (decided 2026-09-26, user): the Api and `DesktopApp` have no say over which mods are installed,
so there is nothing for `MobileApp` to call back about.

## Local storage

- **Api**: SQLite, single file. Easy to manage, fast enough for this scale (one catalog, one or a handful
  of clients). Decided 2026-09-23 (user).
- **MobileApp**: also SQLite, but for a different purpose - a *local cache* of the catalog (a mirror of the Api's, not a
  second source of truth for the catalog itself) plus the phone's own install state, which is not a cache of anything: the
  phone is the only place install state exists at all. Lets the app show the catalog and what's installed even when the
  Api is unreachable (phone off the LAN), and gives it something concrete to diff against when it reconnects, rather than
  re-deriving everything from a live rescan every time. Decided 2026-09-23 (user).

This also answers the "does MobileApp cache a local copy" open question from
[architecture-overview.md](architecture-overview.md)'s sync model section: yes.

## What MobileApp needs from Api

1. **Catalog** - `GET /mods`: full list of `Mod` metadata (no file bytes). The Api's `Mod` carries an `InstallState` too
   (a mapping detail shared with the phone's own database), but the Api never fills it in meaningfully and `MobileApp`
   ignores it, using its own local install state instead. `MobileApp` diffs the catalog against its local SQLite cache to
   find what changed.
2. **File content** - `GET /mods/{modId}/files/{fileId}`: streams one `ModFile`'s bytes (addressed by its
   own `Id`, not its path - see [domain-model.md](domain-model.md)), so `MobileApp` can write it to
   `TargetPath` via the existing `ShizukuAzurLaneFileWriter`. Downloaded per file during sync (the phone
   keeps the full library locally, see the sync flow below), not bundled into the catalog response.
3. **Preview image** - `GET /mods/{modId}/preview`: streams the mod's preview image if `HasPreviewImage` is
   true (see [domain-model.md](domain-model.md)). Same per-file shape as file content, also downloaded during
   sync and cached on the phone. **Card image** (2026-10-20) - `GET /mods/{modId}/card-image`: the card's part of the
   preview as a small image of its own, when `HasCardImage` is true; the phone's cards show it instead of the whole
   preview, which only its details page shows (enlarged by `PreviewPlacement.DetailsZoom`).
4. **Ships** (2026-10-23) - `GET /ships`: the game's ships with their skins and the data's version. Fetched when
   `GET /fetchable-resources/versions` (2026-11-06) shows another version of them, checked when the Api is found and
   when the library is synced by hand, apart from the mods' sync, and kept in a ship catalog of the phone's own when it is another version (or the phone's copy had unknown values),
   so the ships' names show without the Api (see [api.md](api.md), "Ship catalog").
5. **Discovery** - not HTTP; mDNS/DNS-SD as decided in [architecture-overview.md](architecture-overview.md).

## What Api needs from MobileApp

Nothing. `MobileApp` never reports install state back - there is no endpoint for it, and none is planned. `DesktopApp`
never shows "what's installed on the phone" for the same reason: it has no way to know, by design.

The phone sends files only for one thing (2026-11-30): the modded game files no library mod has, when the user sends
them for import (`PUT /game-file-import/files/{game path}`, see [api.md](api.md), "Pending import of game files"), with
the game's own layout files of their paintings as reference files for the previews (`PUT
/game-file-import/references/{game path}`). Before sending, it reads the mod server's free disk space. They are files to
import, not install state.

## What DesktopApp needs from Api

Included here since it shares the same catalog rather than a separate surface:

- `GET /mods` - same endpoint `MobileApp` uses, for browsing.
- `POST /mods` (import: metadata + upload each file's bytes), `PUT /mods/{id}`, `DELETE /mods/{id}` -
  manage the catalog.
- `PUT /mods/{id}/preview` - upload/replace the preview image.

Nothing here touches install state; `DesktopApp` has no way to install, uninstall, or even see what is installed.

The pending import of game files (2026-11-30): `GET /game-file-import` lists the files the phone sent,
`GET /game-file-import/files/{game path}` downloads one, and `POST /game-file-import/delete` deletes those the desktop
app imported or discarded.

## Sync flow (typical)

1. `MobileApp` (next time it's on the LAN and open, or on a periodic check) calls `GET /mods` and syncs
   **everything**: it diffs the result against its local SQLite cache and downloads every new or changed
   file (`GET /mods/{id}/files/...`, checked against `ContentHash`) and preview image into its own local mod
   storage, and removes local copies of mods deleted on the Api (a mod that may still be in the game stays,
   marked as deleted on the mod server, until it is uninstalled; 2026-11-16). Decided 2026-09-25 (user): the phone holds
   the full library so it can switch mods with the Api unreachable - see [mobile-app-ui.md](mobile-app-ui.md).
2. The user taps a mod's card on the phone. `MobileApp` installs or uninstalls it immediately, from its
   **local** copy, via the Shizuku writer - no Api involved at any point, and nothing is queued or reported
   anywhere else. See [install-mods-on-the-phone.md](Backlog/install-mods-on-the-phone.md) for the built
   installer (overlap handling, verifying what is really installed, uninstall letting the game re-download
   its own genuine bundle).

Only step 1 needs the Api. Since `DesktopApp` cannot set a desire for the phone to pick up, there is no
"who wins" conflict to resolve for install state - that whole class of conflict does not exist here. (A
metadata conflict - the desktop and the phone both editing the same mod's data - is a separate, still-open
question; see "Change tracking and conflicts" in [domain-model.md](domain-model.md).)

## Built so far (2026-09-25, install feature 2026-09-26/27)

The Api-to-phone direction of the sync: `ModSyncService` on the phone finds the Api (see [api.md](api.md)), reads
`GET /mods`, adds/updates mods whose `Revision` differs and removes mods the Api no longer has, except an installed one, which
stays marked as deleted on the mod server until it is uninstalled (the phone's own install
state is kept when a mod is updated), then downloads every card image, preview image and mod file that is not on the
phone yet, in that order (an updated mod's images are fetched again). Images and mod files go through one download path: the request object (from `AzurLaneModManager/Shared/AzurLaneModManager.ApiContract/Requests`, the
same route definitions the Api maps its endpoints from), streamed to a temporary file, checked against `ContentHash`
when there is one (previews have none), and moved into place. Files live in the app's own storage
(`ModLibrary/<mod name> [<short id>]/...`, the same per-mod directory layout as the Api's library, see [api.md](api.md)). A failed download does not stop the others and is tried again by the next
sync. A file already on the phone only counts as present when its size matches `ContentLength`, and a failed or
interrupted download deletes its temporary file. Verified on the MuMu emulator with a small test catalog (37 checks,
all passing): fresh sync with matching hashes; a second sync that changes nothing; a mod removed and one added on the
Api; a changed mod (new revision and file content); a file the Api cannot serve (404) and one whose bytes do not match
its hash (refused, nothing left behind, the retry completes); a truncated local file downloaded again; the Api stopped
in the middle of a 400 MB download; the Api stopped altogether (the cached library still shows); repeated taps on the
chip; and 12 mods with 14 MB previews (they render, scrolling is fine, about 85 MB Java heap). Not verified: the real
phone, and a full-size catalog (about 2.75 GB). Known limits: a same-size corruption of a local file is not noticed,
there is no resuming of a half-downloaded file, and a mod without a card image yet still has its full-size preview
decoded on its card. Not built yet: metadata conflicts, progress in bytes, a manual "sync now"
outside the home page's sync card (a chip until 2026-10-13).

Since 2026-10-07 the sync reports facts instead of text: a `ModSyncStatus` with its state, the counts of a finished
sync (`ModSyncResult`) and why it failed (`ModSyncFailure`: no Api found, Api unreachable, an error
status, an unreadable answer, the Api cannot open its catalog (503, since 2026-11-06), a local storage failure, the
phone's own catalog refused, some files failed, some mods skipped, or unexpected). Since 2026-11-30 the sync checks the
whole mod list before it changes anything on the phone: a mod with a file path that leaves its directory is skipped (a
new one is not added, a changed one stays at the version the phone has), the other mods sync, and the sync ends as
"some mods skipped" with their count ([sync-checks-the-answer-first.md](Backlog/sync-checks-the-answer-first.md)). Its progress goes to the
progress service ([central-progress-service.md](Backlog/central-progress-service.md)): the mod list, the catalog and a
step per download, all planned before the first download starts. The app makes the texts: the home page's sync card
for how a sync ended, and `ProgressTexts` for the floating progress window while it runs.
The `ModSync` project is plain `net11.0`, and xUnit tests run it against the real Api in-process
(`AzurLaneModManager/Tests/MobileApp/AzurLaneModManager.MobileApp.ModSync.Tests`, see [automated-tests.md](Backlog/automated-tests.md)). On Android
the `HttpClient` reports an Api it cannot reach as a `WebException` (Android's own handler), not an
`HttpRequestException`, so the sync treats both as an unreachable Api.

The other direction - installing and uninstalling on the phone - is built (`ModInstaller`) and entirely local, per the
decision above: nothing is pushed from the desktop, and nothing is reported back. Tested with two real mods (a live2d
skin and a login screen) installed and uninstalled through the app's own UI on MuMu, each verified byte-for-byte against
its source and confirmed rendering correctly in the game. See
[install-mods-on-the-phone.md](Backlog/install-mods-on-the-phone.md).

## Open questions

- Push vs poll on the MobileApp side for the catalog sync itself: does it check for changes only when the user
  opens the app, or on some background schedule? Affects how "live" the desktop -> mobile direction feels for
  new/changed mods (install state has no such question any more, since it never crosses the Api at all).
- Whether `GET /mods` needs to be paginated/filterable once a real catalog exists, or whether the whole
  thing is small enough to always fetch in full.
- MobileApp's local SQLite cache: the catalog part is built (the shared `Mod`/`ModFile`/install-state models
  mapped by `ModCatalogDbContext` in the shared `AzurLaneModManager.Mods.Data`; file bytes and preview images live as
  files on the phone, not in SQLite), migrated like the Api's (see [domain-model.md](domain-model.md)). Still open:
  the sync markers per mod.
- How changes flow in each direction and how conflicts are detected: `Mod.LastChangedAt` for display, the
  last-known file hashes, and an `Api` revision counter (decided) - see "Change tracking and conflicts" in
  [domain-model.md](domain-model.md). Conflicts are never resolved silently; the user chooses. Still needs
  concrete endpoints: a phone-to-Api way to push a changed mod (metadata and file bytes), and a way for the
  Api to reject a push whose base revision is stale (which is what surfaces the conflict).
- Sync size/progress/resume behavior for a full-library sync - storage limits and optimizations are
  explicitly deferred (2026-09-25, user), see [mobile-app-ui.md](mobile-app-ui.md).

Related: [domain-model.md](domain-model.md), [architecture-overview.md](architecture-overview.md),
[mobile-app.md](mobile-app.md), [api.md](api.md).
