# Find mods that are already in the game

- **Design:** backlog item [find-mods-already-in-the-game.md](../Backlog/find-mods-already-in-the-game.md), with the
  user's decisions of 2026-11-17 and 2026-11-30
- **Branch:** `feature/find-mods-already-in-the-game` (holds the design, 0b1ef25)
- **Status:** Built (2026-11-30), with the follow-ups below; checked (2026-12-06) on MuMu and in the Windows Sandbox

## Goal

The phone finds what is already in the game:

1. **Library mods in the game:** the check of the installed mods marks a library mod `Installed` (or `BrokenInstall`)
   when its files are in the game, also when the app did not write them.
2. **Modded files no library mod has:** a scan compares the whole `AssetBundles` tree with the game's hash lists. The home
   screen and the settings say what it found and offer to send those files to the mod server.
3. **Import from Android:** the mod server keeps the files it gets as a pending import. The desktop app downloads them
   and opens its import review with them. The next sync brings the new mods to the phone, and part 1 marks them
   installed.
4. **The install check:** an install asks first when it would overwrite a modded file no library mod has.

## Decisions

The design's decisions are settled (see the backlog item). The technical decisions:

- **The phone's file reader gets a recursive listing:** `IAzurLaneFileReader.ListFilesInTreeAsync(directoryPath)`
  returns every file under the directory, as `AzurLaneFileEntry`, in one `find -type f -printf "%s|%T@|%P\n"`
  (checked on MuMu on 2026-11-30: toybox prints the size, the modification time and the path). `AzurLaneFileEntry`
  gains `LastWriteTime`, which `ListAsync` fills too.
- **The hash lists are read by a shared tool:** `GameHashListReader` in `AzurLaneFiles` reads every `hashes*.csv` in
  the game's `files` directory (lines `path,size,md5`, no header, LF), into a `GameHashList` with one entry per path.
  The rule "not the game's own" is one method of `GameHashList`: the path is in no list, or its size is not the size
  of its entry. The scan and the install check both use it. The lists are read each time they are needed (4.3 MB). A
  cache is added only if MuMu shows that reading them is slow.
- **Part 1 is in `ModInstaller.VerifyInstalledAsync`:**
  - It looks at the mods that are `NotInstalled` (or have no install state) and at the `NoLongerApplied` ones, whose
    files may be back.
  - **Broken installs are checked again too** (user, 2026-12-06; the MuMu check found a broken install that stayed
    broken after all its files were back): all files match → `Installed`; some match → stays `BrokenInstall`, with its
    `InstalledModFile` rows set to the matching files; none match → `NoLongerApplied`.
  - Before the mods are checked, it lists each directory their files are in once, for the whole run. The
    installed mods' check uses the same listings. Today every mod lists its own directories, and with a large library
    that means listing `painting` once per mod.
  - A file whose size matches is hashed (SHA-256) and compared with `ModFile.ContentHash`.
  - **A matching file that is the game's own does not count** (user, 2026-11-30). Mods sometimes include some of the
    game's files unchanged; those match on every phone, and would make the mod a broken install although none of its
    changes are in the game. So the same read also gives the file's MD5. A matching file counts only when the hash
    lists do not name it with that size and MD5. The lists are read only when a run finds a matching file. This is the
    one place part 1 uses them. Our own data has no sizes or hashes of the game's files, and the phone's lists always
    fit its game version.
  - A mod is marked the way `MarkNoLongerAppliedIfFreeAsync` marks one: only when its gate is free, and only when it
    is still not installed when read again. Its `InstalledModFile` rows are its matching files.
  - A mod with a matching file gets a progress step. The steps are planned before the first check, as now, since
    the listings come first.
- **The scan runs the library check first.** Then it leaves out the files that a mod which may have game files holds
  (`Installed`, `BrokenInstall`, `Installing`, `Uninstalling`), and empty files. It reads no file contents.
- **The phone remembers what it sent** in a new table of the mod catalog, `SentGameFile`: game path (key), size,
  modification time and SHA-256. It is the phone's own, like `ModInstallState`. It needs a migration
  (`AddSentGameFiles`) and has a store of its own over the catalog database (`SentGameFileStore`, like
  `ModDraftStore`). A file found by the scan is new unless its path, size and modification time match a sent file.
  When only the modification time differs, the file is hashed and compared with the sent hash. When the hash matches,
  the record takes the new time and the file is not new.
