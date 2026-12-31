# Api

## Role

Central mod-catalog service. Owns all data (the database). Both `DesktopApp` and `MobileApp` read and
write through it rather than holding their own independent copies of the truth. See
[architecture-overview.md](architecture-overview.md) for how it fits with the other two projects.

## Current state

`AzurLaneModManager.Api` is an ASP.NET Core minimal API (plain `net11.0`, so it builds for Windows and Linux; plain
`MapGet` endpoints, no endpoint framework - user's preference). **Built 2026-09-25**, verified against real mods:
- SQLite catalog through the shared `AzurLaneModManager.Mods.Data` project (the same mapping the phone uses) and the
  mod files' bytes in one directory per mod (`<data dir>/ModLibrary/<mod name> [<short id>]/...`), see "Mod file storage".
- Configuration (the `Storage` section of `appsettings.json`, all optional): `DataDirectory` (default
  `%LocalAppData%\AzurLaneModManager\Api\Data`, from the Api project's `Company` and `Product` through the shared
  `AppStorageSettings`, which builds the desktop app's the same way; since 2026-10-18, before that
  `%LocalAppData%\AzurLaneModManager\Api`), and `DatabasePath`, `ModLibraryDirectory`, `ShipDatabasePath` (since
  2026-10-23), `CharacterDatabasePath` (since 2026-11-15) and `UpdatesDirectory` (since 2026-11-17), which default to
  `catalog.db`, `ModLibrary`, `ships.db`, `characters.db` and `Updates` inside the data directory but can each point
  anywhere (for example the mod files on another drive). A relative path in a `Storage` setting is read from the
  program's directory, not the current directory (since 2026-11-16): a release sets `DataDirectory` to `..\ApiData`,
  next to its `Api` directory ([Backlog/release-structure.md](Backlog/release-structure.md)). Machine-specific values belong in
  `appsettings.Local.json` next to `appsettings.json` (optional, ignored by git); environment variables
  (`Storage__DatabasePath`) and command-line arguments (`--Storage:DatabasePath=<path>`, `--key=value` form only) work too.
  Environment variables inside a path, such as `%LocalAppData%`, are expanded. On the development PC the data
  directory is the repo's own `Data/` directory (2026-09-25), set in `appsettings.Local.json`, so it is easy to reach from
  the editor; `Data/.gitignore` ignores everything in it except itself, so the directory exists in git but its contents never
  get committed.
- The routes are defined once, as request objects in `AzurLaneModManager/Shared/AzurLaneModManager.ApiContract/Requests` (`GetModsRequest`,
  `GetModRequest`, `GetModFileRequest`, `GetModPreviewRequest`, `GetIdentityRequest`, and the draft, upload and delete requests
  below): each has a route template that the
  Api maps and the actual path of one request that a client sends, so the two cannot drift apart.
- The server itself (its settings, services and endpoints) is built by `ApiServer` (2026-10-16): `Program` runs it from
  the command line, and another program can run it in its own process with `StartAsync` and `StopAsync`. That is how the
  Windows tray program runs it (see below). Both read the settings files from the running program's own directory (since
  2026-12-22; before that, `Program` read them from the current directory, and missed them when a systemd service
  started it from another one). With `dotnet run` those are the copies in the build output, so a change to a settings file
  in the project counts from the next build.
