# Api

## Role

Central mod-catalog service. Owns all data (the database). Both `DesktopApp` and `MobileApp` read and
write through it rather than holding their own independent copies of the truth. See
[architecture-overview.md](architecture-overview.md) for how it fits with the other two projects.

## Current state

`AzurLaneModManager.Api` is an ASP.NET Core minimal API (plain `net10.0`, so it builds for Windows and Linux; plain
`MapGet` endpoints, no endpoint framework - user's preference). **Built 2026-09-25**, verified against real mods:
- SQLite catalog through the shared `AzurLaneModManager.Data` project (the same mapping the phone uses) and the
  mod files' bytes in one folder per mod (`<data dir>/ModLibrary/<mod name> [<short id>]/...`), see "Mod file storage".
- Configuration (the `Storage` section of `appsettings.json`, all optional): `DataDirectory` (default
  `%LocalAppData%\AzurLaneModManager\Api`), and `DatabasePath` and `ModLibraryDirectory`, which default to
  `catalog.db` and `ModLibrary` inside the data directory but can each point anywhere (for example the mod files on another drive). Machine-specific values belong in
  `appsettings.Local.json` next to `appsettings.json` (optional, ignored by git); environment variables
  (`Storage__DatabasePath`) and command-line arguments (`--Storage:DatabasePath=<path>`, `--key=value` form only) work too.
  Environment variables inside a path, such as `%LocalAppData%`, are expanded. On the development PC the data
  directory is the repo's own `Data/` folder (2026-09-25), set in `appsettings.Local.json`, so it is easy to reach from
  the editor; `Data/.gitignore` ignores everything in it except itself, so the folder exists in git but its contents never
  get committed.
- The routes are defined once, as request objects in `AzurLaneModManager.Core/Requests` (`GetModsRequest`,
  `GetModRequest`, `GetModFileRequest`, `GetModPreviewRequest`, `GetIdentityRequest`, and the draft, upload and delete requests
  below): each has a route template that the
  Api maps and the actual path of one request that a client sends, so the two cannot drift apart.
- Each endpoint is in its own file in `Api/AzurLaneModManager.Api/Endpoints` (`GetModsEndpoint`, `GetModEndpoint`,
  `GetModFileEndpoint`, `GetModPreviewEndpoint`); `ModEndpoints` only registers them. The database mapping in
  `AzurLaneModManager.Data` is likewise one `IEntityTypeConfiguration` class per entity (`Configurations/`).
- Read endpoints: `GET /mods`, `GET /mods/{modId}`, `GET /mods/{modId}/files/{fileId}` (streams the file, supports
  range requests) and `GET /mods/{modId}/preview`; 404 for unknown ids. A downloaded file was byte-identical to the
  original (same SHA-256). `GET /` returns the app name, which is how the apps check that an address is the Api.
- **Stale directories** (`GetStaleDirectoriesEndpoint`, `DeleteStaleDirectoriesEndpoint`): `GET /stale-directories` lists
  the directories directly inside the mod library that no mod in the catalog points to and that nothing has written to for
  10 minutes (`ModLibraryStorage.StaleAfter`): what an interrupted import or remove leaves behind. Each entry is a name, a
  file count and a size (the server's path is not exposed). `DELETE /stale-directories` deletes them; the request carries
  nothing, the Api decides itself, and it deletes exactly what the `GET` lists (both use `FindStaleDirectories`), so calling
  it can only do what it is meant to. A directory that cannot be deleted (a file in use) is reported with its reason and
  does not stop the others (`DeleteStaleDirectoriesResult`). The 10 minutes protect an import that is still running: its
  directory exists before its catalog entry does. A directory that was only partly deleted counts as recently written (deleting
  a file updates it), so it is listed again once it has been quiet for 10 minutes. These are the Api's first endpoints that
  delete anything, and like all of them they have no login (see
  [Backlog/auth-and-pairing.md](Backlog/auth-and-pairing.md)).
- **Drafts: uploading and deleting mods** (built 2026-09-26, for the desktop app; `Api/AzurLaneModManager.Api/Drafts` and
  the `...ModDraft...`/`UploadMod...`/`DeleteMod` endpoints). The Api never reads folders over HTTP: the desktop UI reads a
  folder (with the formats in `AzurLaneModManager.Importing`) and sends the result. A mod is first a **draft** that is filled
  in steps, so it is atomic and a failed file can be retried without starting over. The draft's id is the id the mod gets,
  so the draft lives under the mod's own route, `/mods/{modId}/draft`:
  1. `POST /mods/drafts` with `ModDraftStart` (name, category, subcategory, ship, tags, description, authors, source, the
     game paths of the files to expect, and whether a preview follows) answers `201` with the id the mod will get,
     a plain GUID as JSON. `409` when a mod with that name exists or is being drafted; `400` for no name, no
     category, no files, a game path that leaves the mod's folder, or the same path twice.
  2. `PUT /mods/{modId}/draft/files/{game path}` streams one announced file as the body (no size limit; the Api hashes
     while it writes, into the mod's folder in the library) and answers `200` with a `ModDraftFile` (game path, SHA-256,
     length), so the client can compare the hash with its own. The path is matched ignoring letter case; sending a file
     again replaces it; `400` for a file that was not announced. `PUT /mods/{modId}/draft/preview` does the same for the
     preview (PNG or JPEG only, kept as `preview.<extension>`, no hash, `204`), and only when the draft announced one. (The
     routes have no `/upload` at the end: the PUT is the upload, and nothing can follow the catch-all game path.)
  3. `POST /mods/{modId}/draft/commit` checks that every announced file (and the preview) has arrived and adds the mod
     to the catalog: `201` with the `Mod`, or `409` naming what is missing (or when the name was taken in the meantime).
  `DELETE /mods/{modId}/draft` cancels a draft and deletes what it received. `DELETE /mods/{modId}` deletes a mod: its
  files first, and when one cannot be deleted (in use) the mod stays in the catalog and the answer is `409`, so it can be sent
  again; `404` for an unknown mod. A mod exists in the catalog only after the commit. Drafts are **kept in the catalog
  database**, in their own tables (`ModDrafts`, `ModDraftFiles`, apart from `Mods` and `ModFiles`), so a draft survives an Api
  restart and waits until it is committed or cancelled; drafts never expire. `Mod` and `ModDraft` share their description
  through an abstract `ModMetadata` (mapped as table per concrete type), so no query for mods can return a draft, and the
  stale-directory cleanup counts a draft's folder as pointed to, like a mod's. The commit is one database transaction: the mod
  is added and the draft removed together. `GET /mods/drafts` lists the drafts (`ModDraft`: the metadata, the announced files
  with their hashes once they have arrived, the preview state, the last activity), the one active last first. A client that lost the answer to
  `start` (or restarted) finds its draft again by name, sends the files that are still missing and commits. The requests are
  `StartModDraftRequest`, `GetModDraftsRequest`, `UploadModDraftFileRequest`, `UploadModDraftPreviewRequest`,
  `CommitModDraftRequest`, `CancelModDraftRequest` and `DeleteModRequest` in Core. Like all endpoints they have no login:
  everyone who can reach the Api can write (decided 2026-09-26, see [Backlog/auth-and-pairing.md](Backlog/auth-and-pairing.md)).
  Checked with a scratch client that read the test library with the importing formats and uploaded it (62 checks: hashes,
  previews, the failure cases above, a 100 MB file, cancel and delete, the draft list and finding a draft again), by
  restarting the Api in the middle of a draft, and by syncing the uploaded catalog to the app on MuMu. The checks are listed
  in [Backlog/api-draft-tests.md](Backlog/api-draft-tests.md), for when they become real tests.
- Not built: editing a mod (`PUT /mods/{id}`), auth (none by decision). Not planned: a desired-state or reconcile
  endpoint - install state is entirely the phone's own (decided 2026-09-26), so no such endpoint is coming;
  see [domain-model.md](domain-model.md)'s "Install state" and [mobile-api-contract.md](mobile-api-contract.md).

### Networking and discovery (built 2026-09-25, on the `feature/api-discovery` branch)

- The Api listens on **every network interface** (so the phone can reach it) on a **fixed port from the
  configuration**: `Api:Port`, default 5050 (`ApiDiscovery.DefaultPort` in Core). Decided with the user.
- It advertises itself with mDNS/DNS-SD as `_azurlanemodmanager._tcp` (`ApiAdvertiser`, package
  `Makaretu.Dns.Multicast.New`, chosen over the unmaintained original `Makaretu.Dns.Multicast` 0.27 from 2019). The
  advertisement carries the real port. It advertises only the addresses of networks that have a gateway, because
  advertising every adapter's address also lists the virtual ones (Hyper-V, WSL, Docker, VPN) that a phone cannot
  reach (seen on the first phone test); the phone also tries every advertised address. If advertising fails the Api
  logs a warning and keeps serving.
- The phone (`ApiDiscoveryService`, Android `NsdManager`) browses for that service. At the same time it tries the
  address the user typed last time and asks the gateway at the default port (two or three probes, no measurable load; on an
  emulator the gateway is the host computer). If mDNS finds nothing within 3 seconds (a router that blocks multicast, or the
  Api is not on the gateway) it also asks every other address on its own /24 at the default port. It accepts only an address
  that answers like the Api. A manually typed address is the last resort and is remembered. Verified: on the MuMu emulator
  (mDNS does not work there) the Api is found through the gateway `10.0.2.2` right when the app starts (2026-09-26; before
  that it needed the 3-second delay and the scan), and on the real phone (Samsung, Android 16) through mDNS at the PC's LAN
  address (2026-09-25). Not verified yet: the fallback scan on a real phone, and Linux (see the Pi reminder in the notes).
- **Known limit:** the fallback scan only tries the default port, so a changed `Api:Port` is found through mDNS or
  the manual address only.
- **Firewall:** the Api never changes it. `dotnet run --project Api/AzurLaneModManager.Api -- firewall` prints the
  rules for the current OS (Windows `netsh`, Linux `ufw`/`firewalld`). On Windows the first run also shows the
  system's "allow this app" prompt, and a network marked "Public" blocks incoming connections unless allowed.
  **Not verified on a default Windows install:** on the development PC the Public profile's default for incoming
  connections was changed to Allow, so the phone got through without any prompt or rule; the prompt and the `firewall`
  command still need testing on a PC with default settings.
- **Running the Api on another machine** (a Raspberry Pi or a home server, so it is always available) is expected to
  be a real setup, for the user as well as other users, so keep it working: the data (database, mod files, previews) lives where the Api runs, and the `import`
  command reads folders on that machine, so mods would have to be copied there or uploaded from the desktop app
  (upload endpoints are not built yet). A phone on the same Wi-Fi finds it with mDNS; the fallback scan covers only the
  phone's own /24; the emulator cannot find a machine other than its host without a typed address.

### Importing mods (command line, a test tool)

The code that reads mods from folders lives in its own project, `AzurLaneModManager.Importing` (split out 2026-09-26):
the formats and the types that describe what they find, with no storage or database. Since 2026-10-04 it also holds
the new importer, `ImportPlanner` ([importer.md](importer.md)); the commands below still use the old formats
(`Importing.Formats`). The Api keeps `ModImporter`, which
stores a mod's files in the library and adds it to the catalog. Decided 2026-09-26: the Api will not read folders over HTTP
at all; the desktop UI reads the folder (with the formats) and sends the mods to the Api, see
[the import backlog item](Backlog/import-and-remove-through-the-api.md). Until the desktop app can do that, the commands stay
as test tools:

`dotnet run --project Api/AzurLaneModManager.Api -- import <format> <folder>` reads a folder of mods, copies the
files into the library while hashing them, and adds the mods to the catalog; running it again skips mods whose
name is already in the catalog. `-- formats` lists the formats, and `-- remove "<mod name>"` takes a mod out of
the catalog and deletes its stored files.

**Lenient, but not too lenient** (user, 2026-09-25): formats ignore harmless things (loose notes and images, files
with an extension, empty folders, odd casing, version and region subfolders) but a folder that is *wrong* is not
imported and comes back as a validation error: the import prints `INVALID (not imported): <folder>: <reason>`, still
imports the rest of the pack, and ends with exit code 1 so it cannot be missed. For `typed-bundles` a mod is invalid
when a folder with files in it is not a game folder (the allow-list is in the format, taken from the game's own
`AssetBundles`: `live2d`, `painting`, `paintingface`, `paintings`, `shipyardicon`, `spinepainting`, `loadingbg`,
`herohrzicon`, `squareicon`, `storyicon`), so typos such as `shipyardicom`, `pantingface` and `ive2d backup`
are rejected, and when a type folder has subfolders of its own (such as the nested `paintingface/texture2d` in
`Scylla Bathed in the Limelight`). A folder with nothing to import is only noted, not an error. There is no standard mod layout (and the user
arranged the PC library themselves), so each layout is a small `IModFolderFormat` class and the format is chosen
by name; add a class and register it in `Program.cs` when a new layout turns up. Formats so far:
- `typed-bundles`: `<mod folder>/<bundle type>/<bundle files>`, for example
  `Amagi(CV) - Throne of Fallen Petals Mod [live2d]/live2d/tiancheng_cv_2`. A mod folder is a folder whose
  subfolders all hold only files (or that has a game folder in it). Target path = `AssetBundles/<bundle type>/<file>`,
  trailing `[tags]` become the mod's tags (a `live2d` or `dynamic` tag sets the subcategory of a `skin`; without
  a tag it is inferred: `live2d` for a `live2d` folder, `dynamic` for spinepainting, else `static`; a mod that only
  has `loadingbg` files is a `loading-screen`, or a `login-screen` when its name or file starts with "login"), the text before " - " becomes
  the ship name, folders named like a version or region (`v1`, `JPCN`, `Global`) are named after their parent
  (`Baltimore Evening Breeze Minuet v1`), and files with an extension or of size 0 are ignored.
  **One mod folder is one `Mod`, with one `ModFile` per bundle file across all its type folders**: verified
  on a real multi-type mod (minori's `Amagi (CV) Throne of Fallen Petals`: one mod with 7 files, in `painting`,
  `paintingface` and `shipyardicon`). Every mod imported from `Download 2026-09-16` has a single file, because
  those folders hold a single bundle. The preview is an image in the mod folder: images named like a preview
  (`p`, `preview`, `*-pic`) win, otherwise the smallest image, because a folder can also hold the full artwork
  (18 MB there) and the preview is synced to the phone for every mod.
  **Decided 2026-09-25 (user):** the same skin can be spread over sources (the Download folder has that Amagi
  skin's `live2d` only, the minori one has its `painting`/`shipyardicon`), and they stay **two separate mods**:
  mods from different packs are never merged at import. Later the application should be able to *recognize* that
  two mods belong to the same skin, and to *consolidate* mods when a pack isn't grouped per ship/skin; both are
  left for later (see the epics table). Candidate hook for the recognition, not decided: their `ModFile` target
  paths name the same skin's bundles (`tiancheng_cv_2` in both), which ties in with `SkinFileId` and the
  character/skin catalog.
- `loading-backgrounds`: loose files such as `bg_10` and `login`, each its own mod, targeting
  `AssetBundles/loadingbg/<file>` (category `login-screen` for names starting with "login", else
  `loading-screen`). The location comes from the game's own files: `loadingbg/bg_10` and `loadingbg/login` exist
  there. Not yet confirmed in the game itself (note `bg_10` also exists as an unrelated `gallerypic/bg_10`).

Import is a command, not an HTTP endpoint, on purpose: with no authentication, an endpoint that reads a folder
path would let anyone on the network make the Api read arbitrary folders and serve them back. Uploading mod
bytes from the desktop app does not have that problem, and is built (see "Drafts: uploading and deleting mods" above).

The in-game mod types the user means (2026-09-25): live2d skin, dynamic skin, static skin, loading background and
login screen. They are stored as a `Category` (`skin`, `loading-screen`, `login-screen`) and, for skins, a
`SubCategory` (`live2d`, `dynamic`, `static`), so the apps can filter on either level. The catalog has several of
each, and no other in-game mod type turned up in the user's sources.

The catalog database has a schema version and no migrations yet: the Api refuses to start on a database of another
version, with a message to delete it and import again (see [domain-model.md](domain-model.md)). Version 3 (the drafts
tables) needed exactly that, and the real catalog has to be recreated once; real migrations are an action point for later. The read endpoints
return both `category` and `subCategory`.

Real data imported so far (2026-09-25), kept small for testing (the user does not want everything imported): the
115 mods (2.75 GB) of `Third Party Mods/Discord/Download 2026-09-16` (70 `live2d`, 45 `dynamic`), the three
login/background files of `Discord/Small Files`, and one example of each structure found in `AL Modpack v0.92`
and `minori_uwu - f95zone` (20 mods, about 250 MB: static skins with `painting`/`paintingface`/`shipyardicon`
in their combinations, live2d and dynamic combinations, the extra `herohrzicon`/`squareicon` folders, version and
region subfolders, a spinepainting-only mod, and two loading-screen mods). The catalog is now 138 mods and 204
files, 14 with previews, 17 with several files. The rest of the modpack and the 62 GB minori collection are not
imported; the modpack also has structures the format rejects on purpose (typo'd folders, nested `texture2d`,
`.rar` archives), which would each need a fix in the pack or a new format.

## Responsibilities (target)

- Own and serve the mod catalog: metadata in SQLite, plus the actual mod files themselves (on disk under
  the Api's control) - see [domain-model.md](domain-model.md) for the entities and
  [mobile-api-contract.md](mobile-api-contract.md) for the endpoints.
- Advertise itself on the local network via mDNS/DNS-SD so the MobileApp can discover it automatically.
- Serve both clients over the same API surface - no separate desktop/mobile-specific endpoints unless a
  real need for that split shows up.

## Database

SQLite, single file. Decided 2026-09-23 (user): easy to manage, fast enough at this scale (one catalog,
a handful of clients at most). Holds `Mod`/`ModFile` metadata only - never the file bytes themselves.

## Mod file storage

The Api keeps every mod's files in **one folder of its own** in the mod library (decided 2026-09-25, user), so a
mod can be moved as a whole. The layout is defined once, in `AzurLaneModManager.Core.Mods.ModFolderLayout`, and the phone
uses exactly the same one:

```
<mod library>/
    Amagi - Throne of Fallen Petals [3f9a12bc]/     <- the mod's name, and the first 8 characters of its id
        live2d/tiancheng_cv_2                        <- the game path relative to AssetBundles
        painting/tiancheng_cv_2
        shipyardicon/tiancheng_cv_2
        preview.png                                  <- the preview image, named for what it really is
```

- Inside a mod's folder the files sit at their `TargetPath` **without the `AssetBundles` level** (nothing outside
  `AssetBundles` is of interest); the subfolders are the game's own.
- The folder name is the mod's name (readable when browsing; characters that are not allowed in file names on
  Windows are replaced, and the name is cut at 80 characters) plus the start of its id, which keeps two mods with the
  same name apart. The folder follows the name, so it has to be renamed when a mod is renamed (the phone does that
  when it syncs a renamed mod; the Api has no rename yet).
- A path that would leave the mod's folder (`..`) is refused. The catalog still identifies files by `ModFile.Id`, and
  clients never see the physical path: they use `GET /mods/{modId}/files/{fileId}` (see
  [mobile-api-contract.md](mobile-api-contract.md)) and the Api finds the file from the mod's folder and the file's
  `TargetPath`. Removing a mod deletes its whole folder; a failed import deletes what it copied so far.
- Configuration: `Storage:ModLibraryDirectory` (default `<data dir>/ModLibrary`). There is no separate previews folder
  any more.
- **No migration:** a library made before this layout (files kept flat, named by their id, and a separate previews folder)
  is not converted (user's decision, 2026-09-25): delete the Api's data directory and import again.

Implemented 2026-09-25.

## Open questions

- Process model: does the Api run as a background/tray service that starts independently of the
  DesktopApp, or does the DesktopApp launch/own the Api process?
- Versioning/migration story for the catalog schema once it exists.
- Whether the Api computes `ContentHash` itself on upload (authoritative) or trusts a client-supplied hash
  and just verifies it - leaning authoritative (Api always hashes what it actually stored) but not decided.
