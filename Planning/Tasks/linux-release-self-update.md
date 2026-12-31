# A Linux release of the mod server that updates itself

- **Backlog item:** [Test the Api on the Raspberry Pi (Linux)](../Backlog/pi-linux-test.md), "A Linux release that
  updates itself"
- **Branches:** `feature/linux-release-files`, `feature/linux-self-update`, `feature/linux-release-bundles`, one after
  the other from `develop`
- **Status:** In progress: built (2026-12-22), tested and released with 0.1.5 (2026-12-23); step 6, the first update from
  one published release to the next, is left (see "Test results")

## Goal

A release also offers the mod server for Linux (a Raspberry Pi or a home server), as one download per processor kind.
A mod server started from it updates itself the way the Windows one does: the desktop app's **Update** or **Update mod
server** (`POST /server/update`) unpacks the newer release and starts the new version, keeping `ApiData` and the
settings files. Before this plan, `POST /server/update` answered 501 on Linux.

## What exists, and what Linux still needs

| Part of an update | Windows | Linux |
|---|---|---|
| Find the newer release, download and check its files | the Api | exists; needs its own file kinds |
| An app asks for the update | `POST /server/update`, from the desktop app | exists, no change in the app |
| Unpack the new version while the server runs on | the tray program, with `ReleaseZipUnpacker` (zip) | new: the Api's own `Program`, and tar.gz in the unpacker |
| Swap the files, start the new version | the launcher | new: the start script |
| Build and list the downloads | `Scripts/publish-release.cs` | new: two tar.gz files |

A mod server ignores kinds it does not know, so the new files do not disturb older mod servers.

## Decisions

Settled with the user on 2026-12-22.

1. **A start script, shipped in the release, does the launcher's job.** It works the same started by hand, with `nohup`
   or from a systemd unit. This replaces the `versions/<tag>/` proposal in
   [self-update.md](../Backlog/self-update.md), which only worked with systemd.
2. **Two downloads:** `AzurLaneModManager-api-linux-arm64.tar.gz` and `AzurLaneModManager-api-linux-x64.tar.gz`, with
   the kinds `api-linux-arm64` and `api-linux-x64`. Each holds the mod server only, self-contained, with the script.
   tar.gz, because a zip made on Windows does not mark the programs as executable.
3. **Every mod server downloads every file of the release, for now,** also those of other systems. Only the latest release's
   files are kept, and the desktop app warns when the mod server's disk is almost full.
   The desktop app gets its own update from the mod server it is connected to, so a mod server on Linux needs the Windows
   zip in any case.
4. **No automatic way back to the old version after the new one has started,** as on Windows. The new version migrates
   the databases at its first start, and the old one refuses a migrated database. A swap that fails is undone.
5. **No untested download is published, not even in a test release.** The packed files are tested before they are
   uploaded: arm64 on the Pi, x64 on an x64 Linux (WSL on the PC). Most Linux PCs and home servers are x64, so both
   downloads are needed.

## The release directory on Linux

```
AzurLaneModManager/
  azurlanemodmanager-api.sh   starts the mod server, and swaps in an update
  Api/                        the mod server
  ApiData/                    its data, created by the mod server, never in the download
  Update/Api/                 only during an update: the new Api/ and the new script
```

The same names as on Windows, so `ReleaseLayout` and `ReleaseDirectoryLocator` only get the Linux program and script
names.

## The start script