- **The Windows tray program** (`AzurLaneModManager.Api.Tray`, built 2026-10-16; WinForms, `net11.0-windows`, so the Api
  itself stays cross-platform): runs the Api in its own process, with its settings files read from the tray program's
  own directory. Only one runs per Windows session (`SingleInstanceGate`, a named mutex): a second start exits at once.
  Its tray icon's tooltip says whether the Api runs, and on which port; when it cannot start, a notification says why
  (the port is in use, or something else). The right-click menu's first line shows the same state as the tooltip
  (2026-11-15). A double-click opens the desktop app; the right-click menu has "Open the
  desktop app", "Start with Windows", "Open settings file", "Restart" and "Stop" (which stops the Api and ends the
  program). In a release, the menu also has "Update", enabled once a newer release's zip is ready; it asks for the same
  update as `POST /server/update`. "Open settings file" opens the `appsettings.json` next to the program in the editor Windows has for it
  (chosen over `appsettings.Local.json` because it lists every setting with its default; an update carries it over to
  the new version); when Windows has no program for `.json` files, or the file is missing, Explorer opens its
  directory instead, with the file selected when it is there. "Restart" stops the Api and builds a new one, which reads the settings files again; it is
  greyed out while the Api starts, and after the first restart it reads "Restart (last: 2026-01-01 23:59:59)", so a
  restart that changes nothing still shows (2026-11-15; an italic note, drawn by a renderer of the menu's own, drew
  over itself and was dropped). On Linux there is no tray: the settings file is edited by hand and the
  Api restarted as it was started (for example `systemctl restart`), or through `POST /server/restart` (see "Stop and
  restart" below), which also works for a mod server on another machine. The desktop app offers it in its settings since 2026-11-30
  ([desktop-app.md](desktop-app.md), [Backlog/restart-mod-server-remotely.md](Backlog/restart-mod-server-remotely.md)). The desktop app is looked
  for one directory up, as a build has them, and else in `..\DesktopApp`, as a release has them (`DesktopAppLocator`); when it is not there, the menu item is greyed
  out. Starting with Windows is a value under the current user's `Run` registry key (`WindowsStartupEntry`, in
  `AzurLaneModManager.WindowsStartup` since 2026-10-17, as the desktop app's settings switch the same entry); it counts
  only when it starts this copy of the program. Its icon is the suite's, from its own `appicon.ico`
  with every size, embedded and shown at Windows' small icon size ([Backlog/app-icon.md](Backlog/app-icon.md)).
- Each endpoint is in its own file in `AzurLaneModManager/Api/AzurLaneModManager.Api/Endpoints`, grouped by feature like
  the requests (`Mods`, `Drafts`, `Edits`, `Ships`, `StaleDirectories`); `ModEndpoints` only registers them. The database mapping in
  `AzurLaneModManager.Mods.Data` is likewise one `IEntityTypeConfiguration` class per entity (`Configurations/`).
- Read endpoints: `GET /mods`, `GET /mods/{modId}`, `GET /mods/{modId}/files/{fileId}` (streams the file, supports
  range requests), `GET /mods/{modId}/preview` and `GET /mods/{modId}/card-image` (since 2026-10-20); 404 for unknown
  ids, and for an image the mod does not have. `GET /mods/{modId}/directory` (`GetModDirectoryRequest`, since 2026-11-09)
  returns a `ModDirectoryInfo`: the mod's directory in the library and the Api's machine name, so the desktop app opens
  the directory in Explorer only when the Api runs on the same machine. A downloaded file was byte-identical to the
  original (same SHA-256). `GET /` returns the app name, which is how the apps check that an address is the Api.
  `GET /version` (`GetVersionRequest`, since 2026-10-21) returns an `ApiVersion` with the commit the Api was built from
  (`AppBuild.Commit`, which the build writes after the "+" of the informational version); an app only uses an Api of
  its own commit ([Backlog/version-match-check.md](Backlog/version-match-check.md)).
  `GET /latest-version?commit=…` (`GetLatestVersionRequest`, since 2026-10-21) answers a `LatestVersion`: the suite's
  latest release on GitHub and how the Api's build and the given commit compare with it, and since 2026-11-06 which
  fetched files are too new for the Api (see "Fetchable resources"); the Api is the only part of
  the suite that asks GitHub, and keeps the answer for six hours ([Backlog/update-check.md](Backlog/update-check.md)).
  Since 2026-11-17 it also keeps the release GitHub gave last, with its files and the comparisons GitHub made with it,
  in `Updates\latest-release.json` (`KeptReleaseStore`); while GitHub cannot be reached (a network failure, a timeout,
  a failure on GitHub's side or a rate limit) it answers that release as `Found`, with `KeptReleaseFoundAt` saying when
  GitHub last gave it, and compares builds only from the kept comparisons. With no repository set, a repository GitHub
  does not show, or a tag GitHub does not have, it stays `Unreachable`; when GitHub answers without a release (no
  release any more, a repository it does not show, a tag it does not have) the kept release is deleted
  ([Backlog/self-update.md](Backlog/self-update.md)).
  Since 2026-11-17 the Api also offers the kept release's files (`ReleaseFileService`): `LatestVersion.Files` gives
  each kind's size, SHA-256 digest and state (`NotDownloaded`, `Downloading`, `DownloadFailed`, `Ready`), and
  `GET /release-files/{kind}` (`GetReleaseFileEndpoint`, `GetReleaseFileRequest`) serves a ready file with ranges and
  its digest as the `ETag` (a resumed request whose `If-Range` names another digest gets the whole file); a file not
  ready is answered 503 with its `ReleaseFileStatus` and its download starts, and a kind the release does not have is
  404. `ReleaseFileDownloader` downloads a file into `Updates\Files\<digest>.downloading` with its own `HttpClient`
  (failing after a minute without data, not after a fixed time for the whole file), stops past the listed size, checks
  the size and the digest, and only then names it `Updates\Files\<digest>` (`ReleaseFileStorage`). The files, those
  of every system (`ReleaseFileKinds`), are downloaded as soon as the Api's own build is behind the release, unless
  `Updates:DownloadReleaseFiles` is `false`; then a file is downloaded when an app first asks for it. A file whose
  download failed is tried again when it is asked for or GitHub gives the release again. Only the latest
  release's files are kept: an older release's are deleted as soon as a newer one is known, and all of them when the
  kept release is deleted.
  These four routes stay the same in every version, so an app can ask them of an Api of another version: they are
  only ever added to.
- **Stop and restart** (`StopServerEndpoint`, `RestartServerEndpoint`, 2026-11-17): `POST /server/stop`
  (`StopServerRequest`) and `POST /server/restart` (`RestartServerRequest`) answer 202 at once and ask the program the
  server runs in to end it (`ServerEndingService`; the first request counts). The server stops once the requests in
  progress have finished. On a stop the program ends: the tray program as through its menu's "Stop", and `Program`
  with exit code 0, so systemd with `Restart=on-failure` leaves it stopped. On a restart the program builds a new
  server, which reads the settings again: the tray program as through its menu's "Restart", and `Program` in its own
  process, without a service manager. Nothing on the network can start a stopped server again. There is no auth yet:
  any device on the network can stop or restart it, as it can use every other route
  ([Backlog/auth-and-pairing.md](Backlog/auth-and-pairing.md)). Both routes stay the same in every version too, so an
  app can stop or restart a mod server of another version, as it will ask it to update
  ([Backlog/self-update.md](Backlog/self-update.md)). The tests run the endpoints on a test server of their own: the
  tests' host runs `Program`, which would act on the request.
- **Update** (`UpdateServerEndpoint`, 2026-11-17): `POST /server/update` (`UpdateServerRequest`) answers 501 when the
  program the server runs in cannot update itself (`ServerHost.CanUpdateItself`: only the tray program of a release,
  with its launcher one directory up, and `Program` in a Linux release when its start script started it), 409 when the
  latest release is not newer than the Api's build or the file the program updates itself from is not ready
  (`ServerHost.UpdateFileKind`: the Windows zip for the tray program, the `tar.gz` of its own system for `Program`), and
  otherwise 202, and asks that program to update
  (`ServerUpdateService`; the first request counts). With a 409 for a newer release it also starts that file's download
  (2026-12-22), since no app may ask for it when `Updates:DownloadReleaseFiles` is `false`. The tray program unpacks its part of the zip into `Update\Api\`
  while the server runs on (`ReleaseZipUnpacker`; one unpacking at a time, also across a restart), starts the new
  launcher with `--apply-update` and ends; when that fails, it says so in a notification, keeps running, and follows a
  later request. A swap that was cut off and not finished yet (its journal is still in `Update\Api\`) is left alone.
  On Linux (2026-12-22) `Program` does the same through `StandaloneServerUpdater` (`ReleaseTarUnpacker`): it logs a
  failure instead of showing it, and ends with exit code 75, after which the start script
  `azurlanemodmanager-api.sh` swaps in the new version and starts it. A release's `Program` that was started directly
  hands over to that script first (`StandaloneRelease.Factory.FindSkippedStartScript`, `LinuxProcessReplacer`).
  This route stays the same in every version too; no auth yet, as for every other route. Its tests run through the
  tests' host, since `Program` only follows an update request when the start script started it.
- **Ships** (`GetShipsEndpoint`, since 2026-10-23): `GET /ships` (`GetShipsRequest`) answers a `ShipData`, the game's
  ships with their skins and the version of that data; see "Ship catalog" below.
- **Characters** (`GetCharactersEndpoint`, since 2026-11-15): `GET /characters` (`GetCharactersRequest`) answers a
  `CharacterData`, the game's characters that are not ships with their paintings and outfits and the version of that
  data; see "Character catalog" below.
- **Fetchable resource versions** (`GetFetchableResourceVersionsEndpoint`, since 2026-11-06):
  `GET /fetchable-resources/versions` (`GetFetchableResourceVersionsRequest`) answers a `FetchableResourceVersions`,
  the version each fetchable resource holds by its file name (empty before its first fetch), so an app can tell that
  a resource changed without reading it, and since 2026-11-16 `LastFetches`: how each resource's last fetch ended
  (`FetchableResourceFetch`: a `FetchableResourceFetchOutcome` and the time), for the resources fetched since the Api
  started; see "Fetchable resources" below.
- **Refresh the fetchable resources** (`RefreshFetchableResourcesEndpoint`, since 2026-11-16):
  `POST /fetchable-resources/refresh` (`RefreshFetchableResourcesRequest`) fetches every resource now, after a round
  that runs already, and answers the same `FetchableResourceVersions` once the fetches have ended.
- **Refresh the outdated fetchable resources** (`RefreshOutdatedFetchableResourcesEndpoint`, since 2026-12-24):
  `POST /fetchable-resources/refresh-outdated` (`RefreshOutdatedFetchableResourcesRequest`) does the same for only the
  resources that were not fetched in the last five minutes, for an app that is about to use them; it answers at once when
  there are none and no round runs already. An app that stops waiting does not end the fetch: the Api finishes it.
- **Stale directories** (`GetStaleDirectoriesEndpoint`, `DeleteStaleDirectoriesEndpoint`): `GET /stale-directories` lists
  the directories directly inside the mod library that no mod in the catalog points to and that nothing has written to for
  10 minutes (`ModLibraryStorage.StaleAfter`): what an interrupted import or remove leaves behind. Each entry is a name, a
  file count and a size (the server's path is not exposed). `DELETE /stale-directories` deletes them; the request carries
  nothing, the Api decides itself, and it deletes exactly what the `GET` lists (both use `FindStaleDirectories`), so calling
  it can only do what it is meant to. A directory that cannot be deleted (a file in use) is reported by name (why is logged) and
  does not stop the others (`DeleteStaleDirectoriesResult`). The 10 minutes protect an import that is still running: its
  directory exists before its catalog entry does. A directory that was only partly deleted counts as recently written (deleting
  a file updates it), so it is listed again once it has been quiet for 10 minutes. These are the Api's first endpoints that
  delete anything, and like all of them they have no login (see
  [Backlog/auth-and-pairing.md](Backlog/auth-and-pairing.md)).
- **Library storage** (`GetLibraryStorageEndpoint`, `GetDiskSpaceEndpoint`, since 2026-11-15): `GET /library-storage`
  answers a `LibraryStorageInfo`, the size of every file in the mod library (mods, previews, edits and stale directories,
  `ModLibraryStorage.MeasureLibraryBytes`) with the space on its disk; `GET /disk-space` answers only the space
  (`DiskSpaceInfo`: free and total bytes), which is quick, for the desktop app's import review to ask every few seconds.
  The disk is the one the library's own path is on (`DriveInfo` of that path: on Linux the mount it is on, not the one at
  "/"); when it cannot be read (on Windows, a library on a network share) both numbers are null. See
  [Backlog/library-storage-in-maintenance.md](Backlog/library-storage-in-maintenance.md).
- **Drafts: uploading and deleting mods** (built 2026-09-26, for the desktop app; `AzurLaneModManager/Api/AzurLaneModManager.Api/Drafts` and
  the `...ModDraft...`/`UploadMod...`/`DeleteMod` endpoints). The Api never reads directories over HTTP: the desktop UI reads a
  directory (with the formats in `AzurLaneModManager.Importing`) and sends the result. A mod is first a **draft** that is filled
  in steps, so it is atomic and a failed file can be retried without starting over. The draft's id is the id the mod gets,
  so the draft lives under the mod's own route, `/mods/{modId}/draft`:
  1. `POST /mods/{modId}/draft` with `ModDraftStart` (name, category, subcategory, ship, description, authors,
     source, the game paths of the files to expect, whether a preview and a card image follow, and the preview's
     placement) opens the draft and answers `201`.
     The client chooses the id the mod will get (since 2026-10-18; before that it was `POST /mods/drafts`, answering
     with an id the Api chose), so it knows the draft also when the answer never arrived, and can cancel it or send the
     start again: a draft with that id and name is that start's, and the answer is `200`. `409` when a mod with that
     name exists or is being drafted, or the id is another draft's or a mod's; `400` for an empty id, no name, no
     category, no files, a game path that leaves the mod's directory, or the same path twice.
  2. `PUT /mods/{modId}/draft/files/{game path}` streams one announced file as the body (no size limit; the Api hashes
     while it writes, into the mod's directory in the library) and answers `200` with a `ModDraftFile` (game path, SHA-256,
     length), so the client can compare the hash with its own. The path is matched ignoring letter case; sending a file
     again replaces it; `400` for a file that was not announced. `PUT /mods/{modId}/draft/preview` does the same for the
     preview (PNG or JPEG only, no size limit either, kept as `preview.<extension>`, no hash, `204`), and only when the
     draft announced one; a preview can be larger than the web server's default limit of 30 MB too (seen 2026-10-18). (The
     routes have no `/upload` at the end: the PUT is the upload, and nothing can follow the catch-all game path.)
     `PUT /mods/{modId}/draft/unused-files/{path}` does the same for one of the unused files the start announced
     (`ModDraftStart.UnusedFilePaths`, since 2026-10-28: files that came with the mod but are never installed, at their
     path inside the mod's directory), answering a `ModDraftUnusedFile`. They are kept in the mod's `unused` directory
     (`ModDirectoryNames.UnusedDirectoryName`, which no game path may start with), and the start answers `400` for a
     path that is empty or leaves that directory, or the same path twice ignoring letter case
     (`UploadModDraftUnusedFileRequest`). `GET /mods/{modId}/unused-files/{fileId}` gives one back
     (`GetModUnusedFileRequest`); the phone never asks for them, as they are not installed.
  `PUT /mods/{modId}/draft` with a `ModDraftStart` changes a draft's details after its start (since 2026-10-21, so a
     client can go on with a draft after the mod changed): checked as a start is, `204`. A file still announced keeps
     what arrived for it (its path matched ignoring letter case), a new one is missing until it is sent, and one no
     longer announced goes with what arrived for it; so do a preview and a card image no longer announced. A new name
     must not be a mod's or another draft's (`409`) and renames the draft's directory. `404` for an unknown draft;
     `409` while a file of it is being received, or it is being committed or changed (`UpdateModDraftRequest`).
  3. `POST /mods/{modId}/draft/commit` checks that every announced file and unused file (and the preview) has arrived and adds the mod
     to the catalog: `201` with the `Mod`, or `409` with what is missing as a list named `missing` in the problem answer
     (game paths, unused files' paths, `preview`, `card`), or when the name was taken in the meantime.
  A refused draft or edit request answers with its status and no text (since 2026-11-05): `ModDraftService` and
  `ModEditService` name the reason (`ModDraftRefusal`, `ModEditRefusal`), and the endpoints (`ModDraftEndpoint`,
  `ModEditEndpoint`) choose the status for it. No answer carries an exception's message: a file that could not be
  deleted, copied or changed is logged on the Api, and the answer only says that it failed.
  `DELETE /mods/{modId}/draft` cancels a draft and deletes what it received. `DELETE /mods/{modId}` deletes a mod: its
  files first, and when one cannot be deleted (in use) the mod stays in the catalog and the answer is `409`, so it can be sent
  again; `404` for an unknown mod. A mod exists in the catalog only after the commit. Drafts are **kept in the catalog
  database**, in their own tables (`ModDrafts`, `ModDraftFiles`, `ModDraftUnusedFiles`, apart from `Mods`, `ModFiles` and
  `ModUnusedFiles`), so a draft survives an Api
  restart and waits until it is committed or cancelled; drafts never expire. `Mod` and `ModDraft` share their description
  through an abstract `ModMetadata` (mapped as table per concrete type), so no query for mods can return a draft, and the
  stale-directory cleanup counts a draft's directory as pointed to, like a mod's. The commit is one database transaction: the mod
  is added and the draft removed together. `GET /mods/drafts` lists the drafts (`ModDraft`: the metadata, the announced files
  with their hashes once they have arrived, the preview state, the last activity), the one active last first. A client that lost the answer to
  `start` (or restarted) finds its draft again by its id, sends the files that are still missing and commits. The requests are
  `StartModDraftRequest`, `UpdateModDraftRequest`, `GetModDraftsRequest`, `UploadModDraftFileRequest`, `UploadModDraftPreviewRequest`,
  `CommitModDraftRequest`, `CancelModDraftRequest` and `DeleteModRequest` in ApiContract. Like all endpoints they have no login:
  everyone who can reach the Api can write (decided 2026-09-26, see [Backlog/auth-and-pairing.md](Backlog/auth-and-pairing.md)).
  Checked with a scratch client that read the test library with the importing formats and uploaded it (62 checks: hashes,
  previews, the failure cases above, a 100 MB file, cancel and delete, the draft list and finding a draft again), by
  restarting the Api in the middle of a draft, and by syncing the uploaded catalog to the app on MuMu. The checks are listed
  in [Backlog/api-draft-tests.md](Backlog/api-draft-tests.md), for when they become real tests.
- **Editing a mod** (built 2026-10-16, for the desktop app; `AzurLaneModManager/Api/AzurLaneModManager.Api/Edits` and the
  `...ModEdit...` endpoints). Works like a draft, in steps, under the mod's own route `/mods/{modId}/edit`:
  1. `POST /mods/{modId}/edit` with `ModEditStart`: the mod as it should be afterwards, its metadata (all of it, changed
     or not), the game paths of the files it keeps as they are (`KeptFilePaths`), the game paths of the files that get new
     content or are new (`UploadedFilePaths`), and what happens to the preview (`ModPreviewChange`: `Keep`, `Replace`,
     `Remove`). Every file of the mod in neither list is removed. The unused files work the other way round (since
     2026-10-28): `RemovedUnusedFilePaths` names the ones the edit removes, `UploadedUnusedFilePaths` the ones that get new
     content or are new, and every other unused file stays as it is, so a client that knows nothing of them never drops
     them. Answers `201`; `404` for an unknown mod; `409` when the mod is already being edited or another mod or a draft
     has the name; `400` for no name, no category, no files, a kept path the mod does not have, an uploaded path that is
     not valid, or a path both kept and uploaded; and as much for the unused files (a removed path the mod does not have,
     an uploaded path that would leave the `unused` directory or comes twice, a path both removed and uploaded).
  2. `PUT /mods/{modId}/edit/files/{game path}`, `PUT /mods/{modId}/edit/unused-files/{path}` and
     `PUT /mods/{modId}/edit/preview` upload the new content, as for a draft (answering a `ModEditFile` or a
     `ModEditUnusedFile` with the hash and length, and `204`). They wait in the mod's own directory, in its `.edit`
     directory (`ModDirectoryNames.EditDirectoryName`, which no game path may start with), so the mod stays as it is and
     phones can keep downloading it.
  3. `POST /mods/{modId}/edit/commit` applies the edit (`ModLibraryStorage.ApplyEdit`): the new files replace or join the
     mod's files, removed files go, the preview is replaced or removed, and the mod's directory is renamed when its name
     changed (also when only the letter case changed). Nothing is deleted yet: what the edit replaces or removes is moved
     into a backup inside the `.edit` directory. Then the catalog entry is updated with `Revision` + 1, so the phones fetch
     the mod again (their sync already renames the directory, downloads the changed files and deletes the removed ones),
     and only then are the backup and the directories the edit left empty deleted (`FinishEdit`). When a step fails (a
     file in use) the steps done so far are undone, and when the catalog cannot be updated the whole edit is undone
     (`RevertEdit`), so the mod's files always match its catalog entry and a cancel afterwards loses nothing. An uploaded
     file becomes a new `ModFile` (a new id); a kept file keeps its id; the same goes for the unused files, and a
     duplicate copies them too. Answers `200` with the `Mod`, or `409` with what is missing (the `missing` list, as for a
     draft), when the name was taken in the
     meantime, or when a file could not be changed (in use), after which the commit can simply be sent again. A draft's
     change of details applies its removals the same way (`ModLibraryStorage.ChangeDraft`).
     Also `409`,
     with a `groupOverlaps` list (a `ModGroupOverlap` per group: its id and the mods), when an added file is one that
     other mods in a group with this mod change too, and the group does not allow that (since 2026-12-19). The edit stays
     open; the commit sent again with those overlaps (`ModEditCommit.AgreedGroupOverlaps`) takes the other mods out of the
     group in the same transaction as it saves the mod. An edit that adds no files is never refused for this.
  `DELETE /mods/{modId}/edit` cancels the edit and deletes what it received. Unlike a draft, an edit is **kept in memory
  only** (decided 2026-10-16): it takes minutes from one desktop session, and new tables would not reach existing
  databases (then `EnsureCreated`, no migrations; the catalog has them since 2026-11-06). An edit lost to a restart leaves the mod as it was; its `.edit` directory is
  deleted when the mod is edited next. A mod has one edit at a time. The requests are `StartModEditRequest`,
  `UploadModEditFileRequest`, `UploadModEditUnusedFileRequest`, `UploadModEditPreviewRequest`, `CommitModEditRequest` and
  `CancelModEditRequest`. Tested in `Edits/EditTests`, `Edits/EditUnusedFileTests`, `Edits/EditRefusalTests` and (undoing an
  applied edit) `Storage/ModLibraryStorageTests`. A mod installed on the phone whose files change is still installed with
  the old ones: see [Backlog/installed-outdated-state.md](Backlog/installed-outdated-state.md).
- **Duplicating a mod** (built 2026-10-16, so the desktop app can save an edited mod as a new mod: it duplicates the mod,
  then edits the copy): `POST /mods/{modId}/duplicate` with `ModDuplicate` (the copy's name) copies the mod's files and
  preview into a directory of the copy's own (`ModLibraryStorage.CopyMod`; an edit in progress is not copied) and adds
  the copy to the catalog: a new id, its first revision, its files as new entries with the same content. Answers `201`
  with the copy; `404` for an unknown mod, `409` when a mod (the original too) or a draft has the name or the copy's
  directory is in use, `400` for no name. When copying fails, what was copied is deleted and the catalog is not
  touched. The request is `DuplicateModRequest`; tested in `Mods/DuplicateTests`.
- **The card image and the preview's placement** (built 2026-10-20, for the desktop app's preview editor; see
  [domain-model.md](domain-model.md), "Preview image"). A mod has `PreviewPlacement` (the card's centre point and zoom,
  the details page's zoom) and `HasCardImage`, the card's part of the preview as a small image of its own, which the
  desktop app makes. A draft announces a card image with `ModDraftStart.HasCardImage` (only with a preview, else `400`)
  and sends it with `PUT /mods/{modId}/draft/card-image`; the commit waits for it as for the preview. A new mod's
  placement is `ModDraftStart.PreviewPlacement` (since 2026-10-20, for the import of the suite's own format; `400` when
  a value is outside its limits), by default centred at a zoom of 1; the draft keeps it (the catalog's schema 6). An edit sends the placement in `ModEditStart.PreviewPlacement`
  (changed or not, as the metadata; `400` when a value is outside its limits) and what happens to the card image in
  `CardImageChange` (`ModPreviewChange`), with `PUT /mods/{modId}/edit/card-image` for a new one (`400` when the mod
  has no preview afterwards). The card image belongs to its preview: one kept while the preview is replaced or removed
  goes with it. A duplicate copies both. The card image is a PNG or a JPEG, kept as `card.<extension>` next to the
  preview. The requests are `GetModCardImageRequest`, `UploadModDraftCardImageRequest` and
  `UploadModEditCardImageRequest`; tested in `Mods/CardImageTests`. The catalog's schema went to version 5 for it: an
  older catalog is refused, and is deleted and filled again (user, 2026-10-20).
- Not built: auth (none by decision). Not planned: a desired-state or reconcile
  endpoint - install state is entirely the phone's own (decided 2026-09-26), so no such endpoint is coming;
  see [domain-model.md](domain-model.md)'s "Install state" and [mobile-api-contract.md](mobile-api-contract.md).

### Mod groups (built 2026-12-18)

Sets of mods the user keeps together, shared by the apps ([Backlog/mod-groups.md](Backlog/mod-groups.md)): a
`ModGroup` (id, name, `ModGroupKind` and `AllowsOverlappingMods`) with its `ModGroupMember`s (group, mod, `AddedAt`), in the catalog, read and changed
through `ModGroupStore`. The favourites group comes with the catalog (the `AddModGroups` migration adds it, named "Favourites",
under a fixed id), so there is always exactly one; the name is a column, so groups the user makes later (`Custom`)
need no other change to the table; no route creates or deletes groups yet. Removing a mod from the catalog
removes its memberships (a cascading foreign key). Requests in `ApiContract/Requests/ModGroups`:

- `GET /mod-groups` lists every group with its members.
- `POST /mod-groups/{groupId}/mods` with a `ModGroupAddition` adds one or more mods (`ModIds`), all of them or none; a mod
  already in the group keeps its `AddedAt`. `404` when there is no such group or one of the mods does not exist.
  In a group that does not allow overlapping mods (`ModGroup.AllowsOverlappingMods`, a column; the favourites do not), no
  two mods change the same game file, so all of them can be installed together. When the new mods would break that, the
  answer is `409` with a `ModGroupAddConflict` and nothing changes: `OverlappingMemberIds` are the members that would have
  to leave, `ClashingModIds` the mods to add that clash with each other. The app warns, and sends the request again with
  the members the user agreed to lose as `ReplacedModIds`; they leave in the same transaction as the new mods join. When
  another member got in the way meanwhile, the answer is `409` again. Clashing mods cannot be agreed to.
- `DELETE /mod-groups/{groupId}/mods/{modId}` takes a mod out; `404` only when there is no such group.
- Both answer `204` also when nothing changed, so an app can send them again after a lost answer.

An edit that gives a mod a file of another mod in the same group is checked too, see "Editing a mod".

Tested in `ModGroups/ModGroupTests`, `Edits/EditGroupOverlapTests` and the store's `ModGroupStoreTests`.

### Pending import of game files (built 2026-11-30)

The modded game files the phone found and sent to import
([Backlog/find-mods-already-in-the-game.md](Backlog/find-mods-already-in-the-game.md)) wait as plain files in
`StorageLocations.GameFileImportDirectory` (default `GameFileImport` in the data directory, setting
`GameFileImportDirectory`), at their target paths in its `Files` directory, with no database table (`GameFileImportStorage`). Each file is
written under a name of its own (`.receiving`) and moved into place once complete, so the list never shows part of
a file. Requests in `ApiContract/Requests/GameFileImport`:

- `PUT /game-file-import/files/{**targetPath}` stores one file (no size limit) and answers a
  `GameFileImportReceipt` (path, size, SHA-256); sending it again replaces it; `400` for a path that is not a plain
  relative one.
- `GET /game-file-import` lists them (`GameFileImportFile`: path, size, time received), without hashes.
- `GET /game-file-import/files/{**targetPath}` streams one; `404` when it is not there.
- `POST /game-file-import/delete` with the files as listed deletes those that still have that size and time, so a
  file the phone sent again meanwhile stays; empty directories go too; `409` when a file is in use.
- Reference files (2026-12-01): the game's own layout files the phone sends with modded painting layers, for the
  desktop app's previews, which are no part of a mod. `PUT` and `GET /game-file-import/references/{**targetPath}` as
  for the files; they are kept apart, in the import directory's `References` directory beside `Files`, so a
  reference file and a file can share a path. The list marks them (`GameFileImportFile.IsReference`)
  and the delete takes them as files.

Tested in `GameFileImport/GameFileImportTests`.

### Networking and discovery (built 2026-09-25, on the `feature/api-discovery` branch)

- The Api listens on **every network interface** (so the phone can reach it) on a **fixed port from the
  configuration**: `Api:Port`, default 36363 (`ApiDiscovery.DefaultPort` in ApiContract). Decided with the user: it was
  5050 until 2026-11-14, which is close to common developer defaults (5000, 5001) and is pgAdmin's port; 36363 is
  unassigned at IANA, below Windows' dynamic port range (49152 and up), and far from well-known services.
- It advertises itself with mDNS/DNS-SD as `_azurlanemodmanager._tcp` (`ApiAdvertiser`, package
  `Makaretu.Dns.Multicast.New`, chosen over the unmaintained original `Makaretu.Dns.Multicast` 0.27 from 2019). The
  advertisement carries the real port. It advertises only the addresses of networks that have a gateway, because
  advertising every adapter's address also lists the virtual ones (Hyper-V, WSL, Docker, VPN) that a phone cannot
  reach (seen on the first phone test); the phone also tries every advertised address. If advertising fails the Api
  logs a warning and keeps serving.
- The phone (`MobileApiDiscovery`, Android `NsdManager`) browses for that service. At the same time it tries the
  address the user typed last time and asks the gateway at the default port (two or three probes, no measurable load; on an
  emulator the gateway is the host computer). If mDNS finds nothing within 3 seconds (a router that blocks multicast, or the
  Api is not on the gateway) it also asks every other address on its own /24 at the default port. It accepts only an address
  that answers like the Api. A manually typed address is the last resort and is remembered. Verified: on the MuMu emulator
  (mDNS does not work there) the Api is found through the gateway `10.0.2.2` right when the app starts (2026-09-26; before
  that it needed the 3-second delay and the scan), and on the real phone (Samsung, Android 16) through mDNS at the PC's LAN
  address (2026-09-25), and so it is on a Raspberry Pi (Linux, 2026-12-22). Not verified yet: the fallback scan on a real
  phone.
- The desktop app (`DesktopApiDiscovery`, built 2026-10-16) tries the address typed last time, then this PC at the
  default port, then browses for the service for 3 seconds (`MulticastApiBrowser`, the same mDNS library); with no
  answer it starts the tray program shipped next to it and waits for it. It has no subnet scan: an Api it cannot find
  is typed in. Details in [desktop-app.md](desktop-app.md).
- **Known limit:** the fallback scan only tries the default port, so a changed `Api:Port` is found through mDNS or
  the manual address only.
- **Firewall:** the Api never changes it. On Windows the first run shows the system's "allow this app" prompt; the
  getting-started guide says to allow both private and public networks, since Windows may label a home network as
  either kind. The Api's `firewall` command, which printed the rules, was removed (2026-12-22): its Windows advice
  (private only) no longer matched the guide. On Linux with a firewall active, the port and mDNS need allowing:
  `sudo ufw allow 36363/tcp` and `sudo ufw allow 5353/udp`, or
  `sudo firewall-cmd --permanent --add-port=36363/tcp --add-service=mdns && sudo firewall-cmd --reload` (with the
  configured `Api:Port`), which the getting-started guide gives.
  **Not verified on a default Windows install:** on the development PC the Public profile's default for incoming
  connections was changed to Allow, so the phone got through without any prompt or rule; the prompt still needs
  testing on a PC with default settings.
- **Running the Api on another machine** (a Raspberry Pi or a home server, so it is always available) is expected to
  be a real setup, for the user as well as other users, so keep it working: the data (database, mod files, previews) lives where the Api runs, and the test import
  command (`AzurLaneModManager.Api.PrototypingApp`) reads directories on that machine, so mods would have to be copied
  there or uploaded from the desktop app (the upload endpoints are built, the desktop's import screen is not). A phone on the same Wi-Fi finds it with mDNS; the fallback scan covers only the
  phone's own /24; the emulator cannot find a machine other than its host without a typed address.

### Importing mods for testing (command line, `AzurLaneModManager.Api.PrototypingApp`)

The Api itself never reads a directory of mods (decided 2026-09-26): the DesktopApp reads it with the importer
(`ImportPlanner` in `AzurLaneModManager.Importing`, see [importer.md](importer.md)), the user reviews the plan, and the
desktop uploads the mods through the draft endpoints. Until that review screen exists, test catalogs are built with a
separate console app, `AzurLaneModManager/Api/AzurLaneModManager.Api.PrototypingApp` (since 2026-10-06; before that the commands were in
the Api's `Program.cs` and used one hand-picked format per directory). It changes the Api's catalog and mod library
directly, so the Api should not be running on the same catalog at the time:

- `dotnet run --project AzurLaneModManager/Api/AzurLaneModManager.Api.PrototypingApp -- import <directory or file>` plans the import with
  `ImportPlanner` (the layout is recognized, no format argument), copies the files of every proposed mod into the
  library while hashing them (`ModImporter`, in the PrototypingApp), and adds the mods to the catalog; running it again
  skips mods whose name is already in the catalog. Mods the planner marks for a manual review are listed as
  `NEEDS REVIEW (not imported)`, and the planner's issues as `INVALID (not imported)` or `not recognized`; the rest of
  the directory still imports, and anything invalid, needing review or failed ends with exit code 1.
- Every bundle goes to the game path it names inside it, also a loose loading background (since 2026-10-22; until then
  `--game-directory=<directory> --category=<category>` stood in for the review of those).
- `remove "<mod name>"` deletes a mod's stored files, then takes it out of the catalog.
- It reads the Api's settings files (the project reference copies them into its output), so by default it uses the
  same catalog as the Api; `--Storage:DataDirectory=<directory>` (or the other `Storage` settings) points it at a test
  catalog. Every run prints the database and mod library it uses first.

**Lenient, but not too lenient** (user, 2026-09-25): harmless things (notes, extra images, empty directories, odd
casing, version and region subdirectories) are ignored, but something that is *wrong* is not imported and reported. A
misspelled game directory such as `shipyardicom` and nested directories inside a game directory were wrong until
2026-10-29; since then their bundles go where they name (user). The rules now live in the planner, see
[importer.md](importer.md).

**Decided 2026-09-25 (user):** the same skin can be spread over sources (one pack has the Amagi skin's
`live2d` only, another its `painting`/`shipyardicon`), and they stay **two separate mods**: mods from
different packs are never merged at import. Later the application should be able to *recognize* that two mods belong
to the same skin, and to *consolidate* mods when a pack isn't grouped per ship/skin; both are left for later (see the
epics table). Candidate hook for the recognition, not decided: their `ModFile` target paths name the same skin's
bundles (`tiancheng_cv_2` in both), which ties in with the ships and their skins (see [domain-model.md](domain-model.md),
"Ships").

Import is a command, not an HTTP endpoint, on purpose: with no authentication, an endpoint that reads a directory
path would let anyone on the network make the Api read arbitrary directories and serve them back. Uploading mod
bytes from the desktop app does not have that problem, and is built (see "Drafts: uploading and deleting mods" above).

The in-game mod types the user means (2026-09-25): live2d skin, dynamic skin, static skin, loading background and
login screen. They are stored as a `Category` (`skin`, `loading-screen`, `login-screen`) and, for skins, a
`SubCategory` (`live2d`, `dynamic`, `static`), so the apps can filter on either level. The catalog has several of
each, and no other in-game mod type turned up in the user's sources. Since 2026-10-28 there is one more `Category`,
`character-painting` (called `story-painting` until 2026-11-15, when a migration renamed it): the painting of a
character that is not a ship, which the importer tells apart from a skin by the ships and the characters it knows. Such a
mod of a known character has the character's id among its ships or characters (see "Character catalog"). Since
2026-12-09 there is also `faction-loading-screen`: a faction's loading screen (its name, one of its ships and a
background), which the game shows while it starts ([more-mod-types.md](Backlog/more-mod-types.md)).

The catalog database is migrated since 2026-11-06: the Api brings a database of an older build up to date, and refuses
one with migrations it does not know, a file of a version before the migrations other than the last, and a file that
is not the catalog at all (see [domain-model.md](domain-model.md)). A refused catalog leaves the Api running: every
request that needs it is answered 503 without a text, and only the log says why, while the identity, the version, the
update check and the ships still answer, so the apps find the Api and say that it cannot open its catalog. The tray
program opens the catalog as soon as the Api starts and shows a refused one on its icon, with a notification saying
why. The read endpoints return both `category` and `subCategory`.

Real data imported so far (2026-09-25), kept small for testing (the user does not want everything imported): one
whole download of `live2d` and `dynamic` mods, a few login and background files, and one example of each structure
found in two larger packs (static skins with `painting`/`paintingface`/`shipyardicon` in their combinations, live2d and
dynamic combinations, the extra `herohrzicon`/`squareicon` directories, version and region subdirectories, a
spinepainting-only mod, and two loading-screen mods). The rest of those packs is not imported; one of them also has
structures the format rejects on purpose (typo'd directories, nested `texture2d`, `.rar` archives), which would each
need a fix in the pack or a new format.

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

## Ship catalog

Built 2026-10-23 ([Backlog/ships-reference-data.md](Backlog/ships-reference-data.md)). The game's ships and their skins
are reference data of our own, in `FetchableResources/ships.json` at the repository's root, which the Api fetches from
the public repository while it runs, as one of its fetchable resources (see "Fetchable resources" below); nothing of it
is built into the Api (user, 2026-10-23):

- The file holds a `format`, a `version` and the `ships`, each with its `skins`. Its fields and their values, and how
  the format keeps it readable by older versions of the suite, are described in
  [ships.json.shape.md](../FetchableResources/ships.json.shape.md).
- `AzurLaneModManager.Ships` has the model (`Ship`, `ShipSkin`, `ShipSkinKind`, `ShipSkinFeature`, `ShipData`) and `ShipDataReader`,
  which refuses a file that is not ship data (`InvalidDataException`) and one of a format above
  `ShipDataReader.HighestFormat` (since 2026-11-06; `FetchableResourceFormatTooNewException` since 2026-11-15). Since
  2026-11-15 it derives from `FetchableResourceReader<TData>` (`AzurLaneModManager.FetchableResources.Reading`, a project
  without references so the ships and characters can use it), which checks what every fetchable file shares: the format,
  the version and the required properties; each reader checks the rest of its data. It reads a skin kind it does not know as
  `ShipSkinKind.Unknown` and leaves out a feature it does not know, and marks such data (`ShipData.HasUnknownValues`).
  `AzurLaneModManager.Ships.Data` stores it in a
  database of its own (`ShipCatalogDbContext`, `ShipCatalogStore`; `DatabaseSchemas.ShipCatalog`), keyed by the game's
  ids, which stay the same across versions of the data. That database is only a copy, so a database of another schema
  version is started anew.
- `ShipCatalogService` is the fetchable resource `ships.json`: it replaces the database's data with a fetched copy
  unless the database holds a current copy of that version (`ShipCatalogStore.HoldsCurrentCopyAsync`): one read without
  unknown values, so a copy with unknown values is read again by the next fetch, which after an update of the Api knows
  more of them. It refuses a copy that is not ship data. Before the first fetch that succeeds,
  `GET /ships` answers no ships and an empty version.
- The apps get the ships from `GET /ships` (built 2026-10-23, `feature/ship-selection`). Both hold them in a
  `ShipService` (`AzurLaneModManager.Ships`), whose `ShipIndex` finds a ship by id, a skin by painting key and ships by
  English or Japanese name; a new version publishes `ShipsChanged`. Since 2026-11-06 both read the ships again only when
  `FetchableResourceVersionService` tells that the mod server holds another version of them (`FetchableResourceChanged`
  for `ships.json`, also when the mod server is found; see "Fetchable resources" and
  [Backlog/apps-follow-the-mod-servers-ship-list.md](Backlog/apps-follow-the-mod-servers-ship-list.md)). The desktop
  app checks before it plans an import ("Import" and "Import again") and when a ship search box gets the focus, and
  reads the ships with `ShipCatalogClient` (`FetchAndLoadShipCatalog`). The phone checks when its library is synced by hand,
  and keeps a copy in a ship catalog of its own (`ships.db`, the same `ShipCatalogStore`): `ShipSyncService` shows it at
  start, and copies the Api's ships unless it holds a current copy of their version (the same rule as the Api's, with
  the Api's `HasUnknownValues` stored); an Api without ships, or one that cannot be reached, leaves the phone's copy as it
  is. This is apart from the mods' sync, with no part in its status or progress.
- A mod refers to its ships by id (since 2026-10-23; mod catalog schema 9), and since 2026-11-15 to a character that
  is not a ship the same way (`Mod.ShipOrCharacterIds`, `ShipIds` before; a migration renamed the column). The apps show
  the names from their own ships and characters, so the Api never looks a mod's ships up: it keeps each id once, and
  what the ids mean is the apps' business. The test-import command (`Api.PrototypingApp import`) gives skins their ship from the Api's ship
  catalog, as the desktop app's import does.
- The desktop app's import review and details page choose a mod's ships (since 2026-10-27; see
  [Backlog/determine-ship-from-files.md](Backlog/determine-ship-from-files.md)).

## Character catalog

Built 2026-11-15 ([Backlog/import-characters-that-are-not-ships.md](Backlog/import-characters-that-are-not-ships.md)).
The game's characters that are not ships (TB, Navi, the Explorer) are reference data of the same kind as the ships, in a
fetchable file of their own, `FetchableResources/characters.json`, with its own version, so a change to either list does
not make the apps read the other again:

- The file holds a `format`, a `version` and the `characters`, each with its main painting key, its `paintings` and its
  `outfits`; see [characters.json.shape.md](../FetchableResources/characters.json.shape.md). A character's id is the
  game's group of its outfits, which no ship has, so a mod's ids name a ship or a character without saying which.
- The projects mirror the ships': `AzurLaneModManager.Characters` has the model (`Character`, `CharacterPainting`,
  `CharacterOutfit`, `CharacterData`), `CharacterDataReader` (a `FetchableResourceReader<TData>` as the ships' reader is),
  `CharacterIndex` and `CharacterService` (`CharactersChanged`); `AzurLaneModManager.Characters.Data` stores the data
  in a database of its own (`CharacterCatalogStore`; `DatabaseSchemas.CharacterCatalog`, recreated, as it is a copy).
- `CharacterCatalogService` is the fetchable resource `characters.json`: it replaces the database's data with a fetched
  copy of another version, and refuses a copy that is not character data. Before the first fetch that succeeds,
  `GET /characters` answers no characters and an empty version. A file too new for the Api counts, for the apps'
  update check, as a ship list too new (`UpdateStatus.IsShipOrCharacterListTooNew`).
- The apps read the characters as they read the ships: the desktop app with `CharacterCatalogClient`
  (`FetchAndLoadCharacterCatalog`, when the mod server is found and when it holds another version), the phone into a
  character catalog of its own (`characters.db`) with `CharacterSyncService`, shown at start.
- `AzurLaneModManager.ShipsAndCharacters` puts the two together: `ShipAndCharacterIndex` holds the current
  `ShipIndex` and `CharacterIndex` and names an id of either, and `ShipAndCharacterService` builds a new one whenever
  the ships or the characters change and publishes `ShipsAndCharactersChanged`. The importer's parts, the mod search,
  the name formatter and the ship picker's choices get `ShipAndCharacterService` injected and read its current index
  where they use it; the pages only show again what changed when `ShipsAndCharactersChanged` comes. What is about ships
  only (the ship picker's choices for a skin) uses the index's ships.

## Fetchable resources

The apps call them "Online resources" (the desktop app's library maintenance, since 2026-11-16).

Built 2026-10-23, in a project of its own, `AzurLaneModManager.Api.FetchableResources` (user's choice). Data the Api keeps
current while it runs, without a new release of the suite, is a file in the repository's `FetchableResources/`
directory (its README lists them). They are published together by moving the `fetchable-resources` tag to the newest
commit; a file changed on a branch reaches nobody until the tag is moved.

- A feature takes part by registering an `IFetchableResource`: the file's name, and `ApplyAsync`, which reads a fetched
  copy, stores it when it is another version, and refuses one that is not this resource (`InvalidDataException`) or one
  of a newer format than this build reads (`FetchableResourceTooNewException`, since 2026-11-06), and since 2026-11-06
  `GetVersionAsync`, the version of the copy it holds (empty while it holds none), which
  `GET /fetchable-resources/versions` lists for every resource.
- `FetchableResourceFetchService` (since 2026-11-16) fetches every resource, one round at a time, through
  `GitHubFetchableResourceClient` (`FetchableResourceClient` until 2026-11-16, renamed to tell it from the desktop app's
  client). `FetchableResourceRefresher` (a background service) has it fetch when the Api starts and every six hours
  after, and `POST /fetchable-resources/refresh` when the user asks; both are registered by `AddFetchableResources`.
  Since 2026-12-24 `FetchOutdatedAsync` (`POST /fetchable-resources/refresh-outdated`, for an import) fetches only the
  resources whose newest copy was not taken in within `RecentFetchAge`, the five minutes GitHub may answer from its cache;
  one that failed is always tried again. One
  resource failing does not keep the others from being fetched, and nothing that fails stops the Api; each fetch is
  logged with its `FetchableResourceOutcome` (`Updated`, `AlreadyCurrent`, `Unreachable`, `NotValid`, `TooNew`), and
  a resource that failed otherwise (such as an unusable database) is logged as an error with its exception and
  recorded as `Failed`. When a file cannot be fetched, is not
  valid or is too new, its resource keeps what it holds. The service keeps each resource's last outcome and its time in
  memory (`LastFetch`), and `FetchableResourceVersionsReader` puts them in the versions' answer.
- `TooNewResourceService` holds which resources were too new at the last fetch that read their file (a fetch that could
  not reach or read it changes nothing), and `GET /latest-version` lists them (`LatestVersion.TooNewResources`, by the
  names in `ApiContract`'s `FetchableResourceNames`), so the apps can recommend updating. A higher format is only
  published at the tag after a release that reads it, so only an Api that is not kept up to date (or a development
  build) meets one.
- `FetchableResourceSettings`: the "FetchableResources" section's `BaseAddress` (default
  `https://raw.githubusercontent.com/<repository>/fetchable-resources/FetchableResources/`, the repository being
  `AppIdentity.Repository`) and `RefreshInterval`. Raw files are not GitHub's REST API, so they do not count against its
  limit of 60 questions an hour.
- The Api's tests never fetch: their host leaves the refresher out and replaces `GitHubFetchableResourceClient` with
  one that cannot reach anything (a refresh in a test is then `Unreachable`), and the project's own tests use a
  stand-in server.
- The apps follow the resources with `FetchableResourceVersionService` (`AzurLaneModManager.FetchableResources`,
  since 2026-11-06). Its `CheckAsync` asks `GET /fetchable-resources/versions` of the mod server that was found, and
  publishes a `FetchableResourceChanged` for each resource of another version than it saw last of that mod server (all
  of them again for another one; none for a resource without a version). It waits for the event's handlers
  (`IEventBus.PublishAsync`), so the data is read again when it returns. It checks only when needed, when the mod
  server is found and when a part of the app asks, never on a timer; a mod server that cannot be reached changes
  nothing.

## Mod file storage

The Api keeps every mod's files in **one directory of its own** in the mod library (decided 2026-09-25, user), so a
mod can be moved as a whole. The layout is defined once, in `AzurLaneModManager.Mods.ModDirectoryLayout` (its fixed
names in `ModDirectoryNames`), and the phone uses exactly the same one:

```
<mod library>/
    Amagi - Throne of Fallen Petals [3f9a12bc]/     <- the mod's name, and the first 8 characters of its id
        live2d/tiancheng_cv_2                        <- the game path relative to AssetBundles
        painting/tiancheng_cv_2
        shipyardicon/tiancheng_cv_2
        preview.png                                  <- the preview image, named for what it really is
        card.jpg                                     <- the card image, when the mod has one
```

- Inside a mod's directory the files sit at their `TargetPath` **without the `AssetBundles` level** (nothing outside
  `AssetBundles` is of interest); the subdirectories are the game's own.
