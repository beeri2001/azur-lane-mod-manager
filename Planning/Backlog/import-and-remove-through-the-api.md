# Import and remove through the Api (retire the command-line commands)

- **Status:** To do (design open)
- **Origin:** user, 2026-09-26 ("the import functionality is part of the intended behaviour of the suite, so it should also happen through an API")
- **Related:** [importing-into-own-project.md](importing-into-own-project.md), [delete-dangling-files-on-remove.md](delete-dangling-files-on-remove.md), [api.md](../api.md), [mobile-api-contract.md](../mobile-api-contract.md), the core use case in [../use-cases-and-epics.md](../use-cases-and-epics.md)

## What

In the intended design the DesktopApp imports a mod and uploads its metadata and file bytes to the Api. Today mods get into
the Api only through command-line arguments in `Program.cs`: `import <format> <folder>` reads a folder on the Api's own disk,
and `remove "<mod name>"` deletes a mod. Those were built as a stopgap to fill the real catalog, and there are no upload
endpoints. The commands should become Api endpoints, so the desktop app (and later anything else) can do the same over
HTTP, and the command-line commands can go.

`formats` (lists the import formats) and `firewall` (prints how to open the port) only print help; they can stay as commands
or become small endpoints (for example `GET /import-formats`).

## Open points

- **What the upload looks like:** the client sends a mod's metadata and its files (multipart, or a metadata call followed by
  one request per file), and the Api hashes while it stores them (`ModLibraryStorage.SaveFileAsync` already does that).
  Large files and resuming an interrupted upload.
- **Where the folder formats run:** the folder formats (`TypedBundleFoldersFormat`, `LoadingBackgroundFilesFormat`) read a
  folder on the machine that runs them. Either the desktop app reads the folder on the user's PC and uploads the result
  (the formats then live with the desktop app, or in the importing project, see
  [importing-into-own-project.md](importing-into-own-project.md)), or the Api offers an endpoint that imports a folder on its
  own disk (useful when the Api runs on a Pi or home server and the mods are already there).
- **Remove:** for example `DELETE /mods/{id}`, with the files-first order already in place.
- **Editing:** renaming a mod and changing its metadata (the Api already handles a renamed mod's folder when the catalog
  changes).
- **Safety:** these endpoints change data, and the Api has no login (the network is the trust). See
  [auth-and-pairing.md](auth-and-pairing.md). The stale-directory cleanup endpoint is the first one that deletes.
- **Concurrent imports:** an import creates a mod's folder before its catalog entry exists; the stale-directory guard (only
  directories nothing has written to for 10 minutes) exists because of that.