A plain `sh` script (Debian's `sh` is dash, not bash), which finds its own directory, so it can be started from anywhere.

1. It starts the mod server with the arguments it was given, and waits for it to end. Exit code 75 (update requested)
   starts the update in `Update/Api/`. Any other exit code ends the script with that code, so `Restart=on-failure` still
   restarts a crash and leaves a stop stopped.
2. The new script is moved over the old one in one step, the journal is written, and the new script is started with
   `exec`. The running shell never reads a changed file, and systemd keeps following the same process.
3. The new script finds the journal and does the swap, as the new release's launcher does on Windows: `Api/` moves aside,
   the new `Api/` takes its place, and `appsettings.json` and `appsettings.Local.json` are copied from the old one. When
   a step fails, it moves the old `Api/` back and starts that.
4. It deletes the old version, the journal last, and goes on with step 1.

- It passes a stop (`kill`, `systemctl stop`, Ctrl+C) on to the mod server and waits for it.
- Every step checks what is already done, so a start after a power cut finishes or undoes the swap.
- Half an unpacked update is never swapped in: a swap only starts after exit code 75, which the mod server gives once
  everything is unpacked, or when there is a journal.
- It tells the mod server through an environment variable that it was started by the script. A mod server started
  directly, by accident or in a systemd unit, hands over to the script first (user, 2026-12-22): it replaces its own
  process with it (`LinuxProcessReplacer`), so the process id stays the same. Without a script to hand over to, it would
  end for an update and never come back, so that one answers 501 and says why in its log.

## The mod server

- `ReleaseFileKinds` and `GitHubReleaseClient.KnownKinds`: the two kinds. Nothing else changes in what is downloaded.
- `ServerHost.UpdateFileKind`: the program the server runs in says which kind it updates itself from, and
  `ServerUpdateFinder` finds that file. The tray program says the Windows zip; `Program` says the kind of the Linux it
  runs on (`StandaloneRelease`). A Linux without a download (32-bit ARM, Alpine's musl) has none, and answers 501.
- `POST /server/update` starts the download of its own file when it answers 409. No app ever asks for a Linux file, so
  with `DownloadReleaseFiles` off a Linux mod server could otherwise never update. This also closes that open point in
  `self-update.md` for Windows.
- The unpacker reads tar.gz too (`System.Formats.Tar`), with the checks it has for the zip: only the mod server's part,
  nothing outside the update directory, the size limit, and everything checked before a file is written. Links in the
  archive are refused. It keeps the executable marks.
- `Program`: follows an update request as the tray program does. It unpacks while the server runs on, then stops the
  server and ends with exit code 75. When the unpacking fails, it logs why, runs on, and follows a later request.

## The release tool and the GitHub release

`Scripts/publish-release.cs` keeps its command. With `--zip` it also creates the Linux downloads, on Windows, with no
extra tools (no Native AOT is involved). For `linux-arm64` and then `linux-x64`:

1. Publish `AzurLaneModManager.Api` self-contained into a build directory of its own (`Build/linux-arm64` and
   `Build/linux-x64`), so the Windows build gets no Linux files.
2. Leave out `appsettings.Development.json`, and set the data directory to `../ApiData`, always with a forward slash:
   the tool's current `Path.Combine` writes `..\ApiData` on Windows, which Linux reads as a file name.
3. Add the start script from `Scripts/`, always with Linux line endings: Git gives a Windows checkout Windows ones,
   which Linux refuses to start.
4. Pack it under `AzurLaneModManager/`, with the script and the program marked executable.
5. Add it to `release-files.json` with its size and digest.

At the end the tool lists the files to upload. A GitHub release then has five:

| File | For |
|---|---|
| `AzurLaneModManager-desktop-and-api-win-x64.zip` | Windows PC |
| `AzurLaneModManager.apk` | phone or Android emulator |
| `AzurLaneModManager-api-linux-arm64.tar.gz` | Raspberry Pi and other 64-bit ARM |
| `AzurLaneModManager-api-linux-x64.tar.gz` | Linux PC or server |
| `release-files.json` | the mod servers, to find the files above |

- The names have no version in them, so the README's `releases/latest/download/` links always give the latest release.
- A Linux file that was not uploaded is not offered; the other files still are.
- The release workflow ([github-actions.md](../Backlog/github-actions.md), set aside) runs the same tool; it only has to
  upload the two extra files.

## Steps

Tests first in each branch; every commit passes `Scripts/validate-commit.ps1`.

1. **`feature/linux-release-files`:** the kinds, the kind a mod server updates itself from, and the download that
   `POST /server/update` starts. Built (2026-12-22).
2. **`feature/linux-self-update`:** tar.gz in the unpacker, the mod server's update handling, and the script.
   The script's tests run it with a stand-in program and skip themselves on Windows, so they run on the Pi. Built
   (2026-12-22), and tried on the Pi with two debug builds and a fake GitHub: an update under systemd keeps the library
   and the settings, a restart while it unpacks still starts the new version, and a crash and a stop behave as before.
   The desktop app's part of the test is left for step 4.
3. **`feature/linux-release-bundles`:** the release tool, the guide and the README's download links. Built (2026-12-22).
   The mod server's own unpacker takes both files, and the packed ARM64 one runs on the Pi as the guide says: started by
   hand and as the guide's systemd service, and again after a crash.
4. **On the Pi and on an x64 Linux**, with debug builds of two versions and a fake GitHub (`Updates:GitHubApiAddress`,
   debug builds only):
   - the repository's own tests that run on Linux pass, with the script's tests among them;
   - started by hand and from systemd, an update from the desktop app keeps the library, the settings and the favourites;
   - the desktop app updates itself through the Linux mod server;
   - a failed unpacking and a cut off swap leave a working mod server;
   - stop, restart and a crash behave as before, and the apps connect again (WSL has its own virtual network, so the apps
     only find the mod server by themselves on the Pi).
5. **The packed files, before they are uploaded:** unpack each tar.gz as the guide says, start it, import a mod and sync
   it. Only then are they published.
6. **With published test releases:** update both from one release to the next.

## Test results

The tests of steps 4 and 5 passed (2026-12-22 and 2026-12-23). ARM64 ran on the Pi, x64 on Debian 13 in WSL.

- **The repository's tests:** all that run on Linux pass on the x64 one, the start script's with them. On the Pi they
  passed before the script was built; there the script was tried by hand.
- **The packed files of 0.1.5**, before they were published: started by hand, detached, and as the guide's systemd
  service, and again after a crash; on x64 also after a restart of the whole system. On the Pi, the desktop app
  connected, restarted the mod server and imported mods, and the Android app on MuMu synced them. On x64, mods were
  uploaded by a script, since the Windows Sandbox the desktop app ran in cannot reach WSL.
- **An update from an older test build to those files**, under systemd: the library and the settings stay, on both. On the
  Pi it was asked for with the desktop app's button, and the desktop app updated itself through that mod server. A
  restart while the update is unpacked still starts the new version.
- **A swap that was cut off, or that fails,** is only covered by the start script's tests.
- **Without the ICU library** the mod server stops at once, and its message names `libicu`.
- **After publishing:** the guide's download commands work on both, and both see 0.1.5 as the latest release.

Left: step 6, once a release after 0.1.5 is published.

## Out of scope

- Updating the mod server from the Android app: only the desktop app can ask for it today, on Windows too.
- A mod server that updates without being asked, or by a command over SSH.
- Downloading only the files a mod server's own system and apps need.
- A Linux desktop app, a tray icon on Linux, packages (`.deb`), Docker, and running as root.
- How the Windows tray program and launcher update.

## Done when

- `Scripts/validate-commit.ps1` passes for every commit.
- On the Pi and on an x64 Linux, a release started with the script updates itself from the desktop app and keeps its
  library and settings.
- A desktop app connected to a Linux mod server can update itself.
- Both packed files were tested before they were published.

## Docs

- `Docs/getting-started.md`: "Run the mod server on Linux" (download, unpack, start, an example systemd unit, update),
  with what it needs: the ICU library (`libicu`), which a very bare Linux may not have. `README.md`: the two downloads.
- `Planning/Backlog/pi-linux-test.md` and `Planning/Backlog/README.md` (status), `Planning/Backlog/self-update.md` (the
  Linux path and the closed open point), `Planning/api.md`, `Planning/Tasks/README.md`.