- The directory name is the mod's name (readable when browsing; characters that are not allowed in file names on
  Windows are replaced, and the name is cut at 80 characters) plus the start of its id, which keeps two mods with the
  same name apart. The directory follows the name, so it has to be renamed when a mod is renamed (the phone does that
  when it syncs a renamed mod; the Api has no rename yet).
- A path that would leave the mod's directory (`..`) is refused. The catalog still identifies files by `ModFile.Id`, and
  clients never see the physical path: they use `GET /mods/{modId}/files/{fileId}` (see
  [mobile-api-contract.md](mobile-api-contract.md)) and the Api finds the file from the mod's directory and the file's
  `TargetPath`. Removing a mod deletes its whole directory; a failed import deletes what it copied so far.
- Configuration: `Storage:ModLibraryDirectory` (default `<data dir>/ModLibrary`). There is no separate previews directory
  any more.
- **No migration:** a library made before this layout (files kept flat, named by their id, and a separate previews directory)
  is not converted (user's decision, 2026-09-25): delete the Api's data directory and import again.

Implemented 2026-09-25.

## Open questions

- ~~Process model~~: decided 2026-10-16, the Api is independent of the DesktopApp; on Windows a tray program runs it in
  its own process, and the DesktopApp only starts that program (see [desktop-app.md](desktop-app.md)).
- ~~Versioning/migration story for the catalog schema~~: decided 2026-11-06, EF Core migrations (see
  [domain-model.md](domain-model.md)).
- Whether the Api computes `ContentHash` itself on upload (authoritative) or trusts a client-supplied hash
  and just verifies it - leaning authoritative (Api always hashes what it actually stored) but not decided.