- **The scan's result** (`GameFileScanResult`) holds the found files, each with its path, size, modification time and
  why it was found (`OtherSize`, `NotListed`), and which of them are new. When the scan could not run, it says why:
  the game is not installed, the game's files cannot be reached, or the hash lists are missing because the game was
  never started.
- **Sending is file by file:** the phone streams a file from the game to `PUT /game-file-import/files/{game path}`.
  It hashes the file while sending, and records the file as sent only when the mod server answers with the same
  SHA-256 and size. A file that fails is not recorded and is offered again at the next scan. Sending stops at the
  first failure that is not about one file: the mod server or the game's files cannot be reached. There is no
  cancel button. When the app closes, the files not sent yet are offered again at the next scan.
- **Before sending, the phone checks the mod server's free space** (`GET` disk space, as the desktop app does before an
  upload) with the same rule: the files must fit, with 500 MB kept free. The rule moves from
  `DiskSpaceRules` in `DesktopApp.ApiIntegration` into `UploadSpaceRule` in `ApiContract`, in its own commit;
  `DiskSpaceRules` keeps the desktop's almost-full setting and uses it.
- **One scan or send at a time:** a gate in the phone's `GameFileImportService`, with a `TryEnter`-style primitive
  (CLAUDE.md, "Only one at a time").
- **The first-start scan** runs once on its own, the first time the game's files can be reached: Azur Lane is
  installed, Shizuku is ready, and the hash lists exist. It is triggered when the home screen appears and when
  Shizuku becomes ready. It counts as done once a scan completes; a new setting (`Setting.GameFilesScanned`) records
  that.
- **The mod server keeps the pending import as plain files** in a directory of its own (`StorageLocations`
  `GameFileImportDirectory`, default `GameFileImport` in its data directory), at their game paths. It has no database
  table. Each file is written under a name of its own first and moved into place when it is complete, as
  `ModLibraryStorage.SaveFileToAsync` does. The listing leaves out those partial files.
- **The mod server's endpoints** (requests in `ApiContract/Requests/GameFileImport/`, the answer types in
  `ApiContract/GameFileImport/`):
  - `PUT /game-file-import/files/{**targetPath}`: stores one file and answers `GameFileImportFile` (path, size,
    SHA-256, time received). Sending a file again replaces it. `400` for a path that is not relative or climbs out.
  - `GET /game-file-import`: lists the files (path, size, time received). No hashes, so the listing reads no file.
  - `GET /game-file-import/files/{**targetPath}`: the file's bytes. `404` when it is gone.
  - `POST /game-file-import/delete` with the files the desktop app downloaded (path, size, time received): deletes
    those that are still the same. A file the phone sent again in the meantime stays. Empty directories go too.
- **The desktop app downloads into its data directory**: one directory per download, under `GameFileImports` (a new
  `StorageLocations` entry), with the files at their game paths. Each file is written under a name of its own first,
  like the mod server's. Then it opens the review through `ImportViewModel.ImportAsync([directory])`. The download
  reports one progress step per file.
- **The mod server's pending files are deleted when the review's upload ends** (in `ImportReviewViewModel.StartUpload`'s
  background task, after `ModUploadService.UploadAsync` returns). A cancelled review keeps them waiting, to be imported
  later, and only deletes the copy on the PC (`CancelReviewAsync`; user, 2026-12-01: cancelling is not discarding). The review
  tells the desktop's `GameFileImportService`, with the directory it imported. That service acts only for its own
  download directories.
- **The desktop's downloaded copy stays as long as something uses it.** A failed upload is uploaded again from the
  files on the PC, so the copy is deleted only when no review shows it and no failed upload points into it. That is
  checked at start, after a review ends and when the failed uploads change. So a copy left by a review that never
  ended (the app was closed) goes at the next start.
