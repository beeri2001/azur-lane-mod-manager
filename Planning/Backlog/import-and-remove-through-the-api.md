# Import and remove through the Api (retire the command-line commands)

- **Status:** Done: the Api side (2026-09-26, editing 2026-10-16); the test commands moved out of the Api into
  `AzurLaneModManager.Api.PrototypingApp` (2026-10-06); the desktop client imports (2026-10-18), and edits and deletes
  (2026-10-19) through the endpoints ([../desktop-app.md](../desktop-app.md), steps 3 and 4)
- **Origin:** user, 2026-09-26 ("the import functionality is part of the intended behaviour of the suite, so it should also happen through an API")
- **Related:** [importing-into-own-project.md](importing-into-own-project.md), [delete-dangling-files-on-remove.md](delete-dangling-files-on-remove.md), [api.md](../api.md), [mobile-api-contract.md](../mobile-api-contract.md), the core use case in [../use-cases-and-epics.md](../use-cases-and-epics.md)

## What

In the intended design the DesktopApp imports a mod and uploads its metadata and file bytes to the Api. Until now mods got
into the Api only through command-line arguments in `Program.cs` (`import <format> <directory>`, which reads a directory on the
Api's own disk, and `remove "<mod name>"`), built as a stopgap to fill the real catalog.

## Decisions (user, 2026-09-26)

1. **Staged upload:** start (metadata and the files to expect), one request per file, commit; atomic, and a failed file can
   be sent again.
2. **The Api does not read directories at all.** The directory reading and the directory import live in the desktop UI, which sends the
   results to the Api. So no endpoint lists the import formats either.
3. **Everyone can write, no checks for now** (see [auth-and-pairing.md](auth-and-pairing.md)).
4. **The `import`, `formats` and `remove` commands stay as test tools** until the desktop app can do the same.
   Changed 2026-10-06 (user): they stay as test tools for building test catalogs even then, but in a console app of their
   own, `AzurLaneModManager.Api.PrototypingApp`, not in the Api; `import` uses the new importer (`ImportPlanner`) and
   `formats` is gone with the old formats (see [api.md](../api.md), "Importing mods for testing").
5. **Previews** go through their own route that mirrors the read side (`PUT .../preview` beside `GET .../preview`), not through
   the files route: a preview is not a game file (no game path, no hash) and its type is detected from its bytes.

## Done (2026-09-26)

- The endpoints (an upload is a **draft** of the mod, named so by the user): `POST /mods/drafts`,
  `PUT /mods/{id}/draft/files/{game path}`, `PUT /mods/{id}/draft/preview`, `POST /mods/{id}/draft/commit`,
  `DELETE /mods/{id}/draft` (cancel), `GET /mods/drafts` (so a client that lost the id of its draft finds it again by name)
  and `DELETE /mods/{id}`; described in [api.md](../api.md) ("Drafts: uploading and deleting mods"). The request classes are in ApiContract, so the Api and the desktop app share
  the routes; the rules live in `ModDraftService`; each endpoint is a thin class of its own.
- `ModLibraryStorage` got a stream-based `SaveFileAsync` and a `SavePreviewAsync` (PNG or JPEG only); the directory import uses
  the same code through the old path-based method.
- **Drafts are persistent, in the database** (user, 2026-09-26): a draft is a `ModDraft` row (with its files) in its own
  tables, written after every step; drafts do not expire, and the stale-directory cleanup counts their directories as pointed
  to. A draft goes away by commit (one transaction with adding the mod) or cancel. `Mod` and `ModDraft` share an abstract
  `ModMetadata`. This needed catalog schema version 3: the Api's database has to be deleted and imported again (there are
  no migrations; real migrations are an action point for later).
- Checked with a scratch client that reads the test library with the importing formats and uploads it: 62 checks (every file
  and preview byte for byte, duplicate names, unknown and escaping paths, an incomplete commit, cancel, delete, a 100 MB file
  over the server's default body limit, the draft list and resuming a draft by name), an Api restart in the middle of an
  upload, and the uploaded catalog synced to the app on MuMu like an imported one.

## Still open

- ~~**The desktop client**~~: built in the desktop app's steps 3 and 4 ([../desktop-app.md](../desktop-app.md)): the
  import screen reads a directory or a file with `ImportPlanner`, the review validates every mod before it can be
  uploaded (`ImportReviewValidator`), and `ModUploadService` uploads the accepted ones as drafts (2026-10-18); a mod's
  details page edits it (`ModEditService`) and deletes it (2026-10-19).
- ~~**Editing a mod**~~: built 2026-10-16 as an edit in steps like a draft (its details, files and preview), see
  [api.md](../api.md) ("Editing a mod").
- **Safety:** these endpoints change data and the Api has no login; the network is the trust ([auth-and-pairing.md](auth-and-pairing.md)).
- **Resuming inside one file:** an interrupted big file is sent again from the start (per-file resume is not built).
- **Abandoned drafts:** they never expire, so a client (or the user) has to cancel a draft it no longer wants; a cleanup of
  old drafts could come later if they pile up.
- **`ModImporter` (in the PrototypingApp) and `ModDraftService` overlap** (both build a mod from its files and add it to
  the catalog). Accepted for a test tool; it could use the draft service if the two drift apart.
