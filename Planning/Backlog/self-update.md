# The apps update themselves

- **Status:** Being built (2026-11-17), on `feature/self-update`: the GitHub client reads the release's file list,
  the Api keeps the last release (point 2), downloads and serves its files (point 1), and
  can be stopped through `POST /server/stop`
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
  (`desktop-and-api-win-x64`, `android-arm64-and-x64`, later `api-linux-arm64` and `api-linux-x64`), never an enum, so
  a kind added later does not break an older app;
- the release's file list `release-files.json` and the meaning of each of its formats (see the next section);
- their contract types get new properties only, never new enum values: `ApiJson` reads enums as strings, so an older
  app throws on a value it does not know (unknown properties are ignored);
- the zip's layout as far as an app checks it (`DesktopApp\`, `Api\` and the launchers at the top; other entries are
  allowed, for later additions);
- the launcher's `--apply-update` command line, which the first release's launcher must already know: today it passes
  every argument on to the program it starts;
- the routes `POST /server/stop` and `POST /server/restart` (2026-11-17), so a newer release's launcher can stop the
  tray program of an older one.

## Point 1: the Api downloads and serves the release's files

### The files of a release

A GitHub release has two files for the apps, and a list of them:

- **The Windows zip** (`desktop-and-api-win-x64`), now `AzurLaneModManager-desktop-and-api-win-x64.zip`: the release
  directory without `ApiData` (`DesktopApp\`, `Api\`, `MobileApp\`, the launchers).
- **The APK** (`android-arm64-and-x64`), now `AzurLaneModManager.apk`: the Android app for phones and emulators, signed
  with the release key.
- **The file list** `release-files.json`, which `publish-release.cs` writes next to the zip and the APK; all three are
  uploaded to the release. Its shape follows other updaters' release lists (user, 2026-11-17):

  ```json
  {
    "format": 1,
    "commit": "<the commit the release is built from>",
    "files": {
      "desktop-and-api-win-x64": { "name": "AzurLaneModManager-desktop-and-api-win-x64.zip", "size": 123, "hashes": { "sha256": "<hex>" } },
      "android-arm64-and-x64": { "name": "AzurLaneModManager.apk", "size": 456, "hashes": { "sha256": "<hex>" } }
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
- Of the listed files, the Api takes the kinds it knows. Each must be a file of the same release, offered over HTTPS,
  with the size the list gives and its SHA-256 digest (`hashes` holds the digest by its algorithm, so a stronger one
  can be added later); when GitHub gives a digest for it too, the two must be the same. A file that does not fit is
  left out; the other one is still offered.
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

- into a temporary file first, then checked against the list's digest and size, then moved into place; a file that does
  not match is deleted and counts as not downloaded;
- with its own `HttpClient`: the GitHub client's ten-second timeout and JSON `Accept` header do not fit a large file,
  so a download fails when it stalls instead of after a fixed time;
- from the address GitHub gave for that asset, over HTTPS, following GitHub's redirect to its download host;
- after checking the free space, also on a Pi's SD card;
- one download at a time per file. A request for a file that is still downloading gets an answer at once (503 with
  the state), and the app follows the state through `GET /latest-version`; it never waits for the download.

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
  for the file tries again), its size and its digest. The apps show the "Update" button from that.
- Deleting an older release's file can fail on Windows while an app still downloads it; the Api tries again later.

## Point 2: the Api keeps the last release

Today `LatestVersionService` keeps the release only in memory, and an answer GitHub could not give replaces it with
"unreachable" and no release. Instead:

- The Api always saves the newest release GitHub gave (the `ReleaseInfo`, its assets, and the comparisons GitHub made
  with it) in `Updates\latest-release.json`, also while its files are not downloaded (the download setting may be off).
  It reads it again at the first request after it starts.
- When GitHub cannot be reached (a network failure, a timeout or a rate limit), the Api answers with the kept release
  as `ReleaseLookup.Found` and a new property saying when GitHub last gave it (no new enum value, see above). The apps
  say "Update to v1.2 recommended" as usual, with "GitHub could not be reached, this is the latest release the mod
  server knows" in the settings.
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
sits outside `DesktopApp\` and `Api\`, applies the update: the new release's launcher, never the installed one, so a
fault in an earlier launcher's swap can be fixed by an update.

The desktop app offers "Update" only when it runs from a release (the launchers are one directory up); a build from
the source code has none.

1. The user clicks "Update" (the Updates row in the settings, or the update card on the home page). When the mod server
   runs on another machine, the app first warns that it will no longer match that mod server, which has to be updated
   by hand (a Pi does not update itself).
2. The desktop app checks the free space, downloads the zip from the mod server
   (`GET /release-files/desktop-and-api-win-x64`), with progress, and checks it against the digest `GET /latest-version` gave.
3. It unpacks it into `Update\` at the top of the release directory. Entries that would land outside `Update\` are
   refused (as `ZipFile.ExtractToDirectory` does), and the unpacked size is capped. A zip without the expected
   directories is deleted and the update stops with a message.
4. The desktop app asks the user to confirm, and that the app and the mod server will restart.
5. It starts the new launcher, `Update\AzurLaneModManager - Desktop.exe --apply-update`, with its own process id, and
   ends.
6. The launcher asks the tray program running from this release's `Api\` to stop, through the Api's
   `POST /server/stop` (user, 2026-11-17: a route instead of a local command, built together with the restart of
   [restart-mod-server-remotely.md](restart-mod-server-remotely.md); no auth yet, as for every other route). It
   stops only that local tray program, whichever mod server the app was connected to; how the launcher finds it (its
   process by its path in `Api\`, and the port it listens on) is decided with the launcher's part. It waits for the desktop app and that tray program to end, by their process
   ids, with a timeout; when they do not end, it says so and stops without changing anything. A mod server on another
   machine, or a tray program from another directory, is left alone.
7. It writes a journal in `Update\` (what it is about to move), then moves `DesktopApp\`, `Api\` and the launchers into
   `Update\Previous\` and the new ones into place. A move that fails is tried again for a while: a file just unpacked
   is often held for a moment (the virus scanner, Windows Error Reporting); when it still fails, the launcher moves
   back what it moved and starts the old version, with a message for the desktop app to show.
8. The user's settings stay: `appsettings.json` and `appsettings.Local.json` in `DesktopApp\` and `Api\` are carried
   over from the old directories into the new ones (user, 2026-11-17). Every setting has its default in the code, so a
   setting added in the new version works without being in the kept file. `ApiData\` is never touched.
9. It starts the desktop app, which starts the tray program as usual. The new mod server migrates its databases on its
   first start, as after any update. `Update\` is deleted once the new version has started (user, 2026-11-17); there
   is no way back, since the databases may already be migrated.

Every launcher start reads a journal it finds in `Update\`: a swap that a power cut interrupted is finished, or undone,
before the program starts. Without that, the launcher would only say the program is missing.

The tray program gets the same "Update" item in its menu, for a user who runs only the mod server and the phone: it
downloads from its own Api, unpacks, and starts `Update\AzurLaneModManager - Api.exe --apply-update`, which asks the
desktop app of this release to quit too, swaps and starts the tray program again.

## The Android app updates itself

1. The user taps "Update" on the Updates row.
2. The app downloads the APK from the mod server (`GET /release-files/android-arm64-and-x64`) into its own cache,
   with progress, and checks it against the digest `GET /latest-version` gave. The download can be resumed: changing "Install unknown
   apps" in Android's settings can stop the app on some Android versions.
3. It checks the APK's signing certificate against its own (`GetPackageArchiveInfo` with `GET_SIGNING_CERTIFICATES`)
   before asking anything: an APK signed with another key does not install over the app (a debug build, for example),
   so the app says so and links to the release page.
4. It installs it with Android's `PackageInstaller`, also when Shizuku is set up (user, 2026-11-17): the system asks
   the user to confirm, and the first time to allow the app to install apps (`REQUEST_INSTALL_PACKAGES`). The
   session's status goes to an explicit, mutable `PendingIntent`; a request for the user's confirmation is shown from
   the app's activity.
5. Android stops the app for the install and does not open it again, so the result is never heard. The app notes the
   update it started; on its next start it compares its build commit with it, says whether the update worked, and
   deletes the APK from its cache.

## Order of the updates

An app older or newer than the mod server still asks it for the release and the files through the routes that stay the
same, so no part has to be updated first; after the desktop app's update, the tray program of the same release is new
too. The phone may be updated before or after. A mod server that cannot update itself (on a Pi) no longer matches the
updated apps, so the apps warn before updating.

## Tests

- The Api: a fake `GitHubReleaseClient` with assets and a fake download (no GitHub in the tests, as now): a file that
  matches its digest is served, one that does not is deleted; the kept release is answered when GitHub cannot be
  reached and read again after a restart, and not with the repository set to "none"; a newer release's details replace
  the kept ones at once, its files once they are ready; a resumed request with an old `If-Range` gets the whole file.
- The launcher's swap: in a temporary directory, with a file held open to make a move fail and the old version
  restored, the settings files carried over, and an interrupted swap finished from its journal.
- By hand, without GitHub: a debug build of the Api reads `Updates:GitHubApiAddress`, an address that answers in place
  of GitHub's REST API (a release build never reads it); with an http address, the files may be offered over http too. A small fake GitHub on the PC serves a release with files built by
  `publish-release.cs`, so the downloads, the kept release, the desktop swap and the APK on MuMu can be tried before
  there is a real release.
- By hand, before the first release: a test release on a test repository (the real one is private, so GitHub refuses
  its files as it refuses its releases), the desktop app and tray updated from it, and the APK installed on MuMu.

## Decided (user, 2026-11-17)

- The Api downloads a newer release's files as soon as it finds it; a setting turns that off.
- A release GitHub no longer has is not offered: the kept release and its files are deleted.
- The Android app always installs through Android's own installer, where the user confirms; never through Shizuku.
- The previous version's directories are deleted once the new version has started.
- The user's settings files (`appsettings.json`, `appsettings.Local.json`) are never overwritten by an update.
- From the review: the new release's launcher does the swap; no new enum values in the routes that stay the same; every
  file is tied to its release; the launcher waits for the tray program to end, with a timeout.
- The tray program is stopped through the Api's `POST /server/stop`, not a local command (2026-11-17); the route and
  `POST /server/restart` work for every mod server, also on Linux.
- The release's files are found through its file list `release-files.json`, not by their names, with the kinds
  `desktop-and-api-win-x64` and `android-arm64-and-x64` (later `api-linux-arm64`, `api-linux-x64`).
- Not for now: the apps trusting only files the release signed. Noted in
  [signed-release-files.md](signed-release-files.md), not planned yet.

## Open points

- Where the version number goes in the zip's and the APK's names ([release-structure.md](release-structure.md)); the
  Api finds them through the file list, so any names work.
- A mod server without the desktop app next to it, designed with the Linux release (see below).

## Later: a mod server on its own

A mod server that runs without the desktop app next to it (the tray program on another Windows PC, or the Api on a Pi)
has two questions: who replaces its files, and who decides that it updates. Worked out on 2026-11-17, to design in full
with the Linux release.

**Replacing the files:**

- The tray program on its own: as above, its "Update" item and the new release's launcher; it does not need the
  desktop app on the same PC.
- Linux: a running program's files can be replaced there, so no launcher is needed. The proposal: the releases side by
  side in `versions/<tag>/` with a `current` link to the one in use, and the data outside them (as `ApiData` now). The
  Api downloads its own Linux package from the same GitHub release (`api-linux-arm64` or `api-linux-x64`),
  unpacks it into a new `versions/<tag>/`, points `current` at it and ends; systemd, set to restart the service, starts the new version.
  When it does not start, pointing `current` back is the way back.
- Other ways for Linux, not chosen: a Docker image (an update is a new image, also automatic with a tool that watches
  for one), or a `.deb` package from an apt repository of our own (more to keep up).

**Deciding to update:** an app cannot ask a mod server on another machine to update itself yet: there is no
authentication between devices, so anyone on the network could ask it (as for
[restart-mod-server-remotely.md](restart-mod-server-remotely.md)). Until there is, a mod server on its own updates by
itself:

- the tray program when the user clicks "Update" on that PC;
- the Api on a Pi through a setting (for example `"Updates": { "Install": "automatic" }`), which installs a newer
  release once its files are downloaded, or a command for a manual update over SSH (for example `--update`);
- later, with authentication, an "Update mod server" button in the apps.
- Copying the databases in `ApiData\` before the new mod server's first start, as a safety net against a migration
  that fails (a review suggestion, not decided).