- **The install check** is a new `ModInstaller.FindUnknownModdedFilesAsync(mod)`. It looks at the mod's game paths
  that no mod which may have game files holds, and returns those that are there and are not the game's own. A path
  with no file is no problem. `InstallAsync` checks again once it holds the gates, as it does for the conflicts, and
  throws `ModConflictException` with the files in its `UnknownModdedFiles` unless the caller allowed it (one exception,
  so an install with both asks once, see below). On the phone, `ModInstallActions` shows it
  as a problem in the row with an action to install anyway, like an overlap.
- **An install with an overlap and an unknown modded file asks once** (user, 2026-11-30). It happens when a mod has
  several files: one where an installed library mod has its file, another where the game has a modded file no library
  mod has. The problem in the row names both, and installing anyway replaces the overlapping mods and overwrites the
  files.
- **Progress:** the phone's new progress kinds are `GameFileImportProgressKind.Scan` (one step for the listing and the
  lists, one per file hashed) and `Send` (one step per file). The desktop has `Download` (one step per file). Their
  texts go in `ProgressTexts` and the desktop's equivalent.
- **Where the code goes:**
  - a new project `MobileApp/AzurLaneModManager.MobileApp.GameFileImport` (scan, send, `GameFileImportService`,
    events), with a test project;
  - the mod server's service and storage in `Api/AzurLaneModManager.Api/GameFileImport/`, and its endpoints in
    `Endpoints/GameFileImport/`;
  - the desktop's client (`GameFileImportClient`) in `DesktopApp.ApiIntegration/Clients`, and its download service
    in a new project `DesktopApp/AzurLaneModManager.DesktopApp.GameFileImport`, with a test project.
- **The desktop app shows the waiting files on the home page's "Import mods" tile** (user, 2026-11-30): the tile
  takes another colour, and its hint says that files from Android can be imported. It opens the import as always.
  The import's start page shows the waiting files, how many and how large, with "Import" and "Discard". Discard
  asks first, as deleting a mod does, then deletes the pending import on the mod server (user, 2026-11-30). The tile
  follows the mod server's list when the mod server is found, when the home page or the import's start shows, when
  the window becomes active (user, 2026-11-30), and after a review ends.
- **The scan's result is kept in memory only** (user, 2026-11-30). After a restart, the settings row shows only the
  scan button until the next scan.
- **Texts:** every new text follows [../writing-rules.md](../writing-rules.md). The home card's text gives only how many files
  were found and their size, without their kinds: "Found 212 modded files not known by mods in the library (1.4 GB)."
  (user, 2026-12-06).

## Steps

Every step is one commit (two where it says so) that builds and passes all tests (`Scripts/validate-commit.ps1`).
Tests are written first in each step, then frozen.

1. **Recursive listing and hash lists** (Shared, ShizukuAccess): `LastWriteTime` on `AzurLaneFileEntry`;
   `ListFilesInTreeAsync` in the interface, the Shizuku reader and the test fakes; `GameHashListReader` and
   `GameHashList`. Tests: the parsers, and the rule "not the game's own".
2. **Library mods in the game** (ModInstall): part 1 in `VerifyInstalledAsync`, with the shared listings. Tests in
   `VerifyInstalledTests`: all files match, so the mod becomes `Installed`; some match, so `BrokenInstall` with only
   those files; the size matches but the hash does not, so nothing changes; a `NoLongerApplied` mod whose files are
   back; two mods with the same file both match; a mod being installed is left alone; the progress steps.
3. **The install check** (ModInstall, MobileApp): `FindUnknownModdedFilesAsync`, the check in `InstallAsync`, the
   exception, and the problem in the row. Tests: a file of another size, an unlisted file, the game's own file, a path
   with no file, a path an installed mod holds, the check after the gates.
4. **The upload space rule moves to `ApiContract`** (`UploadSpaceRule`; `DiskSpaceRules` uses it). No behaviour change.
5. **The mod server's pending import** (Api, ApiContract): storage, service, endpoints. Tests in `Api.Tests`: store,
   replace, list without partial files, download, delete only the unchanged files, a path that climbs out, a
   dropped upload leaves no file.
6. **The phone's scan and send** (MobileApp.GameFileImport, Mods.Data): `SentGameFile` with its migration and store,
   the scanner, the sender, `GameFileImportService`. Tests: what the scan finds and leaves out, new against sent
   (size, time, hash), the send records only confirmed files, a failure mid-way, the space check, one at a time.
