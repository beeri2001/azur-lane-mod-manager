# The apps update themselves

- **Status:** Built (2026-11-18), merged into `develop` (2026-11-29); what is still to try by hand is under
  "Tests". The GitHub client reads the release's file list,
  the Api keeps the last release (point 2), downloads and serves its files (point 1), and
  can be stopped and restarted through `POST /server/stop` and `POST /server/restart`; each launcher swaps in its
  program's new version with `--apply-update` (the swap, its journal and the settings carried over); the tray program
  updates itself on `POST /server/update` (the release's layout and the unpacking in `AzurLaneModManager.Releases`);
  the desktop app and the Windows startup entry start the mod server through its launcher, and the tray menu has its
  "Update" item; the desktop app updates itself from the Updates row in its settings
  (`DesktopUpdateService`, `DesktopUpdateViewModel`), and offers "Update mod server" when only the mod server is
  outdated; the Android app downloads the APK from the mod server and installs it through Android's installer, from
  the Updates row in its settings (`MobileUpdateService`, `MobileUpdateViewModel`)
- **Origin:** user, 2026-11-17, after the version mismatch fix: "The apps should be able to download their updates from
  the release the api downloads."
- **Related:** [update-check.md](update-check.md) (its open points "how an installed app gets the new build" and
  "updating itself"), [release-structure.md](release-structure.md) (the release directory and the launchers),
  [version-mismatch-card-opens-updates.md](version-mismatch-card-opens-updates.md) (the update check asks a mod server of
  another version), [signed-release-files.md](signed-release-files.md) (the apps trusting the files, not planned yet),
  [first-release-checklist.md](first-release-checklist.md)

## What

Today the update check says a newer version is out and links to the release's page; the user downloads and unpacks it
by hand. This design covers two points:

1. **The apps update themselves.** The Api downloads the release's files from GitHub (the Windows zip and the APK) and
   serves them to the apps. The desktop app and the tray program replace their own directories; the Android app gets
   the APK from the Api and installs it, with the user confirming.
2. **The Api keeps the last release it found**, its files included, and offers it while GitHub cannot be reached.

## What stays as it is

- Only the Api talks to GitHub. The phone and the desktop app only talk to the Api, also for the files.
- An app of another version than the mod server can still update from it (see the next section); that is why the
  update check asks the `AnsweringApi`, also on "Version mismatch".
- Nothing updates without the user: every update starts with a tap or click.
- A development build newer than the release is not outdated, so no update is offered to it.

## What stays the same in every version

An app of one version updates through a mod server and a launcher of another, so these never change once released;
they are only added to:

- the routes `GET /`, `GET /version`, `GET /latest-version` and `GET /release-files/{kind}`, with the file route's
  headers (length, ranges, `ETag`, `If-Range`);
- the file kinds: plain strings saying what a file holds and the platform it runs on, as .NET names runtimes
  (`desktop-and-api-win-x64`, `android-arm64-and-x64`, `api-linux-arm64` and `api-linux-x64`), never an enum, so
  a kind added later does not break an older app;
- the release's file list `release-files.json` and the meaning of each of its formats (see the next section);
- their contract types get new properties only, never new enum values: `ApiJson` reads enums as strings, so an older
  app throws on a value it does not know (unknown properties are ignored);
- the zip's layout as far as an app checks it (`DesktopApp\`, `Api\` and the launchers at the top; other entries are
  allowed, for later additions);
- each launcher's command line `--apply-update --wait-for-process=<id>`, which a program of one version gives the launcher
  of the next: today a launcher passes every argument on to the program it starts;
- the routes `POST /server/stop`, `POST /server/restart` and `POST /server/update` (2026-11-17), so an app can ask a
  mod server of another version to update itself.

## Point 1: the Api downloads and serves the release's files

### The files of a release

A GitHub release has two files for the apps, two for a mod server on Linux, and a list of them:

- **The Windows zip** (`desktop-and-api-win-x64`), now `AzurLaneModManager-desktop-and-api-win-x64.zip`: the release
  directory without `ApiData` (`DesktopApp\`, `Api\`, `MobileApp\`, the launchers).
- **The APK** (`android-arm64-and-x64`), now `AzurLaneModManager.apk`: the Android app for phones and emulators, signed
  with the release key.
- **The Linux downloads** (`api-linux-arm64` and `api-linux-x64`, 2026-12-22), now
  `AzurLaneModManager-api-linux-arm64.tar.gz` and `AzurLaneModManager-api-linux-x64.tar.gz`: the mod server alone, with
  its start script.
- **The file list** `release-files.json`, which `publish-release.cs` writes next to these files; all five are
  uploaded to the release. Its shape follows other updaters' release lists (user, 2026-11-17):

  ```json
  {
    "format": 1,
    "version": "1.2.3",
    "commit": "<the commit the release is built from>",
    "files": {
      "desktop-and-api-win-x64": { "name": "AzurLaneModManager-desktop-and-api-win-x64.zip", "size": 123, "hashes": { "sha256": "<hex>" } },
      "android-arm64-and-x64": { "name": "AzurLaneModManager.apk", "size": 456, "hashes": { "sha256": "<hex>" } },
      "api-linux-arm64": { "name": "AzurLaneModManager-api-linux-arm64.tar.gz", "size": 789, "hashes": { "sha256": "<hex>" } },
      "api-linux-x64": { "name": "AzurLaneModManager-api-linux-x64.tar.gz", "size": 789, "hashes": { "sha256": "<hex>" } }
    }
  }
  ```

The Api finds the files only through the list, never by their names, so the files can be named freely (a version
number included) and a new kind is only a new entry. `GitHubReleaseClient` reads it with the latest release:

- The list is the release's file `release-files.json`, at most 64 KB, checked against GitHub's digest for it when
  GitHub gives one; a byte order mark at its start is skipped.
- Only `format` 1 is read, and `release-files.json` stays format 1: a later version only adds properties, which an
  older mod server ignores. A change an older mod server cannot read goes into another file next to it, and the
  release keeps this one; otherwise the older mod servers would stop finding updates.
- `commit` must be the commit of the release's tag: a list copied from another release is refused.
- `version` (added 2026-12-21) is the release's version as given to `publish-release.cs --version`; the mod server
  does not read it yet.
- Of the listed files, the Api takes the kinds it knows. Each must be a file of the same release, offered over HTTPS,
  with the size the list gives and its SHA-256 digest (`hashes` holds the digest by its algorithm, so a stronger one
  can be added later); when GitHub gives a digest for it too, the two must be the same. A file that does not fit is
  left out; the others are still offered.
- A release without a usable list is still found, with no files: the apps then link to the release's page as today.
- A failed download of the list (other than a list that is not there) counts as GitHub failing, so it is tried again
  with the rest after a quarter of an hour.
- `publish-release.cs` writes the commit it builds from (`git rev-parse HEAD`) into the list, says which commit to tag,
  and warns when the repository has changes that are not committed.

The list does not hold download addresses: the Api takes them from GitHub's description of the release, so a list
can only point at files of its own release. A signature of the list, as in
[signed-release-files.md](signed-release-files.md), could later be a file next to it, without changing it.

### Downloading

`ReleaseFileService` (new, in `Api/Updates`) downloads a file into the data directory, under `Updates\`:

- into a temporary file first, then checked against the list's digest and size, flushed to the disk, then moved into
  place; a file that does not match is deleted and counts as not downloaded. A file kept from before the Api started
  is checked against its digest again the first time it is offered, since a power cut can leave a file of the right
  size whose content never reached the disk (2026-11-29);
- with its own `HttpClient`: the GitHub client's ten-second timeout and JSON `Accept` header do not fit a large file,
  so a download fails when it stalls instead of after a fixed time;
- from the address GitHub gave for that asset, over HTTPS, following GitHub's redirect to its download host;
- after checking the free space, also on a Pi's SD card;
- one download at a time per file. A request for a file that is still downloading gets an answer at once (503 with
  the state), and the app says the mod server is still downloading the update, so the user tries again later; it never
  waits for the download.

It downloads as soon as it finds a release newer than its own build (user, 2026-11-17), so the files are ready when
the user taps "Update", and kept while GitHub cannot be reached. A setting in "Updates" turns that off; the files are
then downloaded when an app first asks for them.

Every file is stored under its SHA-256 digest (`Updates\Files\<digest>`), and the Api serves only the file with the
digest the latest release lists, so a file of an older release is never served as the latest one's.

### Serving

A new route, part of the routes that stay the same in every version:

- `GET /release-files/{kind}` (`desktop-and-api-win-x64`, `android-arm64-and-x64`): the file of the release
  `GET /latest-version` names, with its length and range requests (`Results.File(..., enableRangeProcessing: true)`),
  so a phone on a weak Wi-Fi can resume.
  Its `ETag` is the file's digest, and a resumed request sends it as `If-Range`, so a download that continues after the
  release changed starts over instead of joining two releases. 404 when the Api has no file of that kind for that
  release.
- `GET /latest-version` gets additions (new properties): for each kind, whether the Api has the file ready, is
  downloading it, has not downloaded it, or failed to download it (user, 2026-11-17: the app can then say so; asking
  for the file tries again), its size and its digest. The apps show the "Update" button only when their kind is
  listed (2026-11-29); otherwise the row links to the release's page.
- Deleting an older release's file can fail on Windows while an app still downloads it; the Api tries again later.

## Point 2: the Api keeps the last release

Today `LatestVersionService` keeps the release only in memory, and an answer GitHub could not give replaces it with
"unreachable" and no release. Instead:

- The Api always saves the newest release GitHub gave (the `ReleaseInfo`, its assets, and the comparisons GitHub made
  with it) in `Updates\latest-release.json`, also while its files are not downloaded (the download setting may be off).
  It reads it again at the first request after it starts.
- When GitHub cannot be reached (a network failure, a timeout or a rate limit), the Api answers with the kept release
  as `ReleaseLookup.Found` and a new property saying when GitHub last gave it (`KeptReleaseFoundAt`, no new enum
  value, see above). The apps say "Available" as usual; they do not show yet that GitHub could not be
  reached.
- A kept release is not offered when the Api has no repository set ("none"), when the repository refuses the Api (a
  private repository), or when the release's tag commit is missing: those stay "unreachable" as today, and GitHub
  answering the repository or the tag as missing deletes the kept release, as a withdrawn release does (user,
  2026-11-17), so a later failure to reach GitHub does not bring it back.
- The comparison of a build with the kept release: a build of the release's own commit is up to date without asking;
  any other build is compared from the saved comparisons, and is unknown when GitHub never compared it.
- Only one release is kept. A newer one replaces the kept details at once, and the older release's files are deleted
  at once too (user, 2026-11-17): they are never served once the newer release is known.
- When GitHub answers that there is no release at all (it was withdrawn), the kept release and its files are deleted
  (user, 2026-11-17); only "GitHub could not be reached" keeps offering it.

## The desktop app and the tray program update themselves

A running program cannot replace its own directory on Windows, and an update must replace the whole directory, not copy
over it ([release-structure.md](release-structure.md): files left behind broke the mod server). So a launcher, which
sits outside `DesktopApp\` and `Api\`, applies the update, each launcher for its own program only (user, 2026-11-17):
`AzurLaneModManager - Desktop.exe` for `DesktopApp\`, `AzurLaneModManager - Api.exe` for `Api\`.
It is always the new release's launcher, never the installed one, so a fault in an earlier launcher's swap can be fixed by an update.

The desktop app and the tray program offer "Update" only when they run from a release (the launchers are one directory
up); a build from the source code has none.

### The desktop app

1. The user clicks "Update" in the Updates row of the settings; the update card on the home page only opens that row
   (user, 2026-11-18).
2. The desktop app checks the free space (room for three times the zip: the zip and its unpacked part), downloads the
   zip from the mod server (`GET /release-files/desktop-and-api-win-x64`), with progress, and checks it against the
   digest `GET /latest-version` gave.
3. It unpacks its own part, `DesktopApp\` and `AzurLaneModManager - Desktop.exe`, into `Update\DesktopApp\` at the top of
   the release directory. Entries that would land outside it are refused (as `ZipFile.ExtractToDirectory` does), and
   the unpacked size is capped. A zip without the expected entries is deleted and the update stops with a message.
4. The Updates row says that the app and the mod server will restart, and waits for "Restart and update" or Cancel.
   These steps stay in the row: only a real failure opens a dialog (user, 2026-11-18).
5. It asks the mod server it is connected to to update itself, through `POST /server/update`, wherever that mod server
   runs (user, 2026-11-17; no auth yet, as for every other route). When the mod server answers that it cannot, gives no
   usable answer, or has no newer zip while its build is not known to be up to date (user, 2026-11-18), the app warns
   that it may no longer match that mod server until that is updated too, and the user chooses whether to go on.
   An update the user declines is deleted again.
6. It notes which version it is updating to, starts its new launcher,
   `Update\DesktopApp\AzurLaneModManager - Desktop.exe --apply-update --wait-for-process=<its own process id>`, and ends.

When the desktop app is up to date but its mod server is outdated, the Updates row offers "Update mod server", which
only sends `POST /server/update` (user, 2026-11-18).
While the app shows "Version mismatch", it asks that mod server's build again every few seconds
(`OtherBuildApiRecheck`), and uses it once it matches: after "Update mod server", and when a new desktop app started
while its mod server was still being updated (2026-11-29).
The tray program opens the desktop app through its launcher, from the release's directory: a desktop app started with
the tray's `Api\` as its current directory would keep Windows from moving that directory during the mod server's swap
(2026-11-29).

Both buttons refuse to go on while an upload, edit or export runs, because the restart would cut that work off
(user, 2026-11-18). The app checks before the download and again after the user confirms.

### The mod server

`POST /server/update` answers 202 when the mod server can update itself: it is the tray program, runs from a release,
and has the newer release's zip ready (the file it downloaded in point 1).
Otherwise it answers 409 Conflict when no newer zip is ready, and 501 Not Implemented when it cannot update itself
(a build from the source code). The mod server on Linux updates itself too, with a start script in the place of the
launcher: see [A mod server on its own](#a-mod-server-on-its-own).
After the 202, the tray program unpacks its own part, `Api\` and `AzurLaneModManager - Api.exe`, into `Update\Api\`
(with the same checks as the desktop app, `ReleaseZipUnpacker`), while the server runs on. Then it starts
`Update\Api\AzurLaneModManager - Api.exe --apply-update --wait-for-process=<its own process id>`, with its own settings
arguments passed on, and ends.
When the unpacking or the start fails, it says so in a notification and keeps running; the apps see an outdated mod
server as before, and a later request tries again. A second request while the first is being unpacked changes nothing,
also after a restart. An earlier swap that was cut off and is not finished yet (its journal is still in `Update\Api\`)
is left alone: only its launcher may finish or undo it.
The launcher waits up to 90 seconds for the tray program to end, longer than the server's own wait for the requests in
progress (such as an app's download).
The tray program knows it runs from a release by its launcher one directory up (`ReleaseDirectoryLocator`).

The tray program's own "Update" menu item does the same, for a user who runs only the mod server and the phone.
It is there in a release and enabled once the newer release's zip is ready, looked up each time the menu opens (`ServerUpdateFinder`, which the route uses too).
With the setting that turns the automatic download off, it stays disabled until an app has asked for the zip.
A desktop app that runs next to it is left alone: it then shows the version mismatch, and offers its own update.

### The launcher's swap

The launcher started with `--apply-update` works only in its own `Update\<program>\`:

1. It waits for the processes it was given to end, with a timeout; when they do not end, it says so and stops
   without changing anything.
2. It deletes what an earlier update left in `Update\<program>\Previous\`, then replaces its own launcher at the top of
   the release directory: copied next to it and written to the disk, then moved over it in one step, so there is always
   a launcher that starts.
   The new launcher stays, also when the swap is undone later: it starts the old program as well.
3. It writes a journal in `Update\<program>\` (what it is about to move), and holds it open while it works, so a second
   start of the same launcher waits for it instead of working on the same files.
   A swap cut off before the journal changed nothing but the launcher; one cut off after it is finished by the new
   launcher at the top, so a journal is only ever read by the version that wrote it.
4. It moves its program's directory (`DesktopApp\` or `Api\`) into `Update\<program>\Previous\` and the new one into
   place. A move that fails is tried again for a while: a file just unpacked is often held for a moment (the virus
   scanner, Windows Error Reporting); when it still fails, the launcher moves back what it moved and starts the old
   version. It sends that version no message, since it would have to be in the old version's format: the app sees at its
   next start that it is still the version it was updating from, and says the update failed.
   When undoing fails too, the journal stays, and every start tries again; the launcher says to restart Windows, which
   lets go of the held files.
5. The user's settings stay: `appsettings.json` and `appsettings.Local.json` are carried over from the old directory
   into the new one (user, 2026-11-17), and written to the disk before the journal says the swap is done. Every setting has its default in the code, so a setting added in the new version
   works without being in the kept file. `ApiData\` is never touched.
6. It marks the journal done, starts the new launcher at the top with `--wait-for-process=<its own process id>`, and
   ends: it runs from inside `Update\<program>\`, so it cannot delete it itself. That launcher waits for it to end,
   deletes `Update\<program>\` (user, 2026-11-17: there is no way back, since the databases may already be migrated), and
   `Update\` too when the other program has no update in it, and starts its program.
   An update the desktop app discards, or a zip it refuses, leaves no empty `Update\` behind either. The new mod server migrates its databases on its first start, as after any update.

Every launcher start reads a journal it finds in its `Update\<program>\`: a swap that a power cut interrupted is finished,
or undone, before the program starts, and a finished one is deleted, its journal last, so a file still held open is
deleted at a later start. Without that, the launcher would only say the program is missing.
The app unpacks the update with its files written to the disk (as the launcher copies), since the swap only renames them.
The desktop app starts the mod server through `AzurLaneModManager - Api.exe` instead of starting the tray program
directly (user, 2026-11-17), so a desktop app that starts while the mod server's swap is still running waits for it,
instead of starting the old tray program in the middle of it.
The entry that starts the mod server with Windows starts that launcher too, so a swap a power cut interrupted is finished at the next sign-in.
A program that was started directly and finds a journal starts its launcher first and ends (`LauncherHandover`, 2026-12-31;
see [windows-programs-started-without-their-launcher.md](windows-programs-started-without-their-launcher.md)).

## The Android app updates itself

1. The user taps "Update" on the Updates row. The app refuses while mods are being synced or installed, because Android
   stops the app for the install; it checks before the download and again after it.
2. The app downloads the APK from the mod server (`GET /release-files/android-arm64-and-x64`) into its own cache,
   with progress, and checks it against the digest `GET /latest-version` gave. The download can be resumed: changing "Install unknown
   apps" in Android's settings can stop the app on some Android versions. A download the user cancels is deleted; one
   that was cut off stays for the next try.
3. It checks the APK's signing certificate against its own (`GetPackageArchiveInfo` with `GET_SIGNING_CERTIFICATES`)
   before asking anything: an APK signed with another key does not install over the app (a debug build, for example),
   so the app says so and links to the release page.
4. It installs it with Android's `PackageInstaller`, also when Shizuku is set up (user, 2026-11-17): the system asks
   the user to confirm, and the first time to allow the app to install apps (`REQUEST_INSTALL_PACKAGES`). The
   session's status goes to an explicit, mutable `PendingIntent`; a request for the user's confirmation is shown from
   the app's activity, only while that is in front. When the user declines, the row says the update was not installed,
   and the APK stays, so the next try does not download it again.
5. Android stops the app for the install and does not open it again, so the result is never heard. The app notes the
   update it started; on its next start it compares its build commit with it, says so only when the update did not go
   through, and deletes the APK from its cache. An install Android still holds has not ended, so it is not reported:
   the app can have been stopped while the user was asked to confirm.

## Order of the updates

An app older or newer than the mod server still asks it for the release and the files through the routes that stay the
same, so no part has to be updated first; the desktop app asks its mod server to update with it.
The phone may be updated before or after.
A mod server that cannot update itself (on Linux without its start script) no longer matches the updated apps, so the apps warn before updating.

## Tests

- The Api: a fake `GitHubReleaseClient` with assets and a fake download (no GitHub in the tests, as now): a file that
  matches its digest is served, one that does not is deleted; the kept release is answered when GitHub cannot be
  reached and read again after a restart, and not with the repository set to "none"; a newer release's details replace
  the kept ones at once, its files once they are ready; a resumed request with an old `If-Range` gets the whole file.
- The launcher's swap: in a temporary directory, the whole swap, the settings files carried over, a file held open to
  make a move fail and the old version restored, a swap interrupted after each step finished from its journal,
  `Update\<program>\` deleted afterwards, and the wait for a process that does not end.
- The unpacking (`ReleaseZipUnpacker`): only the program's part, what an earlier update left replaced, and a zip
  without the launcher or the program, with an entry outside the update directory, too large, or damaged refused
  without leaving anything; `POST /server/update`: 501, 409 (no release, not newer, zip not ready) and 202.
- By hand, without GitHub: a debug build of the Api reads `Updates:GitHubApiAddress`, an address that answers in place
  of GitHub's REST API (a release build never reads it); with an http address, the files may be offered over http too. A small fake GitHub on the PC serves a release with files built by
  `publish-release.cs`, so the downloads, the kept release, the desktop swap and the APK on MuMu can be tried before
  there is a real release.
- By hand, on MuMu with that fake GitHub (2026-11-18): the offer, Android's install window, declining it, a second try
  without a new download, the install, and the app reopened on the new version.
  Also a download cut off and one stopped with the app, both resumed from where they stopped; an APK signed with another
  key, refused and deleted; and the app killed during Android's confirmation. MuMu's Android then cancels the install,
  the app reports no failure, and the next try needs no new download.
- Still to try by hand on the Android app: a real phone.
- Still to try by hand on the desktop app: "Update mod server" until the app uses the updated mod server, and an
  update of the mod server while a desktop app opened from the tray menu runs.
- By hand, before the first release: two test releases in this repository, once it is public (decided 2026-12-20), with
  the desktop app, the tray and the Android app (on MuMu and a real phone) updated from the first to the second.

## Decided (user, 2026-11-17)

- The Api downloads a newer release's files as soon as it finds it; a setting turns that off.
- A release GitHub no longer has is not offered: the kept release and its files are deleted.
- The Android app always installs through Android's own installer, where the user confirms; never through Shizuku.
- The previous version's directories are deleted once the new version has started.
- The user's settings files (`appsettings.json`, `appsettings.Local.json`) are never overwritten by an update.
- From the review: the new release's launcher does the swap; no new enum values in the routes that stay the same; every
  file is tied to its release; the launcher waits for the program it replaces to end, with a timeout.
- The routes `POST /server/stop` and `POST /server/restart` work for every mod server, also on Linux (2026-11-17).
- The desktop app asks the mod server it is connected to to update itself, through `POST /server/update`, wherever it
  runs; each launcher updates only its own program; the desktop app starts the mod server through its launcher
  (2026-11-17).
- The release's files are found through its file list `release-files.json`, not by their names, with the kinds
  `desktop-and-api-win-x64` and `android-arm64-and-x64`, and since 2026-12-22 `api-linux-arm64` and `api-linux-x64`.
- Every mod server downloads every kind, also those of other systems (user, 2026-12-22): the desktop app gets the Windows
  zip from a mod server on Linux too.
- Not for now: the apps trusting only files the release signed. Noted in
  [signed-release-files.md](signed-release-files.md), not planned yet.

## Open points

- A mod server that updates without being asked, or by a command over SSH (see below).
- Found in the review of the whole branch (2026-11-18), not fixed: when the desktop app's search finds no mod server
  in the short time between the tray program ending and the swap's journal being written, it starts the old tray
  program, and the swap rolls back without a message; nothing is damaged and a later update works. A named mutex held
  by the applying launcher would close that gap.
- Also from that review, fixed (2026-12-22): with `DownloadReleaseFiles` off, "Update mod server" answered that no update
  is ready and never started the zip's download, since the up-to-date desktop app never asks for the zip.
  `POST /server/update` now starts that download when it answers 409 for an outdated mod server.
- When the updated mod server never comes back, the desktop app keeps showing "Version mismatch" and keeps asking it;
  it does not search again or start its own mod server (2026-11-29).

## A mod server on its own

A mod server that runs without the desktop app next to it (the tray program on another Windows PC, or the Api on a Pi)
has two questions: who replaces its files, and who decides that it updates. Worked out on 2026-11-17.

**Replacing the files:**

- The tray program on its own: as above, its "Update" item and the new release's launcher; it does not need the
  desktop app on the same PC.
- Linux: a start script in the release swaps the files and starts the mod server again, with or without systemd (user,
  2026-12-22). Release 0.1.5 (2026-12-23) is the first one with the script, the mod server's part and the downloads. The
  plan, with the test results, is [../Tasks/linux-release-self-update.md](../Tasks/linux-release-self-update.md).
  An earlier proposal, not chosen because it needs systemd: the releases side by side in `versions/<tag>/`, with a
  `current` link to the one in use.
- Other ways for Linux, not chosen: a Docker image (an update is a new image, also automatic with a tool that watches
  for one), or a `.deb` package from an apt repository of our own (more to keep up).

**Deciding to update:** an app asks the mod server it is connected to to update itself, through `POST /server/update`,
also on another machine (user, 2026-11-17: no auth yet, as for every other route and
[restart-mod-server-remotely.md](restart-mod-server-remotely.md)). The tray program also updates when the user clicks
"Update" on that PC.

Not built, only ideas:

- the Api on a Pi through a setting (for example `"Updates": { "Install": "automatic" }`), which installs a newer
  release once its files are downloaded, or a command for a manual update over SSH (for example `--update`);
- copying the databases in `ApiData\` before the new mod server's first start, as a safety net against a migration
  that fails (a review suggestion, not decided).