7. **The phone's screens** (MobileApp): the home card ("Send to mod server for import", "Not now"), the settings row
   with "Scan game files for unknown mods" and the last result, the first-start scan, the progress texts.
8. **The desktop app** (DesktopApp): the client, the download service, the review's report at its end, the cleanup
   of the downloaded copies, the "Import mods" tile and the import's start page. Tests for the client and the
   service.
9. **Docs** (see "Docs").

### Follow-ups from the user's test (2026-11-30 and 2026-12-01)

Done:

- The desktop's import tile and waiting files are read again when the home page shows and when the window becomes
  active (`DesktopSectionShown`, `AppWindowActivated`); Discard asks first.
- The importer: a directory named `AssetBundles` is a dump also with one skin (`MergedDumpRecognizer`); a skin with a
  bundle outside `painting` is no stray file (`BundleGrouper.FindFilesOfOtherSkins`), so modded game files are split
  into a mod per skin. Checked on the 3,485 files from MuMu (545 mods) and on the user's mod library (one directory
  changes).
- Cancelling the review keeps the files waiting on the mod server (`GameFileImportService.CancelReviewAsync`).
- The texts were reviewed by a separate agent against the writing rules.
- Points 0 to 4 below (2026-12-01): the character layer first in the previews; "Offer sent files again" in the
  settings (`GameFileImportService.TryOfferSentFilesAgainAsync`, `SentGameFileStore.ClearAsync`/`CountAsync`); the
  card's "Sending 120 of 3433 files…" in place of its buttons; the settings' details of the game files wrap; the
  texts ("Finding installed mods"; the desktop's "Downloading game files", counted in files, naming each file),
  reviewed by the text agent.
- Point 5 below (2026-12-01), the reference layout files: the scan's `ReferenceFiles`, the sender's references with a
  painting's first sent layer, the mod server's `References` directory and routes, the desktop's download beside the
  imported directory, and the preview drawn from a reference layout (`UnityPaintingReader.ReadPresentLayers` and
  `CountPresentLayers`, `BundlePreviewSource.ReferencePainting`), and a mod's own layout drawn the same way when a
  layer is missing (`BundlePreviewSource.PresentLayers`). No new user-facing text.

The follow-ups as planned, built in this order, each with its tests first:

0. **The preview of a painting without its layout file** (importer, `BundlePreviewCreator`): modded game files bring a
   painting's layers but not its layout file, which stays the game's own, so the preview shows one layer. It takes a
   character layer (`_rw`) first, the plain one before its `_n` and `_hx` variants; then, as now, the largest layer
   that is no known background; then any layer. A skin with a `_rw` layer holds what goes around or behind the
   character in its plain `_tex` (checked on the modded files from MuMu, 2026-12-01: Unryuu's plain layer is the
   background, larger than her character layer, and was shown alone). The layout file is in no data the suite has
   (only in the game's files), so the layers cannot be put together.
1. **Offer sent files again** (phone): a row in the settings' "Game files" section, below the scan button, with a hint
   saying how many files were sent. It clears the list of sent files (`SentGameFileStore`) and works out the card's
   offer again from the last scan (`GameFileImportService`), without a new scan; without a scan since the start, the
   next scan offers them. No question first: nothing is deleted or sent. Disabled while a scan or a send runs, and
   when nothing was sent.
2. **The card while sending** (phone): "Send to mod server" and "Not now" give way to "Sending 120 of 3433 files…",
   from the send's progress, until the send ends; the card then shows the send's result as now.
3. **The settings' "Game files" sublabel** (phone) wraps over several lines instead of being cut off.
4. **Texts:** the phone's progress text "Checking installed mods" becomes "Finding installed mods"; the desktop's
   download gets a progress title of its own (`DesktopProgressTexts`, for `GameFileImportProgressKind.Download`)
   instead of the default "Working", counts files instead of mods, and names the file it downloads. All new texts go
   to the text agent.
5. **The game's layout files as reference files** (user, 2026-12-01, after 0 to 4; planned with the user the same day):
   - **Which files:** for each modded painting layer (`painting/<name>_tex`), the game's own layout files of its base
     name (`<key>`, `<key>_n`, `<key>_hx`, `<key>_n_hx`, about 7 KB each, checked on MuMu): the files of
     `painting/` without the layer ending whose base name is the layer's, which the hash lists name with their size.
     A modded layout file is one of the modded files already, and no reference. The scan collects them from the
     listing it reads anyway (`GameFileScanResult`, a list of its own). Only layout files: the game's unchanged layers
     are not sent.
   - **Sending (phone):** a skin's references are sent with its first new layer, in that file's progress step, so the
     card counts the modded files only. Each is marked as a reference, never remembered as sent, and one that fails
     counts for nothing (that mod's preview falls back). The check for room counts them.
   - **Mod server:** the files are kept in the pending import directory's `Files` directory and the references
     in its `References` directory (user, 2026-12-01: the earlier test that pinned the files at the directory's root was
     outdated; files waiting from before are no longer listed, and are sent again after "Offer sent files again");
     references have a route of their own (`/game-file-import/references/…`); the list marks each entry
     (`GameFileImportFile.IsReference`); deleting and discarding take references as files.
   - **Desktop:** references are downloaded into `<download>/References/AssetBundles/…`, beside the `AssetBundles`
     directory that is imported, so they are never part of a mod. The count of waiting files and the import leave them
     out; they are deleted from the mod server with the files (at the end of the review's upload, and by Discard). The
     review passes the download's reference directory (`GameFileImportService`) to the preview.
   - **Preview** (`BundlePreviewCreator`, user: not every layer has to be there): a layout is drawn with the layers the
     mod brings, a missing layer left out. A mod's own layout file comes first: drawn whole when the mod brings all its
     layers, else the one with the most of its layers in the mod, drawn without the others (user, 2026-12-01: point
     0's tests that expected a single layer for it were outdated, and now leave the layout out); else, among the reference layouts of
     its layers' base name, the one with the most of its layers in the mod (the reader lists a layout's layer bundles
     without decoding a picture), the plain one before its variants on a tie; a layout with none of them is no
     candidate. Without one, the fallback stays (the character layer first, then the largest).
6. **Check** on MuMu and the desktop app with the real modded files, then the commits. Done 2026-12-06.

Later, apart from this task: time a send of a few hundred files one by one against two or four at once, and send in
parallel only when it is clearly faster.

## Out of scope

- Sending only some of the found files: the phone sends every new file. What the user does not want is left out in
  the desktop app's review.
- Sending a file again on request. A sent file comes back only when it changes in the game.
- Telling one mod server from another: the record of sent files is the phone's, whichever mod server it found.
- An MD5 of every game file, to find a mod of exactly the original size (see the backlog item).
- File ownership (closed as not pursued).

## Done when

- Every commit passes `Scripts/validate-commit.ps1` (built and tested on its own), with zero warnings.
- **MuMu**, with a test mod server that has its own data directory:
  - The first-start scan finds what the backlog item lists (3,489 files, 4.6 GB, less the two empty test files) and
    shows the home card. Sending the whole 4.6 GB is a lot, so I ask the user before sending it, or the test sends
    to a mod server whose data directory has room for it.
  - Stopping the mod server mid-send leaves only the unsent files. The next scan offers only those.
  - A library mod copied into the game with adb (not through the app) shows as installed when the library opens, and
    partly copied as a broken install.
  - Installing a mod over a modded file no library mod has asks first.
- **Windows Sandbox:** the desktop app shows the waiting files, downloads them, opens the review, and after the upload
  the mod server's pending import is gone. The next sync on MuMu marks the new mods installed.

## Docs

- [../mobile-app.md](../mobile-app.md): the check of the installed mods, the scan, the sending, the home card, the
  settings row.
- [../api.md](../api.md) and [../mobile-api-contract.md](../mobile-api-contract.md): the pending import's endpoints.
- [../desktop-app.md](../desktop-app.md): the waiting files, the download, the review's end.
- [../Backlog/find-mods-already-in-the-game.md](../Backlog/find-mods-already-in-the-game.md) and
  [../Backlog/README.md](../Backlog/README.md): status "Done", with what was built.
- [README.md](README.md) in this directory: this task's row.
